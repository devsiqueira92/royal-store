import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';
import { DocumentInputFieldComponent } from './document-input-field.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DocumentInputFieldComponent],
  template: `<app-document-input-field [parentForm]="form" controlName="document" />`,
})
class HostComponent {
  readonly form = new FormGroup({ document: new FormControl<string | null>(null) });
}

describe('DocumentInputFieldComponent', () => {
  async function setup() {
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideTranslateService({})],
    }).compileComponents();

    const fixture = TestBed.createComponent(HostComponent);
    fixture.autoDetectChanges();
    await fixture.whenStable();

    const input: HTMLInputElement = fixture.nativeElement.querySelector('input');
    const control = fixture.componentInstance.form.controls.document;
    const type = (value: string) => {
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    return { fixture, input, control, type };
  }

  it('masks up to 11 digits as a CPF', async () => {
    const { input, control, type } = await setup();

    type('12345678909');

    expect(input.value).toBe('123.456.789-09');
    expect(control.value).toBe('12345678909');
  });

  it('switches to the CNPJ mask from the 12th character', async () => {
    const { input, control, type } = await setup();

    type('123.456.789-091');

    expect(input.value).toBe('12.345.678/9091');
    expect(control.value).toBe('123456789091');
  });

  it('switches to the CNPJ mask on the first letter', async () => {
    const { input, control, type } = await setup();

    type('12abc34501de35');

    expect(input.value).toBe('12.ABC.345/01DE-35');
    expect(control.value).toBe('12ABC34501DE35');
  });

  it('goes back to the CPF mask when shortened to 11 digits', async () => {
    const { input, type } = await setup();

    type('12.345.678/9091');
    type('12.345.678/909');

    expect(input.value).toBe('123.456.789-09');
  });

  it('masks persisted values by their length', async () => {
    const { fixture, input, control } = await setup();

    control.setValue('11222333000181');
    await fixture.whenStable();
    expect(input.value).toBe('11.222.333/0001-81');

    control.setValue('12345678909');
    await fixture.whenStable();
    expect(input.value).toBe('123.456.789-09');
  });
});
