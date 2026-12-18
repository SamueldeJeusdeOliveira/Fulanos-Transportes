import { test, expect } from '@playwright/test';

test('GET /health deve responder 200 @smoke @api', async ({ request }) => {
  const response = await request.get('/health');
  expect(response.status()).toBe(200);
  const body = await response.text();
  expect(body).toContain('Healthy');
});
