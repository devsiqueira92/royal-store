import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';
import { PhoneInputFieldComponent } from './phone-input-field.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [PhoneInputFieldComponent],
  template: `<app-phone-input-field [parentForm]="form" controlName="phone" />`,
})
class HostComponent {
  readonly form = new FormGroup({ phone: new FormControl<string | null>(null) });
}

describe('PhoneInputFieldComponent', () => {
  async function setup() {
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideTranslateService({})],
    }).compileComponents();

    const fixture = TestBed.createComponent(HostComponent);
    fixture.autoDetectChanges();
    await fixture.whenStable();

    const input: HTMLInputElement = fixture.nativeElement.querySelector('input');
    const control = fixture.componentInstance.form.controls.phone;
    const type = (value: string) => {
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    return { fixture, input, control, type };
  }

  it('masks a landline (10 digits)', async () => {
    const { input, control, type } = await setup();

    type('1134567890');

    expect(input.value).toBe('(11) 3456-7890');
    expect(control.value).toBe('1134567890');
  });

  it('switches to the mobile mask on the 11th digit', async () => {
    const { input, control, type } = await setup();

    type('(11) 9345-67890');

    expect(input.value).toBe('(11) 93456-7890');
    expect(control.value).toBe('11934567890');
  });

  it('goes back to the landline mask when shortened to 10 digits', async () => {
    const { input, type } = await setup();

    type('(11) 93456-7890');
    type('(11) 93456-789');

    expect(input.value).toBe('(11) 9345-6789');
  });

  it('drops letters and anything past 11 digits', async () => {
    const { input, control, type } = await setup();

    type('11a934567890123');

    expect(input.value).toBe('(11) 93456-7890');
    expect(control.value).toBe('11934567890');
  });

  it('masks persisted values by their length', async () => {
    const { fixture, input, control } = await setup();

    control.setValue('11934567890');
    await fixture.whenStable();
    expect(input.value).toBe('(11) 93456-7890');

    control.setValue('1134567890');
    await fixture.whenStable();
    expect(input.value).toBe('(11) 3456-7890');
  });
});
