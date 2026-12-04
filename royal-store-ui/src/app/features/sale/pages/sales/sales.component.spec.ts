import { signal, WritableSignal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { BehaviorSubject, EMPTY, of, Subject } from 'rxjs';
import { CashShiftFacade } from '@app/features/cash-shift/facade/cash-shift.facade';
import { CategoryFacade } from '@app/features/category/facade/category.facade';
import { DialogManagerService } from '@app/shared/services/dialog.service';
import { NotificationService } from '@app/shared/services/notification.service';
import { initialPagedListState, PagedListState } from '@app/shared/utils/paged-list-state.util';
import { SaleFacade } from '../../facade/sale.facade';
import { GetPosProductsParams } from '../../interfaces/get-pos-products-params.interface';
import { PosProduct } from '../../interfaces/pos-product.interface';
import { EMPTY_SALE_CART, SaleCart } from '../../interfaces/sale-cart.interface';
import { SaleLineItem } from '../../interfaces/sale-line-item.interface';
import { SalesComponent } from './sales.component';

const product = (id: string, stockQuantity = 5): PosProduct =>
  ({
    variantId: id,
    productName: id,
    sku: id,
    barcode: id,
    isStockTracked: true,
    stockQuantity,
    soldOut: stockQuantity === 0,
  }) as PosProduct;

describe('SalesComponent — search and Enter', () => {
  let fixture: ComponentFixture<SalesComponent>;
  let input: HTMLInputElement;
  let searchTerm: WritableSignal<string>;
  let list: WritableSignal<PagedListState<PosProduct, GetPosProductsParams>>;
  let cart$: BehaviorSubject<SaleCart>;
  let answers: Subject<PosProduct | null>[];
  const loadPosProducts = vi.fn();
  const warn = vi.fn();

  beforeEach(() => {
    vi.useFakeTimers();
    loadPosProducts.mockReset();
    warn.mockReset();
    searchTerm = signal('');
    list = signal(initialPagedListState<PosProduct, GetPosProductsParams>());
    cart$ = new BehaviorSubject<SaleCart>(EMPTY_SALE_CART);
    answers = [];

    TestBed.configureTestingModule({
      imports: [SalesComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({}),
        {
          provide: SaleFacade,
          useValue: {
            posProductsList: list,
            searchTerm,
            cart$,
            loadPosProducts,
            setSearchTerm: (term: string) => searchTerm.set(term),
            setCartItems: (items: SaleLineItem[]) => cart$.next({ ...cart$.value, items }),
            findPosProduct: () => {
              const answer = new Subject<PosProduct | null>();
              answers.push(answer);
              return answer;
            },
          },
        },
        { provide: CategoryFacade, useValue: { categories$: of([]), loadCategories: vi.fn() } },
        { provide: CashShiftFacade, useValue: { currentLoaded$: EMPTY, current$: EMPTY } },
        { provide: DialogManagerService, useValue: {} },
        { provide: NotificationService, useValue: { warn } },
      ],
    });
    TestBed.overrideComponent(SalesComponent, {
      set: {
        imports: [],
        template: '<input #searchInput (keydown.enter)="addSearchedProduct($event)" />',
      },
    });

    fixture = TestBed.createComponent(SalesComponent);
    fixture.detectChanges();
    input = fixture.nativeElement.querySelector('input');
  });

  afterEach(() => vi.useRealTimers());

  function scan(code: string): void {
    searchTerm.set(code);
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
  }

  function answer(index: number, found: PosProduct | null): void {
    answers[index].next(found);
    answers[index].complete();
  }

  const inCart = () => cart$.value.items.map(item => item.variantId);

  it('loads once when opened and again only after the typing pauses', () => {
    expect(loadPosProducts).toHaveBeenCalledTimes(1);

    searchTerm.set('an');
    TestBed.tick();
    searchTerm.set('anel');
    TestBed.tick();
    vi.advanceTimersByTime(300);
    TestBed.tick();

    expect(loadPosProducts).toHaveBeenCalledTimes(2);
    expect(loadPosProducts.mock.lastCall?.[0].search).toBe('anel');
  });

  it('adds every product of quick scans not on screen, without erasing the code being typed', () => {
    scan('111');
    scan('222');
    answer(0, product('111'));
    expect(searchTerm()).toBe('222');

    answer(1, product('222'));
    expect(inCart()).toEqual(['111', '222']);
    expect(searchTerm()).toBe('');
  });

  it('adds a product already on screen without asking the API', () => {
    list.update(state => ({ ...state, items: [product('111'), product('222')], hasMore: true }));

    scan('222');

    expect(inCart()).toEqual(['222']);
    expect(answers).toHaveLength(0);
  });

  it('warns about a sold-out scan and keeps working after a failed lookup', () => {
    scan('111');
    answers[0].error(new Error('offline'));
    scan('222');
    answer(1, product('222', 0));

    expect(warn).toHaveBeenCalledTimes(1);
    expect(inCart()).toEqual([]);
  });

  it('keeps the stock limit of an item that is not in the list', () => {
    scan('111');
    answer(0, product('111', 1));
    scan('111');
    answer(1, product('111', 1));

    expect(cart$.value.items[0].quantity).toBe(1);
    expect(warn).toHaveBeenCalledTimes(1);
  });
});
