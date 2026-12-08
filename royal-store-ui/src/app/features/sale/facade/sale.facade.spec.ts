import { TestBed } from '@angular/core/testing';
import { provideMockStore } from '@ngrx/store/testing';
import { provideMockActions } from '@ngrx/effects/testing';
import { firstValueFrom, of } from 'rxjs';
import { PosProduct } from '../interfaces/pos-product.interface';
import { SaleService } from '../services/sale.service';
import { initialSaleState } from '../store/sale.reducer';
import { SaleFacade } from './sale.facade';

const product = (sku: string, barcode: string, soldOut = false): PosProduct =>
  ({ variantId: sku, sku, barcode, soldOut }) as PosProduct;

describe('SaleFacade.findPosProduct', () => {
  const getProducts = vi.fn();

  function find(items: PosProduct[], search: string, inStockOnly: boolean, hasMore = false) {
    getProducts.mockReset().mockReturnValue(of({ items, nextCursor: null, hasMore }));
    TestBed.configureTestingModule({
      providers: [
        provideMockStore({ initialState: { sale: initialSaleState } }),
        provideMockActions(() => of()),
        { provide: SaleService, useValue: { getProducts } },
      ],
    });
    return firstValueFrom(
      TestBed.inject(SaleFacade).findPosProduct({ categoryId: 'c', inStockOnly, search }),
    );
  }

  it('finds a scanned product even sold out, so the cashier is told', async () => {
    const soldOut = product('A', '789', true);

    expect(await find([soldOut], '789', true)).toBe(soldOut);
    expect(getProducts).toHaveBeenCalledWith({ categoryId: 'c', search: '789' }, { pageSize: 100 });
  });

  it('ignores sold-out products in a text search while they are hidden', async () => {
    const inStock = product('A', '1');
    const items = [inStock, product('B', '2', true)];

    expect(await find(items, 'anel', true)).toBe(inStock);
  });

  it('adds nothing when the search is ambiguous', async () => {
    expect(await find([product('A', '1'), product('B', '2')], 'anel', false)).toBeNull();
  });
});
