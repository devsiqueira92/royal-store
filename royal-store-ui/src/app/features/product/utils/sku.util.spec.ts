import { generateSku } from './sku.util';

describe('generateSku', () => {
  const zero = () => 0;

  it('joins the first three characters of the category and a random suffix', () => {
    expect(generateSku('Camisetas', zero)).toBe('CAM-AAAA');
  });

  it('strips accents, spaces and symbols before taking the prefix', () => {
    expect(generateSku('Ácido & Cia', zero)).toBe('ACI-AAAA');
    expect(generateSku('Á #1', zero)).toBe('A1-AAAA');
  });

  it('is only the suffix without a category', () => {
    expect(generateSku(null, zero)).toBe('AAAA');
  });

  it('varies with the random suffix', () => {
    expect(generateSku('Ref', () => 0)).not.toBe(generateSku('Ref', () => 0.99));
  });
});
