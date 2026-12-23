import { test, expect } from '@playwright/test';

test('GET /demo/api-tester.html deve servir a pagina do testador @smoke @api', async ({ request }) => {
  const response = await request.get('/demo/api-tester.html');
  expect(response.status()).toBe(200);
  expect(response.headers()['content-type']).toContain('text/html');
  const body = await response.text();
  expect(body).toContain('Fulanos Transportes');
  expect(body).toContain('/demo/calc/versao');
});

test('GET /demo/calc/versao deve reportar a calculadora fiscal @smoke @api @integration-real', async ({ request }) => {
  const response = await request.get('/demo/calc/versao');
  expect(response.status()).toBe(200);
  const body = await response.json();
  expect(body.versaoApp).toBeTruthy();
  expect(body.versaoDb).toBeTruthy();
});
