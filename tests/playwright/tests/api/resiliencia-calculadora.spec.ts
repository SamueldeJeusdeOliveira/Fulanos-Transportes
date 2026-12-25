import { test, expect, request as playwrightRequest } from '@playwright/test';
import { spawn, ChildProcess } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { payloadValidoCte } from '../../src/support/payloads';

const apiKeyHeader = process.env.API_KEY_HEADER ?? 'X-Api-Key';
const apiKey = process.env.API_KEY ?? 'dev-local-api-key';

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

async function aguardarHealth(baseURL: string, timeoutMs: number): Promise<void> {
  const inicio = Date.now();
  while (Date.now() - inicio < timeoutMs) {
    try {
      const ctx = await playwrightRequest.newContext({ baseURL });
      const resp = await ctx.get('/health');
      await ctx.dispose();
      if (resp.ok()) return;
    } catch {
      // ainda iniciando
    }
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error(`API nao ficou pronta em ${baseURL} dentro de ${timeoutMs}ms`);
}

async function iniciarApiIndisponivelCalc(): Promise<{ proc: ChildProcess; baseURL: string; logs: string[] }> {
  const repoRoot = path.resolve(__dirname, '../../../..');
  const senha = lerEnvLocal('MSSQL_SA_PASSWORD') ?? 'TroqueEstaSenhaForte@2026!';
  const baseURL = 'http://localhost:5081';
  const logs: string[] = [];

  const proc = spawn(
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
        CalculadoraFiscal__BaseUrl: 'http://127.0.0.1:59999',
        CalculadoraFiscal__TimeoutMs: '1500',
        Security__ApiKeyHeader: apiKeyHeader,
        Security__ApiKey: apiKey,
        Security__RateLimitPermitLimit: '100',
        Security__RateLimitWindowSeconds: '30'
      },
      windowsHide: true
    }
  );

  proc.stdout?.on('data', (d) => logs.push(String(d)));
  proc.stderr?.on('data', (d) => logs.push(String(d)));

  await aguardarHealth(baseURL, 90_000);
  return { proc, baseURL, logs };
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

test.describe('Resiliencia da integracao fiscal @resilience @negative', () => {
  test('deve retornar erro controlado e marcar readiness como indisponivel quando calculadora fiscal estiver indisponivel', async () => {
    const { proc, baseURL, logs } = await iniciarApiIndisponivelCalc();
    try {
      const ctx = await playwrightRequest.newContext({
        baseURL,
        extraHTTPHeaders: { 'Content-Type': 'application/json', [apiKeyHeader]: apiKey }
      });
      const response = await ctx.post('/api/v1/operacoes-frete/calcular-tributacao', { data: payloadValidoCte({ operacaoIdExterno: `res-${Date.now()}` }) });
      const body = await response.json();

      const readiness = await ctx.get('/health/ready');
      const readinessBody = await readiness.json();
      await ctx.dispose();

      expect([502, 503, 504]).toContain(response.status());
      expect(body.status).toBe('ErroIntegracao');
      expect(Array.isArray(body.erros)).toBe(true);
      expect(body.erros.length).toBeGreaterThan(0);
      expect(['FT-INT-INSTABILIDADE', 'FT-INT-TIMEOUT']).toContain(body.erros[0].codigo);

      expect(readiness.status()).toBe(503);
      expect(readinessBody.status).toBe('Unhealthy');
      expect(readinessBody.checks.sqlserver.status).toBe('Healthy');
      expect(readinessBody.checks['calculadora-fiscal'].status).toBe('Unhealthy');
    } catch (err) {
      console.error('Logs da API (resiliencia):\n' + logs.slice(-60).join(''));
      throw err;
    } finally {
      await pararProcesso(proc);
    }
  });
});
