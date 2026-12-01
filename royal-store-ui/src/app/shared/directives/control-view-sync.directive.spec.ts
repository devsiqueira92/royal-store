import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';
import { InputFieldComponent } from '../components/form-fields/input-field/input-field.component';

// Mirrors the app: an OnPush page holding an OnPush field, with the control
// changed from code (e.g. a ViaCEP answer) rather than by typing.
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [InputFieldComponent],
  template: `<app-input-field [parentForm]="form" controlName="city" />`,
})
class HostComponent {
  readonly form = new FormGroup({ city: new FormControl<string | null>(null) });
}

describe('ControlViewSyncDirective', () => {
  // A status change (e.g. `disable()`) already refreshes the view through the
  // forms' status signals; a value set on an already disabled control doesn't.
  it('marks an OnPush field filled when a disabled control gets a value from code', async () => {
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideTranslateService({})],
    }).compileComponents();

    const fixture = TestBed.createComponent(HostComponent);
    const city = fixture.componentInstance.form.controls.city;
    city.disable();
    fixture.autoDetectChanges();
    await fixture.whenStable();

    const input: HTMLInputElement = fixture.nativeElement.querySelector('input');
    expect(input.classList).not.toContain('p-filled');

    city.setValue('São Paulo');
    await fixture.whenStable();

    expect(input.classList).toContain('p-filled');
  });
});
