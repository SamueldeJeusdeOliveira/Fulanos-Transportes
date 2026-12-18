import { test, expect } from '@playwright/test';

test('GET /health deve responder 200 @smoke @api', async ({ request }) => {
  const response = await request.get('/health');
  expect(response.status()).toBe(200);
  const body = await response.text();
  expect(body).toContain('Healthy');
});

test('GET /health/ready deve reportar SQL Server e calculadora reais @smoke @api @integration-real', async ({ request }) => {
  const response = await request.get('/health/ready');
  expect(response.status()).toBe(200);

  const body = await response.json();
  expect(body.status).toBe('Healthy');
  expect(body.checks.sqlserver.status).toBe('Healthy');
  expect(body.checks['calculadora-fiscal'].status).toBe('Healthy');
  expect(body.checks['calculadora-fiscal'].data.versaoApp).toBeTruthy();
  expect(body.checks['calculadora-fiscal'].data.versaoDb).toBeTruthy();
});
