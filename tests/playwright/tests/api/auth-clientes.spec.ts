import { test, expect, request as playwrightRequest, APIRequestContext } from '@playwright/test';
import { spawn, ChildProcess } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { payloadValidoCte } from '../../src/support/payloads';

const apiKeyHeader = process.env.API_KEY_HEADER ?? 'X-Api-Key';
const baseURL = 'http://localhost:5083';
const OPEXISTENTE = '/api/v1/operacoes-frete/00000000-0000-0000-0000-000000000000';

let proc: ChildProcess;
let logs: string[] = [];

function lerEnvLocal(chave: string): string | undefined {
  if (process.env[chave]) return process.env[chave];
  const envPath = path.resolve(__dirname, '../../../../.env');
  if (!fs.existsSync(envPath)) return undefined;
  const conteudo = fs.readFileSync(envPath, 'utf8');
  for (const linha of conteudo.split(/\r?\n/)) {
    const m = linha.match(/^\s*([A-Z0-9_]+)\s*=\s*(.*)\s*$/);
    if (m && m[1] === chave) return m[2];
  }
  return undefined;
}

async function aguardarHealth(url: string, timeoutMs: number): Promise<void> {
  const inicio = Date.now();
  while (Date.now() - inicio < timeoutMs) {
    try {
      const ctx = await playwrightRequest.newContext({ baseURL: url });
      const resp = await ctx.get('/health');
      await ctx.dispose();
      if (resp.ok()) return;
    } catch {
      // ainda iniciando
    }
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error(`API nao ficou pronta em ${url} dentro de ${timeoutMs}ms`);
}

async function iniciarApiComClientes(): Promise<void> {
  const repoRoot = path.resolve(__dirname, '../../../..');
  const senha = lerEnvLocal('MSSQL_SA_PASSWORD') ?? 'TroqueEstaSenhaForte@2026!';

  proc = spawn(
    'dotnet',
    ['run', '--project', 'src/FulanosTransportes.Api/FulanosTransportes.Api.csproj', '-c', 'Release', '--no-build', '--no-launch-profile'],
    {
      cwd: repoRoot,
      env: {
        ...process.env,
        ASPNETCORE_URLS: baseURL,
        ConnectionStrings__SqlServer:
          process.env.ConnectionStrings__SqlServer ??
          `Server=localhost,1433;Database=FulanosTransportesDb;User Id=sa;Password=${senha};TrustServerCertificate=True;Encrypt=False;`,
        CalculadoraFiscal__BaseUrl: process.env.CalculadoraFiscal__BaseUrl ?? 'http://localhost:8082',
        CalculadoraFiscal__TimeoutMs: '10000',
        Security__ApiKeyHeader: apiKeyHeader,
        // Sem chave legada nesta instancia isolada: somente as chaves por cliente abaixo.
        Security__ApiKey: '',
        Security__RateLimitPermitLimit: '1000',
        Security__RateLimitWindowSeconds: '30',
        'Security__ApiKeys__0__Id': 'cliente-consulta',
        'Security__ApiKeys__0__Key': 'chave-cliente-consulta',
        'Security__ApiKeys__0__Scopes__0': 'frete:consultar',
        'Security__ApiKeys__1__Id': 'cliente-calculo',
        'Security__ApiKeys__1__Key': 'chave-cliente-calculo',
        'Security__ApiKeys__1__Scopes__0': 'frete:calcular',
        // Rotacao: entrada antiga inativa + entrada nova ativa do mesmo cliente.
        'Security__ApiKeys__2__Id': 'cliente-rotacao',
        'Security__ApiKeys__2__Key': 'chave-rotacao-antiga',
        'Security__ApiKeys__2__Scopes__0': 'frete:calcular',
        'Security__ApiKeys__2__Scopes__1': 'frete:consultar',
        'Security__ApiKeys__2__Active': 'false',
        'Security__ApiKeys__3__Id': 'cliente-rotacao',
        'Security__ApiKeys__3__Key': 'chave-rotacao-nova',
        'Security__ApiKeys__3__Scopes__0': 'frete:calcular',
        'Security__ApiKeys__3__Scopes__1': 'frete:consultar',
        'Security__ApiKeys__3__Active': 'true',
        'Security__ApiKeys__4__Id': 'cliente-expirada',
        'Security__ApiKeys__4__Key': 'chave-expirada',
        'Security__ApiKeys__4__Scopes__0': 'frete:calcular',
        'Security__ApiKeys__4__Scopes__1': 'frete:consultar',
        'Security__ApiKeys__4__ExpiresAt': '2020-01-01T00:00:00Z',
        'Security__ApiKeys__5__Id': 'cliente-auditoria',
        'Security__ApiKeys__5__Key': 'chave-cliente-auditoria',
        'Security__ApiKeys__5__Scopes__0': 'auditoria:consultar'
      },
      windowsHide: true
    }
  );

  proc.stdout?.on('data', (d) => logs.push(String(d)));
  proc.stderr?.on('data', (d) => logs.push(String(d)));

  await aguardarHealth(baseURL, 90_000);
}

async function pararProcesso(): Promise<void> {
  if (!proc?.pid || proc.killed) return;
  if (process.platform === 'win32') {
    await new Promise<void>((resolve) => {
      const killer = spawn('taskkill', ['/pid', String(proc.pid), '/T', '/F'], { windowsHide: true });
      killer.on('exit', () => resolve());
      killer.on('error', () => resolve());
    });
  } else {
    proc.kill('SIGTERM');
  }
}

async function contextoComChave(chave: string): Promise<APIRequestContext> {
  return playwrightRequest.newContext({
    baseURL,
    extraHTTPHeaders: { 'Content-Type': 'application/json', [apiKeyHeader]: chave }
  });
}

test.describe('Auth por cliente e escopos @security @api', () => {
  test.beforeAll(async () => {
    logs = [];
    await iniciarApiComClientes();
  });

  test.afterAll(async () => {
    await pararProcesso();
  });

  test('cliente somente-consulta deve consultar (404) e ser negado no calculo (403)', async () => {
    const ctx = await contextoComChave('chave-cliente-consulta');
    const get = await ctx.get(OPEXISTENTE);
    expect(get.status()).toBe(404);

    const post = await ctx.post('/api/v1/operacoes-frete/calcular-tributacao', { data: payloadValidoCte() });
    const body = await post.json();
    await ctx.dispose();

    expect(post.status()).toBe(403);
    expect(body.status).toBe(403);
    expect(body.title).toContain('autorizado');
    expect(body.detail).toContain('frete:calcular');
  });

  test('cliente somente-calculo deve passar no escopo do POST (400) e ser negado na consulta (403)', async () => {
    const ctx = await contextoComChave('chave-cliente-calculo');
    const post = await ctx.post('/api/v1/operacoes-frete/calcular-tributacao', {
      data: { dataOperacao: '2027-01-01', baseCalculo: 0 }
    });
    expect(post.status()).toBe(400);

    const get = await ctx.get(OPEXISTENTE);
    const body = await get.json();
    await ctx.dispose();

    expect(get.status()).toBe(403);
    expect(body.detail).toContain('frete:consultar');
  });

  test('chave antiga rotacionada (inativa) deve ser rejeitada e a nova deve funcionar', async () => {
    const antiga = await contextoComChave('chave-rotacao-antiga');
    const respAntiga = await antiga.get(OPEXISTENTE);
    expect(respAntiga.status()).toBe(401);
    await antiga.dispose();

    const nova = await contextoComChave('chave-rotacao-nova');
    const respNova = await nova.get(OPEXISTENTE);
    expect(respNova.status()).toBe(404);
    await nova.dispose();
  });

  test('chave expirada deve ser rejeitada com 401', async () => {
    const ctx = await contextoComChave('chave-expirada');
    const resp = await ctx.get(OPEXISTENTE);
    await ctx.dispose();
    expect(resp.status()).toBe(401);
  });

  test('auditoria deve registrar negacoes por escopo sem expor a chave', async () => {
    const tudo = logs.join('');
    expect(tudo).toContain('scope_denied');
    expect(tudo).toContain('cliente-consulta');
    expect(tudo).not.toContain('chave-cliente-consulta');
  });

  test('cliente sem escopo de auditoria deve receber 403 em GET /api/v1/auditoria', async () => {
    const ctx = await contextoComChave('chave-cliente-calculo');
    const resp = await ctx.get('/api/v1/auditoria?take=10');
    const body = await resp.json();
    await ctx.dispose();

    expect(resp.status()).toBe(403);
    expect(body.detail).toContain('auditoria:consultar');
  });

  test('auditoria persistida deve listar eventos recentes com cliente e motivo', async () => {
    const ctx = await contextoComChave('chave-cliente-auditoria');
    const resp = await ctx.get('/api/v1/auditoria?take=50');
    const body = await resp.json();
    await ctx.dispose();

    expect(resp.status()).toBe(200);
    expect(Array.isArray(body)).toBe(true);
    expect(body.length).toBeGreaterThan(0);

    const negacao = body.find((x: any) => x.clientId === 'cliente-consulta' && x.reason === 'scope_denied');
    expect(negacao).toBeTruthy();
    expect(negacao.result).toBe('Denied');
    expect(negacao.statusCode).toBe(403);
    expect(body.some((x: any) => x.result === 'Success')).toBe(true);
  });
});
