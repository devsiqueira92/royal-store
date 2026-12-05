import { BreakpointObserver } from '@angular/cdk/layout';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideTranslateService } from '@ngx-translate/core';
import { BehaviorSubject } from 'rxjs';
import { LaunchIntroComponent } from '../../components/launch-intro/launch-intro.component';
import { LaunchPageComponent } from './launch-page.component';

describe('LaunchPageComponent', () => {
  const room$ = new BehaviorSubject({ matches: true, breakpoints: {} });
  let fixture: ComponentFixture<LaunchPageComponent>;
  let http: HttpTestingController;

  const host = (): HTMLElement => fixture.nativeElement;
  const one = (path: string) => http.expectOne((request) => request.url.endsWith(`/launch/${path}`));
  const submitButton = () => host().querySelector<HTMLButtonElement>('.signup__submit button');

  const open = async (hasRoom = true): Promise<void> => {
    room$.next({ matches: hasRoom, breakpoints: {} });
    fixture = TestBed.createComponent(LaunchPageComponent);
    await fixture.whenStable();
  };

  const openForm = async (): Promise<void> => {
    host().querySelector<HTMLButtonElement>('.launch__cta')!.click();
    await fixture.whenStable();
  };

  const type = (selector: string, value: string): void => {
    const field = host().querySelector<HTMLInputElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
  };

  const submit = async (): Promise<void> => {
    submitButton()!.click();
    await fixture.whenStable();
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: BreakpointObserver, useValue: { observe: () => room$ } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  it('counts a browser once, and again when it could not be counted', async () => {
    await open();
    one('visits').flush(null, { status: 500, statusText: 'Error' });
    await open();
    one('visits').flush(null);
    await open();
    http.expectNone((request) => request.url.endsWith('/launch/visits'));
  });

  it('shows the content only after the opening', async () => {
    await open();
    const content = host().querySelector<HTMLElement & { inert: boolean }>('.launch__reveal')!;
    expect(content.inert).toBe(true);

    fixture.debugElement.query(By.directive(LaunchIntroComponent)).componentInstance.finished.emit();
    await fixture.whenStable();
    expect(content.inert).toBe(false);
  });

  it('opens the form beside the text, or in a dialog without room for it', async () => {
    await open();
    await openForm();
    expect(host().querySelector('.launch__panel app-launch-signup-form')).not.toBeNull();

    room$.next({ matches: false, breakpoints: {} });
    await fixture.whenStable();
    expect(host().querySelector('.launch__panel')).toBeNull();
    expect(document.querySelector('.p-dialog app-launch-signup-form')).not.toBeNull();
  });

  it('asks for a contact and for the consent, which is never ticked beforehand', async () => {
    await open();
    await openForm();
    expect(submitButton()!.disabled).toBe(true);

    one('terms').flush({ version: 3, text: 'Autorizo' });
    await fixture.whenStable();
    expect(host().querySelector<HTMLInputElement>('#launch-consent')!.checked).toBe(false);

    type('input[autocomplete=organization]', 'Loja');
    await submit();
    http.expectNone((request) => request.url.endsWith('/launch/signups'));
    expect(host().textContent).toContain('launch.form.contactRequired');
    expect(host().textContent).toContain('launch.form.consentRequired');
  });

  it('sends the version that was read, and asks again when the text changed', async () => {
    await open();
    one('terms').flush({ version: 3, text: 'Autorizo' });
    await openForm();
    type('input[autocomplete=organization]', 'Loja');
    type('#phone', '(11) 98765-4321');
    host().querySelector<HTMLInputElement>('#launch-consent')!.click();
    await submit();

    const first = one('signups');
    expect(first.request.body).toEqual({
      storeName: 'Loja',
      email: null,
      phone: '11987654321',
      termsVersion: 3,
    });
    first.flush(null, { status: 409, statusText: 'Conflict' });
    one('terms').flush({ version: 4, text: 'Outro texto' });
    await fixture.whenStable();
    expect(host().textContent).toContain('launch.form.error.termsChanged');
    const consent = host().querySelector<HTMLInputElement>('#launch-consent')!;
    expect(consent.checked).toBe(false);

    consent.click();
    await submit();
    const second = one('signups');
    expect(second.request.body.termsVersion).toBe(4);
    second.flush(null);
    await fixture.whenStable();
    expect(host().querySelector('.launch__success')).not.toBeNull();
  });
});
