export const baseURL = process.env.PLAYWRIGHT_BASE_URL ?? 'http://localhost:5080';

export function payloadValidoCte(overrides: Record<string, unknown> = {}) {
  return {
    operacaoIdExterno: `op-${Date.now()}`,
    dataOperacao: '2027-01-01',
    cClassTrib: '000001',
    ncm: '01012100',
    baseCalculo: 1000.0,
    valorImpostoSeletivo: 0.0,
    cliente: { nome: 'Cliente Teste LTDA', documento: '12345678000199' },
    origem: { uf: 'SP', municipio: 'Sao Paulo' },
    destino: { uf: 'RJ', municipio: 'Rio de Janeiro' },
    aliquotasEfetivas: {
      fatorR: false,
      impedimentoSublimite: false,
      anexoI: { pCbsSn: '1.0000', pIbsSn: '0.1000' },
      anexoII: { pCbsSn: '1.0000', pIbsSn: '0.1000' },
      anexoIII: { pCbsSn: '1.0000', pIbsSn: '0.1000', semRedistribuicaoIss: { pCbsSn: '1.0000', pIbsSn: '0.1000' } },
      anexoIV: { pCbsSn: '1.0000', pIbsSn: '0.1000', semRedistribuicaoIss: { pCbsSn: '1.0000', pIbsSn: '0.1000' } },
      anexoV: { pCbsSn: '1.0000', pIbsSn: '0.1000', semRedistribuicaoIss: { pCbsSn: '1.0000', pIbsSn: '0.1000' } }
    },
    ...overrides
  };
}
