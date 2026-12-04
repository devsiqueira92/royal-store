import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { SaleService } from './sale.service';

describe('SaleService', () => {
  let service: SaleService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(SaleService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('sends the POS filters and the page', () => {
    const http = TestBed.inject(HttpTestingController);

    service
      .getProducts({ categoryId: 'cat-1', inStockOnly: true, search: 'anel' }, { cursor: 'next' })
      .subscribe();
    service.getProducts().subscribe();

    const [filtered, all] = http.match(request => request.url.endsWith('/api/sales/products'));
    expect(filtered.request.params.toString()).toBe(
      'page-size=30&cursor=next&category-id=cat-1&in-stock=true&search=anel',
    );
    expect(all.request.params.toString()).toBe('page-size=30');
  });
});
