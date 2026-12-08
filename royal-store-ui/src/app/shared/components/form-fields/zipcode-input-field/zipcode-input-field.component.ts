import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import {
  takeUntilDestroyed,
  toObservable,
  toSignal,
} from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  ReactiveFormsModule,
  UntypedFormGroup,
  Validators,
} from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { FloatLabelModule } from 'primeng/floatlabel';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import {
  defer,
  finalize,
  map,
  Observable,
  startWith,
  switchMap,
} from 'rxjs';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { FormErrorComponent } from '../form-error/form-error.component';
import { ZipCodeService } from '@app/shared/services/zip-code.service';
import { ZipCodeAddress } from '@app/shared/interfaces/zip-code-address.interface';
import {
  applyMask,
  maskInputElement,
  onlyDigits,
  ZIP_CODE_MASK,
} from '@app/shared/utils/mask.util';
import { ControlViewSyncDirective } from '@app/shared/directives/control-view-sync.directive';

const ZIP_CODE_LENGTH = 8;

type ZipCodeLookupStatus = 'idle' | 'loading' | 'found' | 'notFound';

interface LookupResult {
  digits: string;
  found: boolean;
}

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-zipcode-input-field',
  imports: [
    ReactiveFormsModule,
    ControlViewSyncDirective,
    InputTextModule,
    MessageModule,
    FloatLabelModule,
    IconFieldModule,
    InputIconModule,
    TranslatePipe,
    FormErrorComponent,
  ],
  templateUrl: './zipcode-input-field.component.html',
  styleUrl: './zipcode-input-field.component.scss',
})
export class ZipcodeInputFieldComponent {
  private readonly zipCodeService = inject(ZipCodeService);

  parentForm = input.required<UntypedFormGroup>();
  controlName = input.required<string>();
  label = input<string>();
  placeholder = input<string>();
  id = input<string>();
  /**
   * Defaults to `off` for the app's internal forms (product, customer, …),
   * where browser suggestions are noise. Sign-in and sign-up screens pass a
   * real token (`email`, `username`, …) so password managers and autofill can
   * do their job — blanket `autocomplete="off"` is the documented anti-pattern.
   */
  autocomplete = input<string>('off');

  blurred = output<void>();
  /** ViaCEP resolved the zip code the user settled on. */
  addressFound = output<ZipCodeAddress>();
  /** ViaCEP doesn't know the zip code or couldn't be reached. */
  addressNotFound = output<string>();
  /** The user left the field empty or with an incomplete/invalid zip code. */
  invalidZipCode = output<void>();

  protected readonly control = computed<AbstractControl<string | null>>(
    () => this.parentForm().controls[this.controlName()],
  );

  private readonly loading = signal(false);
  private readonly lastLookup = signal<LookupResult | null>(null);

  /** Digits currently in the field, whoever wrote them (user, reset, patch). */
  private readonly currentDigits = toSignal(
    toObservable(this.control).pipe(
      switchMap(control =>
        control.valueChanges.pipe(startWith(control.value)),
      ),
      map(onlyDigits),
    ),
    { initialValue: '' },
  );

  /**
   * The result icon only describes the zip code still in the field: editing
   * it hides the icon, typing the same zip code back shows it again.
   */
  protected readonly status = computed<ZipCodeLookupStatus>(() => {
    if (this.loading()) {
      return 'loading';
    }
    const last = this.lastLookup();
    if (!last || last.digits !== this.currentDigits()) {
      return 'idle';
    }
    return last.found ? 'found' : 'notFound';
  });

  protected readonly Validators = Validators;

  constructor() {
    // Re-subscribes if the parent swaps the form or control name.
    toObservable(this.control)
      .pipe(
        switchMap(control =>
          control.valueChanges.pipe(
            startWith(control.value),
            map(() => control),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(control => this.maskValue(control));

    toObservable(this.control)
      .pipe(
        switchMap(control => this.zipCodeService.settledZipCodes(control)),
        switchMap(digits =>
          this.lookup(digits).pipe(map(address => ({ digits, address }))),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(({ digits, address }) => this.emitLookup(digits, address));
  }

  protected onInput(event: Event): void {
    const masked = maskInputElement(
      event.target as HTMLInputElement,
      ZIP_CODE_MASK,
    );
    // The value accessor may have already written the raw text; this keeps
    // the control in sync without echoing back to the element.
    if (this.control().value !== masked) {
      this.control().setValue(masked, { emitModelToViewChange: false });
    }
  }

  protected onBlur(): void {
    this.blurred.emit();

    const control = this.control();
    if (control.disabled) {
      return;
    }
    if (onlyDigits(control.value).length !== ZIP_CODE_LENGTH || control.invalid) {
      this.invalidZipCode.emit();
    }
  }

  /**
   * `loading` covers the request only: it turns on when the lookup starts and
   * off when it answers, is superseded by a newer zip code or the field goes away.
   */
  private lookup(digits: string): Observable<ZipCodeAddress | null> {
    return defer(() => {
      this.loading.set(true);
      return this.zipCodeService.lookup(digits);
    }).pipe(finalize(() => this.loading.set(false)));
  }

  /**
   * Values written by code (a persisted record loaded with `reset`/`patchValue`)
   * come from the API as bare digits; typed ones are already masked by `onInput`.
   */
  private maskValue(control: AbstractControl<string | null>): void {
    const masked = applyMask(control.value, ZIP_CODE_MASK);
    if (control.value && masked !== control.value) {
      control.setValue(masked, { emitEvent: false });
    }
  }

  private emitLookup(digits: string, address: ZipCodeAddress | null): void {
    this.lastLookup.set({ digits, found: !!address });
    if (address) {
      this.addressFound.emit(address);
      return;
    }
    this.addressNotFound.emit(digits);
  }
}
