import { APIRequestContext } from '@playwright/test';

export const apiKeyHeader = process.env.API_KEY_HEADER ?? 'X-Api-Key';
export const apiKey = process.env.API_KEY ?? 'dev-local-api-key';

export function authHeaders(): Record<string, string> {
  return { [apiKeyHeader]: apiKey };
}

export function postJson(request: APIRequestContext, url: string, data: unknown) {
  return request.post(url, { data, headers: authHeaders() });
}

export function getJson(request: APIRequestContext, url: string) {
  return request.get(url, { headers: authHeaders() });
}
