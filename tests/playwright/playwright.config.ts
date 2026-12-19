import { defineConfig } from '@playwright/test';

const baseURL = process.env.PLAYWRIGHT_BASE_URL ?? 'http://localhost:5080';
const apiKeyHeader = process.env.API_KEY_HEADER ?? 'X-Api-Key';
const apiKey = process.env.API_KEY ?? 'dev-local-api-key';

export default defineConfig({
  testDir: './tests',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  workers: 1,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL,
    extraHTTPHeaders: {
      'Content-Type': 'application/json',
      [apiKeyHeader]: apiKey
    },
    trace: 'retain-on-failure'
  },
  timeout: 60_000
});
