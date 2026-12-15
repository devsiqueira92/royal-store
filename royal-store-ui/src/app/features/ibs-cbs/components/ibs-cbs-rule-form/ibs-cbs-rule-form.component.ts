import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { TaxProfileTemplateFacade } from '@app/core/tax-profile-template/facade/tax-profile-template.facade';
import { ButtonComponent } from '@app/shared/components/button/button.component';
import { IbptTaxAutocompleteComponent } from '@app/shared/components/form-fields/ibpt-tax-autocomplete/ibpt-tax-autocomplete.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { FormLayoutComponent } from '@app/shared/components/layouts/form-layout/form-layout.component';
import { Options } from '@app/shared/interceptors/options.interface';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { IbsCbsFacade } from '../../facade/ibs-cbs.facade';
import { FISCAL_OPERATIONS, FiscalOperation } from '../../interfaces/ibs-cbs.interface';
import { formatNcm, NCM_PREFIX_PATTERN, ncmDigits } from '../../utils/ibs-cbs-rule.util';

const CST_LENGTH = 3;

/** Creates or edits a rule. The drawer makes a new one each time it opens, so it starts from the selected rule. */
@Component({
  selector: 'app-ibs-cbs-rule-form',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    PlainDatePipe,
    ButtonComponent,
    IbptTaxAutocompleteComponent,
    SelectFieldComponent,
    FormLayoutComponent,
  ],
  templateUrl: './ibs-cbs-rule-form.component.html',
  styleUrl: './ibs-cbs-rule-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IbsCbsRuleFormComponent {
  private readonly facade = inject(IbsCbsFacade);
  private readonly sidebar = inject(DetailsSidebarService);
  private readonly translate = inject(TranslateService);
  private readonly profiles = toSignal(inject(TaxProfileTemplateFacade).templates$, {
    initialValue: [],
  });

  protected readonly rule = this.facade.selectedRule();
  protected readonly isSaving = this.facade.isSaving;
  /** A blank form may already repeat the general rule: nothing is wrong until it is submitted. */
  protected readonly submitted = signal(false);

  protected readonly form = new FormGroup({
    operation: new FormControl<FiscalOperation>(this.rule?.operation ?? 'sale', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    taxProfileTemplateId: new FormControl(this.rule?.taxProfileTemplateId ?? null),
    ncmPrefix: new FormControl(this.rule?.ncmPrefix ? formatNcm(this.rule.ncmPrefix) : null, [
      Validators.pattern(NCM_PREFIX_PATTERN),
    ]),
    /** Only narrows the list below; the API takes the CST from the cClassTrib. */
    cst: new FormControl(this.rule?.classificationCode.slice(0, CST_LENGTH) ?? null),
    classificationCode: new FormControl(this.rule?.classificationCode ?? null, [
      Validators.required,
    ]),
  });

  private readonly cst = toSignal(this.form.controls.cst.valueChanges, {
    initialValue: this.form.controls.cst.value,
  });
  private readonly code = toSignal(this.form.controls.classificationCode.valueChanges, {
    initialValue: this.form.controls.classificationCode.value,
  });

  private readonly values = toSignal(this.form.valueChanges, { initialValue: this.form.value });

  /** Another rule already has these conditions. The API refuses it too. */
  protected readonly isDuplicated = computed(() => {
    const { operation, taxProfileTemplateId, ncmPrefix } = this.values();
    return this.facade
      .rules()
      .some(
        other =>
          other.id !== this.rule?.id &&
          other.operation === operation &&
          other.taxProfileTemplateId === (taxProfileTemplateId ?? null) &&
          other.ncmPrefix === ncmDigits(ncmPrefix),
      );
  });

  protected readonly operationOptions: Options[] = FISCAL_OPERATIONS.map(code => ({
    code,
    description: this.translate.instant(`ibsCbs.operations.${code}`),
  }));

  /** The active ones, and the rule's own if it was deactivated since. */
  protected readonly profileOptions = computed<Options[]>(() =>
    this.profiles()
      .filter(({ id, isActive }) => isActive || id === this.rule?.taxProfileTemplateId)
      .map(({ id, name }) => ({ code: id, description: name })),
  );

  protected readonly cstOptions = computed<Options[]>(() =>
    this.facade
      .csts()
      .map(({ code, description }) => ({ code, description: `${code} - ${description}` })),
  );

  protected readonly classificationOptions = computed<Options[]>(() => {
    const cst = this.cst();
    const options = this.facade
      .classifications()
      .filter(({ cstCode }) => !cst || cstCode === cst)
      .map(({ code, name }) => ({ code, description: `${code} - ${name}` }));

    // The code of the rule left the table: shown as such, instead of a field that looks empty.
    const own = this.rule?.classificationCode;
    const isGone = own && !this.facade.classifications().some(({ code }) => code === own);
    return isGone && (!cst || own.startsWith(cst))
      ? [{ code: own, description: `${own} - ${this.translate.instant('ibsCbs.notInForce')}` }, ...options]
      : options;
  });

  protected readonly classification = computed(() =>
    this.facade.classifications().find(({ code }) => code === this.code()),
  );

  constructor() {
    const { cst, classificationCode } = this.form.controls;

    cst.valueChanges.pipe(takeUntilDestroyed()).subscribe(value => {
      if (value && !classificationCode.value?.startsWith(value)) {
        classificationCode.setValue(null);
      }
    });
    classificationCode.valueChanges.pipe(takeUntilDestroyed()).subscribe(value => {
      const own = value?.slice(0, CST_LENGTH);
      if (own && own !== cst.value) {
        cst.setValue(own);
      }
    });

    this.facade.saved$.pipe(takeUntilDestroyed()).subscribe(() => this.close());
  }

  /** From the NCM autocomplete: a code picked from the list or the text typed (a prefix is enough). */
  protected setNcmPrefix(value: string): void {
    const control = this.form.controls.ncmPrefix;
    control.setValue(value.trim() || null);
    control.markAsDirty();
  }

  protected close(): void {
    this.sidebar.closeDrawer();
  }

  protected submit(): void {
    this.submitted.set(true);
    const { operation, taxProfileTemplateId, ncmPrefix, classificationCode } =
      this.form.getRawValue();

    if (this.form.invalid || !classificationCode || this.isDuplicated()) {
      this.form.markAllAsTouched();
      return;
    }

    this.facade.saveRule(this.rule?.id ?? null, {
      operation,
      taxProfileTemplateId,
      ncmPrefix: ncmDigits(ncmPrefix),
      classificationCode,
    });
  }
}
