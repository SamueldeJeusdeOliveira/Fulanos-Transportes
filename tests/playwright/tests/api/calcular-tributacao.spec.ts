import { test, expect } from '@playwright/test';
import { payloadValidoCte } from '../../src/support/payloads';

test.describe('Calculo de tributacao de frete CT-e (Simples Nacional)', () => {
  test('deve calcular tributacao real e persistir operacao @smoke @api @integration-real', async ({ request }) => {
    const payload = payloadValidoCte({ operacaoIdExterno: `e2e-${Date.now()}` });

    const post = await request.post('/api/v1/operacoes-frete/calcular-tributacao', { data: payload });
    expect(post.status()).toBe(201);
    const body = await post.json();

    expect(body.status).toBe('Calculado');
    expect(body.tpDoc).toBe('57');
    expect(body.cAtivSn).toBe('05');
    expect(body.operacaoId).toBeTruthy();
    expect(body.totalCbs).toBe(10);
    expect(body.totalIbs).toBe(1);
    expect(body.totalTributos).toBe(11);
    expect(body.calculadoraVersaoApp).toBeTruthy();
    expect(body.calculadoraVersaoDb).toBeTruthy();
    expect(body.erros).toEqual([]);

    const get = await request.get(`/api/v1/operacoes-frete/${body.operacaoId}`);
    expect(get.status()).toBe(200);
    const salvo = await get.json();
    expect(salvo.operacaoId).toBe(body.operacaoId);
    expect(salvo.status).toBe('Calculado');
    expect(salvo.totalTributos).toBe(11);
    expect(salvo.resultadoCalculadora).toBeTruthy();
  });

  test('deve rejeitar payload sem campos obrigatorios @negative @api', async ({ request }) => {
    const post = await request.post('/api/v1/operacoes-frete/calcular-tributacao', {
      data: { dataOperacao: '2027-01-01', baseCalculo: 0 }
    });
    expect(post.status()).toBe(400);
    const body = await post.json();
    expect(body.status).toBe('Invalido');
    expect(Array.isArray(body.erros)).toBe(true);
    expect(body.erros.length).toBeGreaterThan(0);
  });

  test('deve mapear VSN-015 quando data nao vigente @negative @integration-real', async ({ request }) => {
    const payload = payloadValidoCte({ dataOperacao: '2026-12-17', operacaoIdExterno: `e2e-vsn015-${Date.now()}` });
    const post = await request.post('/api/v1/operacoes-frete/calcular-tributacao', { data: payload });
    expect(post.status()).toBe(422);
    const body = await post.json();
    expect(body.status).toBe('ErroIntegracao');
    expect(body.erros.some((e: { codigo: string }) => e.codigo === 'VSN-015')).toBe(true);
  });

  test('deve mapear VSN-022 quando cClassTrib incompativel com tpDoc @negative @integration-real', async ({ request }) => {
    const payload = payloadValidoCte({ cClassTrib: '200049', operacaoIdExterno: `e2e-vsn022-${Date.now()}` });
    const post = await request.post('/api/v1/operacoes-frete/calcular-tributacao', { data: payload });
    expect(post.status()).toBe(422);
    const body = await post.json();
    expect(body.status).toBe('Inconsistente');
    expect(body.erros.some((e: { codigo: string }) => e.codigo === 'VSN-022')).toBe(true);
    expect(body.operacaoId).toBeTruthy();
  });

  test('deve retornar 404 para operacao inexistente @negative @api', async ({ request }) => {
    const get = await request.get('/api/v1/operacoes-frete/00000000-0000-0000-0000-000000000000');
    expect(get.status()).toBe(404);
    const body = await get.json();
    expect(body.status).toBe(404);
  });
});
