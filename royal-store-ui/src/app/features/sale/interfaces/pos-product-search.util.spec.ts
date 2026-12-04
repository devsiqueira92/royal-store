import { PosProduct } from './pos-product.interface';
import { singlePosMatch } from './pos-product-search.util';

const product = (productName: string, sku: string, barcode: string | null): PosProduct =>
  ({ variantId: sku, productName, sku, barcode }) as PosProduct;

const ring = product('Anel Prata', 'ANL-01', '7890000000017');
const ringGold = product('Anel Ouro', 'ANL-02', '7890000000024');
const necklace = product('Colar', 'COL-01', '78900000000');

describe('singlePosMatch', () => {
  it('returns the only product the search found', () => {
    expect(singlePosMatch([ring], 'prata', true)).toBe(ring);
  });

  it('is null when the search is ambiguous or blank', () => {
    expect(singlePosMatch([ring, ringGold], 'anel', true)).toBeNull();
    expect(singlePosMatch([ring], ' ', true)).toBeNull();
  });

  it('does not trust a lone product while the list may have others', () => {
    expect(singlePosMatch([ring], 'anel', false)).toBeNull();
  });

  it('prefers an exact barcode over partial matches, even in an incomplete list', () => {
    // "78900000000" is also part of the other two barcodes.
    expect(singlePosMatch([ring, ringGold, necklace], '78900000000', false)).toBe(necklace);
  });
});
