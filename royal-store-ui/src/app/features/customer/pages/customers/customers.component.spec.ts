import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { CustomerFacade } from '../../facade/customer.facade';
import { customerLink } from '../../utils/customer-link.util';
import { CustomersComponent } from './customers.component';

describe('CustomersComponent', () => {
  const useLoyalty = signal(true);
  const ana = {
    id: '42',
    name: 'Ana Souza',
    loyaltyTierId: 'tier',
    loyaltyTierName: 'Ouro',
    loyaltyTierCashbackPercentage: 5,
    isActive: true,
    cashbackBalance: 10,
  };
  const facade = {
    customers$: of([ana]),
    isLoading$: of(false),
    loadCustomers: vi.fn(),
    loadCustomer: vi.fn(),
    loadCashbackHistory: vi.fn(),
    loadPurchaseHistory: vi.fn(),
    clearSelectedCustomer: vi.fn(),
  };
  const drawer = { openDrawer: vi.fn(), closeDrawer: vi.fn(), sidebarVisible: signal(false) };

  beforeEach(() => {
    vi.clearAllMocks();
    useLoyalty.set(true);
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([{ path: 'customers', component: CustomersComponent }]),
        provideTranslateService(),
        { provide: CustomerFacade, useValue: facade },
        { provide: DetailsSidebarService, useValue: drawer },
        { provide: AccountFacade, useValue: { useLoyalty } },
      ],
    });
  });

  it('opens the customer a link points to, and the same link works again', async () => {
    const harness = await RouterTestingHarness.create();
    const router = TestBed.inject(Router);
    const { commands, queryParams } = customerLink('42');
    const link = router.createUrlTree(commands, { queryParams }).toString();

    await harness.navigateByUrl(link);
    await vi.waitFor(() => expect(router.url).toBe('/customers'));
    await harness.navigateByUrl(link);
    await vi.waitFor(() => expect(router.url).toBe('/customers'));

    expect(facade.loadCustomer.mock.calls).toEqual([['42'], ['42']]);
    expect(drawer.openDrawer).toHaveBeenCalledTimes(2);
    // Nobody else's data on the form while this one loads.
    expect(facade.clearSelectedCustomer.mock.invocationCallOrder[0]).toBeLessThan(
      facade.loadCustomer.mock.invocationCallOrder[0],
    );
  });

  it('opens nobody without a link', async () => {
    await RouterTestingHarness.create('/customers');

    expect(facade.loadCustomers).toHaveBeenCalled();
    expect(drawer.openDrawer).not.toHaveBeenCalled();
  });

  it('lists tier and cashback while the loyalty module is on', async () => {
    const host = (await RouterTestingHarness.create('/customers')).routeNativeElement!;

    expect(host.querySelectorAll('th').length).toBe(7);
    expect(host.textContent).toContain('Ouro');
  });

  it('hides tier and cashback while the loyalty module is off', async () => {
    useLoyalty.set(false);
    const host = (await RouterTestingHarness.create('/customers')).routeNativeElement!;

    expect(host.querySelectorAll('th').length).toBe(5);
    expect(host.querySelectorAll('tbody tr:first-child td').length).toBe(5);
    expect(host.textContent).not.toContain('Ouro');
  });
});
