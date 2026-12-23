import { test, expect } from '@playwright/test';

test('GET /openapi/v1.json deve estar disponivel quando OpenApi:Enabled=true @smoke @api', async ({ request }) => {
  const response = await request.get('/openapi/v1.json');
  expect(response.status()).toBe(200);
  const body = await response.json();
  expect(body.openapi).toBeTruthy();
  expect(body.paths?.['/api/v1/operacoes-frete/calcular-tributacao']).toBeTruthy();
});
