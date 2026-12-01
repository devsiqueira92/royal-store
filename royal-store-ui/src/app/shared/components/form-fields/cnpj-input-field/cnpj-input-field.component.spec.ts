import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';
import { CnpjInputFieldComponent } from './cnpj-input-field.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CnpjInputFieldComponent],
  template: `<app-cnpj-input-field [parentForm]="form" controlName="cnpj" />`,
})
class HostComponent {
  readonly form = new FormGroup({ cnpj: new FormControl<string | null>(null) });
}

describe('CnpjInputFieldComponent', () => {
  async function setup() {
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideTranslateService({})],
    }).compileComponents();

    const fixture = TestBed.createComponent(HostComponent);
    fixture.autoDetectChanges();
    await fixture.whenStable();

    const input: HTMLInputElement = fixture.nativeElement.querySelector('input');
    return { fixture, input, control: fixture.componentInstance.form.controls.cnpj };
  }

  it('shows the mask while the control keeps the digits only', async () => {
    const { input, control } = await setup();

    input.value = '12345678000195';
    input.dispatchEvent(new Event('input'));

    expect(input.value).toBe('12.345.678/0001-95');
    expect(control.value).toBe('12345678000195');
  });

  it('masks a value set from code', async () => {
    const { fixture, input, control } = await setup();

    control.setValue('12345678000195');
    await fixture.whenStable();

    expect(input.value).toBe('12.345.678/0001-95');
  });

  it('accepts the alphanumeric format, upper-cased', async () => {
    const { input, control } = await setup();

    input.value = '12abc34501de35';
    input.dispatchEvent(new Event('input'));

    expect(input.value).toBe('12.ABC.345/01DE-35');
    expect(control.value).toBe('12ABC34501DE35');
  });

  it('drops punctuation, letters in the check digits and anything past 14 characters', async () => {
    const { input, control } = await setup();

    input.value = '12.ABC.345/01DE-X35999';
    input.dispatchEvent(new Event('input'));

    expect(input.value).toBe('12.ABC.345/01DE-35');
    expect(control.value).toBe('12ABC34501DE35');
  });

  it('clears the control when the field is emptied', async () => {
    const { input, control } = await setup();

    input.value = '';
    input.dispatchEvent(new Event('input'));

    expect(control.value).toBeNull();
  });
});
