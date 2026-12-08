import { ChangeDetectionStrategy, Component, computed, effect, inject, input, untracked } from '@angular/core';
import { AbstractControl, FormGroup, ValidationErrors, ValidatorFn } from '@angular/forms';
import { FiscalCodeFacade } from '@app/core/fiscal-code/facade/fiscal-code.facade';
import { FiscalCodeKind } from '@app/core/fiscal-code/interfaces/fiscal-code.interface';
import { Options } from '@app/shared/interceptors/options.interface';
import { SelectFieldComponent } from '../select-field/select-field.component';

/**
 * A code of an official fiscal table (CFOP, CSOSN/CST of ICMS, CST of PIS/COFINS), picked from the list the API
 * narrows to the store's regime. A value already stored that is not in the list (e.g. PIS/COFINS 01 for a MEI) shows
 * `fiscalCodeNotInList` until it is replaced.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-fiscal-code-select-field',
  imports: [SelectFieldComponent],
  template: `
    <app-select-field
      [parentForm]="parentForm()"
      [controlName]="controlName()"
      [label]="label()"
      [options]="options()"
      [loading]="loading()"
      [filter]="true"
      [showClear]="true"
    />
  `,
})
export class FiscalCodeSelectFieldComponent {
  readonly parentForm = input.required<FormGroup>();
  readonly controlName = input.required<string>();
  readonly kind = input.required<FiscalCodeKind>();
  readonly label = input<string>();

  private readonly facade = inject(FiscalCodeFacade);

  protected readonly loading = this.facade.isLoading;

  private readonly codes = computed(() => this.facade.codes()?.[this.kind()] ?? null);

  protected readonly options = computed<Options[]>(() =>
    (this.codes() ?? []).map(({ code, description }) => ({ code, description: `${code} - ${description}` })),
  );

  /** Codes the control accepts; empty until the list is loaded, and the API still checks on save. */
  private allowed: ReadonlySet<string> = new Set();

  private readonly inList: ValidatorFn = (control: AbstractControl<string | null>): ValidationErrors | null => {
    const value = control.value?.trim();
    return !value || this.allowed.size === 0 || this.allowed.has(value) ? null : { fiscalCodeNotInList: true };
  };

  constructor() {
    this.facade.load();

    effect(() => {
      const codes = this.codes();
      const control = this.parentForm().controls[this.controlName()];
      untracked(() => {
        this.allowed = new Set((codes ?? []).map(c => c.code));
        if (!control.hasValidator(this.inList)) {
          control.addValidators(this.inList);
        }
        control.updateValueAndValidity({ emitEvent: false });
        // An old code out of the table is shown at once, not only after the user touches the field.
        if (control.hasError('fiscalCodeNotInList')) {
          control.markAsTouched();
        }
      });
    });
  }
}
