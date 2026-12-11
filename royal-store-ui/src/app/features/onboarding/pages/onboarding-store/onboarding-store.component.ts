import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { finalize, Observable } from 'rxjs';
import { Options } from '@app/shared/interceptors/options.interface';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import {
  ACQUISITION_CHANNELS,
  AcquisitionChannel,
  INVENTORY_CONTROLS,
  InventoryControl,
  STORE_SEGMENTS,
  StoreSegment,
  StoreSurvey,
} from '../../interfaces/store-survey.interface';
import { StoreSurveyService } from '../../services/store-survey.service';
import { OnboardingStepActionsComponent } from '../../components/onboarding-step-actions/onboarding-step-actions.component';
import { OnboardingStepPageComponent } from '../../components/onboarding-step-page/onboarding-step-page.component';
import { OnboardingFlowService } from '../../services/onboarding-flow.service';

type YesNo = 'yes' | 'no';

interface StoreSurveyFormControls {
  segment: FormControl<StoreSegment | null>;
  inventoryControl: FormControl<InventoryControl | null>;
  usesManagementSystem: FormControl<YesNo | null>;
  currentSystem: FormControl<string | null>;
  acquisitionChannel: FormControl<AcquisitionChannel | null>;
}

type StoreTexts = Record<'segments' | 'inventoryControls' | 'channels', Record<string, string>>;

/**
 * Admin step — what the store sells, how it tracks stock today, its current system and where it
 * heard of the platform (beta: commercial validation). Required: every question must be answered.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-store',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    InputFieldComponent,
    SelectFieldComponent,
    OnboardingStepActionsComponent,
    OnboardingStepPageComponent,
  ],
  templateUrl: './onboarding-store.component.html',
  styleUrl: './onboarding-store.component.scss',
})
export class OnboardingStoreComponent {
  private readonly flow = inject(OnboardingFlowService);
  private readonly surveyService = inject(StoreSurveyService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);

  protected readonly isLast = computed(() => this.flow.isLast('store'));
  protected readonly finishing = this.flow.finishing;
  protected readonly saving = signal(false);
  protected readonly loading = signal(true);
  /** Answers already on file (a replayed setup): moving on untouched needs no request. */
  private readonly saved = signal(false);

  protected readonly form = new FormGroup<StoreSurveyFormControls>({
    segment: new FormControl(null, Validators.required),
    inventoryControl: new FormControl(null, Validators.required),
    usesManagementSystem: new FormControl(null, Validators.required),
    currentSystem: new FormControl(null, Validators.maxLength(100)),
    acquisitionChannel: new FormControl(null, Validators.required),
  });

  private readonly usesSystem = toSignal(this.form.controls.usesManagementSystem.valueChanges, {
    initialValue: this.form.controls.usesManagementSystem.value,
  });
  protected readonly showCurrentSystem = computed(() => this.usesSystem() === 'yes');

  /** Option labels, in the current language (re-emitted when it changes). */
  private readonly texts = toSignal(this.translate.stream('onboarding.store') as Observable<StoreTexts>, {
    initialValue: null,
  });
  private readonly yesNo = toSignal(
    this.translate.stream(['yes', 'no']) as Observable<Record<YesNo, string>>,
    { initialValue: null },
  );

  protected readonly segmentOptions = computed(() =>
    this.options(STORE_SEGMENTS, this.texts()?.segments),
  );
  protected readonly inventoryOptions = computed(() =>
    this.options(INVENTORY_CONTROLS, this.texts()?.inventoryControls),
  );
  protected readonly channelOptions = computed(() =>
    this.options(ACQUISITION_CHANNELS, this.texts()?.channels),
  );
  protected readonly yesNoOptions = computed<Options[]>(() => {
    const texts = this.yesNo();
    return (['yes', 'no'] as const).map(code => ({ code, description: texts?.[code] ?? code }));
  });

  constructor() {
    this.surveyService
      .get()
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(),
      )
      .subscribe(survey => {
        if (survey && this.form.pristine) {
          this.populate(survey);
          this.saved.set(true);
        }
      });
  }

  protected onBack(): void {
    this.flow.back('store');
  }

  protected onNext(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    if (this.saved() && this.form.pristine) {
      this.flow.next('store');
      return;
    }

    const { segment, inventoryControl, usesManagementSystem, currentSystem, acquisitionChannel } =
      this.form.getRawValue();
    const uses = usesManagementSystem === 'yes';

    this.saving.set(true);
    // A failure shows the global toast and keeps the user here to try again.
    this.surveyService
      .save({
        segment: segment!,
        inventoryControl: inventoryControl!,
        usesManagementSystem: uses,
        currentSystem: uses ? currentSystem?.trim() || null : null,
        acquisitionChannel: acquisitionChannel!,
      })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.saved.set(true);
        this.form.markAsPristine();
        this.flow.next('store');
      });
  }

  private options(codes: readonly string[], texts: Record<string, string> | undefined): Options[] {
    return codes.map(code => ({ code, description: texts?.[code] ?? code }));
  }

  private populate(survey: StoreSurvey): void {
    this.form.reset({
      segment: survey.segment,
      inventoryControl: survey.inventoryControl,
      usesManagementSystem: survey.usesManagementSystem ? 'yes' : 'no',
      currentSystem: survey.currentSystem,
      acquisitionChannel: survey.acquisitionChannel,
    });
  }
}
