import { test, expect, request as playwrightRequest } from '@playwright/test';

// Pinagem da calculadora oficial (ADR-0005/0009): a versão local é um gate duro da suíte.
// Para atualizar, bump explícito das refs + rebuild + ajuste destas expectativas (com evidência).
const versaoAppEsperada = process.env.PLAYWRIGHT_CALC_VERSAO_APP ?? '1.0.2';
const versaoDbEsperada = process.env.PLAYWRIGHT_CALC_VERSAO_DB ?? 'V0074';
// Remoto observado em /api/versao/status (evidência 2026-12-17/18, sem tag equivalente no repo da API).
const versaoRemotaEsperada = process.env.PLAYWRIGHT_CALC_REMOTE_VERSION ?? '1.7.3-a286b4b3';
const calcBaseURL = process.env.PLAYWRIGHT_CALC_FISCAL_URL ?? 'http://localhost:8082';

test('readiness deve reportar a versao pinada da calculadora @smoke @api @integration-real', async ({ request }) => {
  const response = await request.get('/health/ready');
  expect(response.status()).toBe(200);

  const body = await response.json();
  const data = body.checks['calculadora-fiscal'].data;
  expect(data.versaoApp).toBe(versaoAppEsperada);
  expect(data.versaoDb).toBe(versaoDbEsperada);
});

test('GET /demo/calc/versao deve reportar a versao pinada da calculadora @smoke @api @integration-real', async ({ request }) => {
  const response = await request.get('/demo/calc/versao');
  expect(response.status()).toBe(200);

  const body = await response.json();
  expect(body.versaoApp).toBe(versaoAppEsperada);
  expect(body.versaoDb).toBe(versaoDbEsperada);
});

test('status remoto da calculadora deve continuar reportando a versao monitorada @monitor @integration-real', async () => {
  const ctx = await playwrightRequest.newContext({ baseURL: calcBaseURL });
  const response = await ctx.get('/api/versao/status');
  const texto = await response.text();
  await ctx.dispose();

  // Monitoramento best-effort: sem o endpoint remoto acessível ou sem versão remota no JSON, pula em vez de bloquear o pin local.
  test.skip(!response.ok(), `Endpoint de status remoto indisponivel (HTTP ${response.status()}); monitoramento best-effort.`);
  test.skip(!/remota/i.test(texto), 'Status remoto nao retornou versao remota (instabilidade/rate limit externo); monitoramento best-effort.');
  expect(texto).toContain(versaoRemotaEsperada);
});
