import { generateSku } from './sku.util';

describe('generateSku', () => {
  const zero = () => 0;

  it('joins the shortened name and a random suffix', () => {
    expect(generateSku('Camiseta Básica Algodão', zero)).toBe('CAMISETABASI-AAAA');
  });

  it('strips accents and symbols', () => {
    expect(generateSku('Calção #1', zero)).toBe('CALCAO1-AAAA');
  });

  it('is only the suffix without a name', () => {
    expect(generateSku(null, zero)).toBe('AAAA');
  });

  it('varies with the random suffix', () => {
    expect(generateSku('Ref', () => 0)).not.toBe(generateSku('Ref', () => 0.99));
  });
});
