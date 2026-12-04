import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';
import { CustomerFacade } from '@app/features/customer/facade/customer.facade';
import { CustomerPickerComponent } from './customer-picker.component';

describe('CustomerPickerComponent', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTranslateService(),
        {
          provide: CustomerFacade,
          useValue: { contactTerms$: of([{ version: 1, text: 'Texto' }]), loadContactTerms: vi.fn() },
        },
      ],
    });
  });

  it('registers what the new customer said about being phoned, and asks each one again', async () => {
    const fixture = TestBed.createComponent(CustomerPickerComponent);
    fixture.componentRef.setInput('customers', []);
    fixture.componentRef.setInput('search', new FormControl('Ana', { nonNullable: true }));
    const created = vi.fn();
    fixture.componentInstance.customerCreated.subscribe(created);

    const host: HTMLElement = fixture.nativeElement;
    const click = async (selector: string) => {
      await fixture.whenStable();
      host.querySelector<HTMLElement>(selector)!.click();
      await fixture.whenStable();
    };
    const open = () => click('.customer-picker__create-trigger');
    const box = 'app-contact-consent-field input';
    const cancel = '.customer-picker__create-actions p-button:first-child button';
    const save = '.customer-picker__create-actions p-button:last-child button';

    await open();
    await click(box);
    await click(save);
    expect(created).toHaveBeenLastCalledWith({
      name: 'Ana',
      birthDate: null,
      contactConsent: { accepted: true, termsVersion: 1 },
    });

    // Given up and opened for someone else: nothing is ticked for them.
    await click(cancel);
    await open();
    expect(host.querySelector<HTMLInputElement>(box)!.checked).toBe(false);
    await click(save);
    expect(created.mock.lastCall![0].contactConsent).toBeUndefined();
  });
});
