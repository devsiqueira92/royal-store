import { provideHttpClient } from '@angular/common/http';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { MessageService } from 'primeng/api';
import { BehaviorSubject, EMPTY, of } from 'rxjs';
import { LoyaltyTierFacade } from '@app/core/loyalty-tier/facade/loyalty-tier.facade';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { CustomerFacade } from '../../facade/customer.facade';
import { Customer } from '../../interfaces/customer.interface';
import { CustomerFormComponent } from './customer-form.component';

describe('CustomerFormComponent', () => {
  const ana: Customer = {
    id: '42',
    name: 'Ana Souza',
    contactConsent: { acceptedAt: '2026-12-03T15:00:00Z', termsVersion: 1 },
    loyaltyTierId: 'tier',
    loyaltyTierName: 'Standard',
    loyaltyTierCashbackPercentage: 0,
    isActive: true,
    cashbackBalance: null,
    addresses: [],
  };
  const selectedCustomer$ = new BehaviorSubject<Customer | null>(null);
  const useLoyalty = signal(true);
  const loadLoyaltyTierOptions = vi.fn();
  const facade = {
    selectedCustomer$,
    cashbackHistory$: of([]),
    isLoadingHistory$: of(false),
    customerRfm$: of(null),
    rfmScores$: of([]),
    recentPurchases$: of([]),
    isLoadingPurchases$: of(false),
    isSaving$: of(false),
    contactTerms$: of([{ version: 1, text: 'Texto' }]),
    saved$: EMPTY,
    loadContactTerms: vi.fn(),
    createCustomer: vi.fn(),
    updateCustomer: vi.fn(),
  };

  const render = async (customer: Customer | null) => {
    selectedCustomer$.next(customer);
    const fixture = TestBed.createComponent(CustomerFormComponent);
    await fixture.whenStable();
    const host: HTMLElement = fixture.nativeElement;
    return {
      host,
      name: host.querySelector<HTMLInputElement>('input')!,
      box: host.querySelector<HTMLInputElement>('app-contact-consent-field input')!,
      save: async () => {
        await fixture.whenStable();
        host.querySelector<HTMLButtonElement>('.customer-form__footer app-button:last-child button')!.click();
      },
    };
  };

  beforeEach(() => {
    vi.clearAllMocks();
    useLoyalty.set(true);
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideTranslateService(),
        MessageService,
        { provide: CustomerFacade, useValue: facade },
        {
          provide: LoyaltyTierFacade,
          useValue: { loyaltyTierOptions$: of([]), loadLoyaltyTierOptions },
        },
        { provide: DetailsSidebarService, useValue: { contentToRender: signal(null) } },
        { provide: AccountFacade, useValue: { useLoyalty } },
      ],
    });
  });

  it('registers what a new customer said about being phoned', async () => {
    const form = await render(null);
    form.name.value = 'Ana';
    form.name.dispatchEvent(new Event('input'));
    form.box.click();
    await form.save();

    expect(facade.createCustomer).toHaveBeenCalledExactlyOnceWith(
      expect.objectContaining({ name: 'Ana', contactConsent: { accepted: true, termsVersion: 1 } }),
    );
  });

  it('sends the acceptance of a registered customer only when it changes', async () => {
    const form = await render(ana);
    expect(form.box.checked).toBe(true);
    await form.save();
    expect(facade.updateCustomer.mock.lastCall![1].contactConsent).toBeUndefined();

    form.box.click();
    await form.save();
    expect(facade.updateCustomer.mock.lastCall![1].contactConsent).toEqual({ accepted: false });
  });

  it('shows the tier field while the loyalty module is on', async () => {
    const form = await render(ana);

    expect(form.host.querySelector('app-select-field')).not.toBeNull();
    expect(loadLoyaltyTierOptions).toHaveBeenCalled();
  });

  it('hides the tier field and sends no tier while the loyalty module is off', async () => {
    useLoyalty.set(false);
    const form = await render(ana);

    expect(form.host.querySelector('app-select-field')).toBeNull();
    expect(loadLoyaltyTierOptions).not.toHaveBeenCalled();

    await form.save();
    expect(facade.updateCustomer.mock.lastCall![1].loyaltyTierId).toBeNull();
  });
});
