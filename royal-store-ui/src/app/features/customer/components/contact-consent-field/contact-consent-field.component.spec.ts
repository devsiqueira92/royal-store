import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { BehaviorSubject } from 'rxjs';
import { CustomerFacade } from '../../facade/customer.facade';
import { ContactConsent, ContactTerms } from '../../interfaces/contact-consent.interface';
import { ContactConsentFieldComponent } from './contact-consent-field.component';

describe('ContactConsentFieldComponent', () => {
  const published: ContactTerms[] = [
    { version: 1, text: 'Primeiro texto' },
    { version: 2, text: 'Texto atual' },
  ];
  const contactTerms$ = new BehaviorSubject<ContactTerms[]>([]);
  const loadContactTerms = vi.fn();

  const render = async (consent: ContactConsent | null, terms = published) => {
    contactTerms$.next(terms);
    const fixture = TestBed.createComponent(ContactConsentFieldComponent);
    fixture.componentRef.setInput('consent', consent);
    await fixture.whenStable();

    const host: HTMLElement = fixture.nativeElement;
    const box = host.querySelector('input')!;
    return {
      box,
      text: () => host.querySelector('.contact-consent__text')?.textContent,
      status: () => host.querySelector('.contact-consent__status')?.textContent?.trim(),
      request: () => fixture.componentInstance.request(),
      click: async () => {
        box.click();
        await fixture.whenStable();
      },
    };
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTranslateService(),
        { provide: CustomerFacade, useValue: { contactTerms$, loadContactTerms } },
      ],
    });
  });

  it('asks with the current text and sends the version that was on the screen', async () => {
    const field = await render(null);
    expect(loadContactTerms).toHaveBeenCalled();
    expect(field.box.checked).toBe(false);
    expect([field.text(), field.status()]).toEqual(['Texto atual', 'customer.contactConsent.ask']);

    await field.click();
    expect(field.request()).toEqual({ accepted: true, termsVersion: 2 });
    expect(field.status()).toBe('customer.contactConsent.willAccept');

    await field.click();
    expect(field.request()).toBeNull();
  });

  it('shows what they accepted, even when it is not the current text', async () => {
    const field = await render({ acceptedAt: '2026-12-03T15:00:00Z', termsVersion: 1 });
    expect(field.box.checked).toBe(true);
    expect([field.text(), field.status()]).toEqual([
      'Primeiro texto',
      'customer.contactConsent.accepted',
    ]);
    expect(field.request()).toBeNull();

    await field.click();
    expect(field.request()).toEqual({ accepted: false });
    expect(field.status()).toBe('customer.contactConsent.willWithdraw');

    // Back to how it was: the date and the version stay, so there is nothing to send.
    await field.click();
    expect(field.request()).toBeNull();
  });

  it('cannot be accepted without its text, and can always be taken back', async () => {
    expect((await render(null, [])).box.disabled).toBe(true);

    const field = await render({ acceptedAt: '2026-12-03T15:00:00Z', termsVersion: 1 }, []);
    expect(field.box.disabled).toBe(false);
    await field.click();
    expect(field.request()).toEqual({ accepted: false });
  });
});
