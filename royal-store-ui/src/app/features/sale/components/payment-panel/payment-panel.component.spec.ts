import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { BehaviorSubject } from 'rxjs';
import { PaymentMethodFacade } from '@app/features/payment-method/facade/payment-method.facade';
import { PaymentMethod } from '@app/features/payment-method/interfaces/payment-method.interface';
import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import { PaymentState } from '../../interfaces/payment.interface';
import { PaymentPanelComponent } from './payment-panel.component';

const method = (type: PaymentMethodType, name: string, config: Partial<PaymentMethod> = {}): PaymentMethod => ({
  id: name,
  name,
  paymentMethod: type,
  paymentType: String(type).padStart(2, '0'),
  maxInstallments: 1,
  acceptedBrands: [],
  fees: [],
  passFeesToCustomer: false,
  settlementDays: 0,
  settlementIntervalDays: 0,
  discount: 0,
  active: true,
  ...config,
});

describe('PaymentPanelComponent', () => {
  const credit = method(PaymentMethodType.CreditCard, 'Crédito', {
    maxInstallments: 3,
    acceptedBrands: ['visa', 'elo'],
  });
  const methods$ = new BehaviorSubject<PaymentMethod[]>([]);
  let fixture: ComponentFixture<PaymentPanelComponent>;
  let state: PaymentState;

  const root = (): HTMLElement => fixture.nativeElement;
  const texts = (selector: string): string[] =>
    [...root().querySelectorAll(selector)].map(element => element.textContent?.trim() ?? '');
  const click = async (selector: string, text: string): Promise<void> => {
    [...root().querySelectorAll<HTMLElement>(selector)].find(e => e.textContent?.includes(text))?.click();
    await fixture.whenStable();
  };
  const pick = (name: string): Promise<void> => click('.methods__tile', name);
  const hasInstallments = (): boolean => !!root().querySelector('p-select');
  const setInstallments = async (count: number): Promise<void> => {
    fixture.componentInstance['form'].controls.card.controls.installments.setValue(count);
    await fixture.whenStable();
  };

  beforeEach(async () => {
    methods$.next([
      credit,
      method(PaymentMethodType.DebitCard, 'Débito', { acceptedBrands: ['mastercard'] }),
      method(PaymentMethodType.StoreCard, 'Crediário'),
      method(PaymentMethodType.BankSlip, 'Boleto', { maxInstallments: 2 }),
      method(PaymentMethodType.PixStatic, 'Pix'),
    ]);
    TestBed.configureTestingModule({
      imports: [PaymentPanelComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideTranslateService(),
        {
          provide: PaymentMethodFacade,
          useValue: { activePaymentMethods$: methods$, loadPaymentMethods: () => undefined },
        },
      ],
    });
    fixture = TestBed.createComponent(PaymentPanelComponent);
    fixture.componentInstance.paymentChange.subscribe(value => (state = value));
    fixture.componentRef.setInput('total', 300);
    fixture.componentRef.setInput('due', 300);
    await fixture.whenStable();
  });

  it("offers the card's own brands and installments", async () => {
    await pick('Crédito');

    expect(texts('.card-payment__flag')).toEqual(['Visa', 'Elo']);
    expect(hasInstallments()).toBe(true);
    expect(state.valid).toBe(false);

    await click('.card-payment__flag', 'Elo');
    await setInstallments(3);
    expect(state).toMatchObject({
      valid: true,
      details: { card: { flag: 'elo', type: 'credit', installments: 3 } },
    });
  });

  it('hides the installments of a method paid in full, and picks its only brand', async () => {
    await pick('Crédito');
    await click('.card-payment__flag', 'Visa');
    await pick('Débito');

    expect(hasInstallments()).toBe(false);
    expect(texts('.card-payment__flag[aria-checked="true"]')).toEqual(['Mastercard']);
    expect(state).toMatchObject({
      valid: true,
      details: { card: { flag: 'mastercard', type: 'debit', installments: 1 } },
    });
  });

  it('offers every brand when the card has none configured', async () => {
    await pick('Crediário');
    expect(texts('.card-payment__flag')).toHaveLength(9);
  });

  it('splits a method that is not a card, without asking for a brand', async () => {
    await pick('Boleto');
    expect(texts('.card-payment__flag')).toEqual([]);
    expect(hasInstallments()).toBe(true);
    expect(state).toMatchObject({ valid: true, details: { card: null } });

    await setInstallments(2);
    expect(state.details.card).toEqual({ flag: null, type: null, installments: 2 });
  });

  it('tells the fees the customer pays, for the brand and installments chosen', async () => {
    const fees = [
      { type: 'acquirer' as const, valueType: 'percentage' as const, value: 5, brand: 'elo' as const, installments: 3, period: null, description: null },
    ];
    methods$.next([{ ...credit, fees, passFeesToCustomer: true }]);
    await pick('Crédito');
    await click('.card-payment__flag', 'Elo');
    expect(state.details.passedFees).toEqual({ rate: 0, fixed: 0 });
    await setInstallments(3);
    expect(state.details.passedFees).toEqual({ rate: 0.05, fixed: 0 });

    methods$.next([{ ...credit, fees }]);
    await fixture.whenStable();
    expect(state.details.passedFees).toEqual({ rate: 0, fixed: 0 });
  });

  it('starts over when the method changes', async () => {
    await pick('Crédito');
    await click('.card-payment__flag', 'Visa');
    await setInstallments(3);

    await pick('Pix');
    expect(root().querySelector('app-card-payment-form')).toBeNull();
    expect(state).toMatchObject({ valid: true, details: { methodId: 'Pix', card: null } });

    await pick('Boleto');
    expect(state.details.card).toBeNull();
  });

  it('follows the configuration when the catalog is reloaded', async () => {
    await pick('Crédito');
    await click('.card-payment__flag', 'Visa');
    await setInstallments(3);

    methods$.next([{ ...credit, maxInstallments: 2, acceptedBrands: ['mastercard', 'elo'] }]);
    await fixture.whenStable();

    expect(state).toMatchObject({ valid: false, details: { card: { flag: null, installments: 2 } } });
  });
});
