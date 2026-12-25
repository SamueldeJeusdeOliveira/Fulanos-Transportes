import { test, expect, request as playwrightRequest } from '@playwright/test';
import { spawn, ChildProcess } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { payloadValidoCte } from '../../src/support/payloads';

const apiKeyHeader = process.env.API_KEY_HEADER ?? 'X-Api-Key';
const apiKey = process.env.API_KEY ?? 'dev-local-api-key';
const baseURL = process.env.PLAYWRIGHT_BASE_URL ?? 'http://localhost:5080';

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

async function iniciarApiComRateLimitBaixo(): Promise<{ proc: ChildProcess; baseURL: string; logs: string[] }> {
  const repoRoot = path.resolve(__dirname, '../../../..');
  const senha = lerEnvLocal('MSSQL_SA_PASSWORD') ?? 'TroqueEstaSenhaForte@2026!';
  const url = 'http://localhost:5082';
  const logs: string[] = [];

  const proc = spawn(
    'dotnet',
    ['run', '--project', 'src/FulanosTransportes.Api/FulanosTransportes.Api.csproj', '-c', 'Release', '--no-build', '--no-launch-profile'],
    {
      cwd: repoRoot,
      env: {
        ...process.env,
        ASPNETCORE_URLS: url,
        ConnectionStrings__SqlServer:
          process.env.ConnectionStrings__SqlServer ??
          `Server=localhost,1433;Database=FulanosTransportesDb;User Id=sa;Password=${senha};TrustServerCertificate=True;Encrypt=False;`,
        CalculadoraFiscal__BaseUrl: process.env.CalculadoraFiscal__BaseUrl ?? 'http://localhost:8082',
        CalculadoraFiscal__TimeoutMs: '10000',
        Security__ApiKeyHeader: apiKeyHeader,
        Security__ApiKey: apiKey,
        Security__RateLimitPermitLimit: '2',
        Security__RateLimitWindowSeconds: '60'
      },
      windowsHide: true
    }
  );

  proc.stdout?.on('data', (d) => logs.push(String(d)));
  proc.stderr?.on('data', (d) => logs.push(String(d)));

  await aguardarHealth(url, 90_000);
  return { proc, baseURL: url, logs };
}

async function pararProcesso(proc: ChildProcess): Promise<void> {
  if (!proc.pid || proc.killed) return;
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

test.describe('Seguranca da API @security @negative @api', () => {
  test('deve rejeitar requisicao sem API key @negative @security', async () => {
    const ctx = await playwrightRequest.newContext({ baseURL, extraHTTPHeaders: { 'Content-Type': 'application/json' } });
    const response = await ctx.post('/api/v1/operacoes-frete/calcular-tributacao', { data: payloadValidoCte() });
    const body = await response.json();
    const wwwAuthenticate = response.headers()['www-authenticate'];
    await ctx.dispose();

    expect(response.status()).toBe(401);
    expect(body.status).toBe(401);
    expect(body.title).toContain('autenticado');
    expect(wwwAuthenticate).toContain('ApiKey');
    expect(wwwAuthenticate).toContain(`header="${apiKeyHeader}"`);
  });

  test('deve rejeitar requisicao com API key invalida @negative @security', async () => {
    const ctx = await playwrightRequest.newContext({
      baseURL,
      extraHTTPHeaders: { 'Content-Type': 'application/json', [apiKeyHeader]: 'chave-invalida' }
    });
    const response = await ctx.get('/api/v1/operacoes-frete/00000000-0000-0000-0000-000000000000');
    const body = await response.json();
    const wwwAuthenticate = response.headers()['www-authenticate'];
    await ctx.dispose();

    expect(response.status()).toBe(401);
    expect(body.status).toBe(401);
    expect(wwwAuthenticate).toContain('ApiKey');
  });

  test('deve manter health publico sem API key @smoke @security', async () => {
    const ctx = await playwrightRequest.newContext({ baseURL });
    const health = await ctx.get('/health');
    const ready = await ctx.get('/health/ready');
    await ctx.dispose();

    expect(health.status()).toBe(200);
    expect([200, 503]).toContain(ready.status());
  });

  test('deve retornar 429 ao exceder rate limit @negative @security @resilience', async () => {
    const { proc, baseURL: isolatedBaseURL, logs } = await iniciarApiComRateLimitBaixo();
    try {
      const ctx = await playwrightRequest.newContext({
        baseURL: isolatedBaseURL,
        extraHTTPHeaders: { 'Content-Type': 'application/json', [apiKeyHeader]: apiKey }
      });

      const r1 = await ctx.get('/api/v1/operacoes-frete/00000000-0000-0000-0000-000000000000');
      const r2 = await ctx.get('/api/v1/operacoes-frete/00000000-0000-0000-0000-000000000000');
      const r3 = await ctx.get('/api/v1/operacoes-frete/00000000-0000-0000-0000-000000000000');
      const body = await r3.json();
      await ctx.dispose();

      expect(r1.status()).toBe(404);
      expect(r2.status()).toBe(404);
      expect(r3.status()).toBe(429);
      expect(body.status).toBe(429);
      expect(body.title).toContain('Limite');
    } catch (err) {
      console.error('Logs da API (rate-limit):\n' + logs.slice(-60).join(''));
      throw err;
    } finally {
      await pararProcesso(proc);
    }
  });
});
