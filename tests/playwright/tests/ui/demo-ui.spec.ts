import { test, expect } from '@playwright/test';

const apiKey = process.env.API_KEY ?? 'dev-local-api-key';

test.describe('Testador HTML (/demo) @ui @smoke', () => {
  // Evita que o extraHTTPHeaders global (X-Api-Key) do playwright.config.ts
  // seja injetado automaticamente pelo BrowserContext nas requisicoes fetch() da UI.
  test.use({ extraHTTPHeaders: {} });
  test('deve renderizar controles principais com acessibilidade', async ({ page }) => {
    // Arrange / Act
    await page.goto('/demo/api-tester.html');

    // Assert
    await expect(page.getByRole('heading', { name: 'Fulanos Transportes' })).toBeVisible();
    await expect(page.getByLabel('Header da chave')).toHaveValue('X-Api-Key');
    await expect(page.getByLabel('Chave de API')).toBeVisible();
    await expect(page.getByRole('button', { name: '/health', exact: true })).toBeVisible();
    await expect(page.getByRole('button', { name: 'POST cálculo válido' })).toBeVisible();
    await expect(page.getByRole('status')).toBeVisible();
  });

  test('deve executar GET /health pela interface e exibir status 200', async ({ page }) => {
    // Arrange
    await page.goto('/demo/api-tester.html');

    // Act
    await page.getByRole('button', { name: '/health', exact: true }).click();

    // Assert
    await expect(page.getByRole('status')).toContainText('200');
    await expect(page.getByLabel('Corpo da resposta da API')).toContainText('Healthy');
  });

  test('deve exibir erro 401 ao clicar em Sem chave (401)', async ({ page }) => {
    // Arrange
    await page.goto('/demo/api-tester.html');

    // Act
    await page.getByRole('button', { name: 'Sem chave (401)' }).click();

    // Assert
    await expect(page.getByRole('status')).toContainText('401');
  });

  test('deve calcular operacao valida e preencher ID da ultima operacao @integration-real', async ({ page }) => {
    // Arrange
    await page.goto('/demo/api-tester.html');
    await page.getByLabel('Chave de API').fill(apiKey);

    // Act
    await page.getByRole('button', { name: 'POST cálculo válido' }).click();

    // Assert
    await expect(page.getByRole('status')).toContainText('201');
    await expect(page.getByLabel('ID da última operação')).not.toHaveValue('');
  });
});
