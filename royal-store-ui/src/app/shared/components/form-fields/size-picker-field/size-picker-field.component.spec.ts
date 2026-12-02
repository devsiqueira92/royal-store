import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';
import { SizePickerFieldComponent } from './size-picker-field.component';

describe('SizePickerFieldComponent', () => {
  let fixture: ComponentFixture<SizePickerFieldComponent>;
  let form: FormGroup<{ size: FormControl<string | null> }>;

  const host = (): HTMLElement => fixture.nativeElement;
  const systemButton = (index: number): HTMLButtonElement =>
    host().querySelectorAll<HTMLButtonElement>('.size-picker__system')[index];
  const radios = (): HTMLInputElement[] =>
    Array.from(host().querySelectorAll<HTMLInputElement>('.size-picker__radio'));

  const render = async (value: string | null): Promise<void> => {
    form = new FormGroup({ size: new FormControl(value, Validators.required) });
    fixture.componentRef.setInput('parentForm', form);
    fixture.componentRef.setInput('controlName', 'size');
    fixture.componentRef.setInput('label', 'product.form.size');
    await fixture.whenStable();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SizePickerFieldComponent],
      providers: [provideTranslateService()],
    }).compileComponents();
    fixture = TestBed.createComponent(SizePickerFieldComponent);
  });

  it('opens on the tab that holds the saved value and marks it checked', async () => {
    await render('38');

    expect(systemButton(1).getAttribute('aria-pressed')).toBe('true');
    expect(radios().find(r => r.checked)?.value).toBe('38');
  });

  it('writes the picked size to the form control', async () => {
    await render('osfa');

    const medium = radios().find(r => r.value === 'm')!;
    medium.click();
    await fixture.whenStable();

    expect(form.controls.size.value).toBe('m');
    expect(form.controls.size.touched).toBe(true);
  });

  it('keeps "other" open while typing, even when the text matches a chip', async () => {
    await render('osfa');

    systemButton(2).click();
    await fixture.whenStable();

    const input = host().querySelector<HTMLInputElement>('.size-picker__other')!;
    input.value = '3';
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    expect(form.controls.size.value).toBe('3');
    expect(systemButton(2).getAttribute('aria-pressed')).toBe('true');
  });

  it('lists kids and adult numbers in the same tab', async () => {
    await render('8');

    expect(systemButton(1).getAttribute('aria-pressed')).toBe('true');
    const values = radios().map(r => r.value);
    expect(values).toContain('8');
    expect(values).toContain('42');
  });

  it('shows a legacy free-text size under "other"', async () => {
    await render('38/39');

    expect(systemButton(2).getAttribute('aria-pressed')).toBe('true');
    expect(host().querySelector<HTMLInputElement>('.size-picker__other')!.value).toBe('38/39');
  });
});
