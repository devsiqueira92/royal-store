import { NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { BreakpointObserver } from '@angular/cdk/layout';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { DialogModule } from 'primeng/dialog';
import { map } from 'rxjs';
import { phoneValidator } from '@app/shared/validators/phone.validator';
import { LaunchIntroComponent } from '../../components/launch-intro/launch-intro.component';
import { LaunchSignupFormComponent } from '../../components/launch-signup-form/launch-signup-form.component';
import { LaunchSignupError, LaunchSignupForm, LaunchTerms } from '../../interfaces/launch.interface';
import { LaunchService } from '../../services/launch.service';

/** Room for the form beside the text. Below it, the form opens in a dialog. */
const ROOM_FOR_PANEL = '(min-width: 64rem) and (min-height: 42rem)';

const PRIVACY_ITEMS = ['who', 'what', 'why', 'visits', 'sharing', 'howLong', 'rights'] as const;

/** What sets the system apart, first what it is made for. Texts under `launch.highlights.<key>`. */
const HIGHLIGHTS = [
  { key: 'fashion', icon: 'pi-tags' },
  { key: 'support', icon: 'pi-map-marker' },
  { key: 'loyalty', icon: 'pi-heart' },
  { key: 'anywhere', icon: 'pi-desktop' },
] as const;

const contactRequired = (form: AbstractControl): ValidationErrors | null =>
  form.get('email')?.value || form.get('phone')?.value ? null : { contactRequired: true };

/** `Validators.email` accepts "a@b" and `Validators.required` accepts blanks; the API refuses both. */
const emailDomain = ({ value }: AbstractControl<string | null>): ValidationErrors | null =>
  !value || /@[^@\s.]+(\.[^@\s.]+)+$/.test(value) ? null : { email: true };
const notBlank = ({ value }: AbstractControl<string | null>): ValidationErrors | null =>
  value?.trim() ? null : { required: true };

/**
 * Public page for stores interested in the launch: plays the opening, then shows the offer and takes the sign-up.
 * Everything fits one screen.
 */
@Component({
  selector: 'app-launch-page',
  imports: [
    NgTemplateOutlet,
    TranslatePipe,
    DialogModule,
    LaunchIntroComponent,
    LaunchSignupFormComponent,
  ],
  templateUrl: './launch-page.component.html',
  styleUrl: './launch-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LaunchPageComponent {
  private readonly launchService = inject(LaunchService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly privacyItems = PRIVACY_ITEMS;
  protected readonly highlights = HIGHLIGHTS;

  protected readonly introDone = signal(false);
  protected readonly formOpen = signal(false);
  protected readonly privacyOpen = signal(false);

  protected readonly terms = signal<LaunchTerms | null>(null);
  protected readonly termsFailed = signal(false);
  protected readonly sending = signal(false);
  protected readonly error = signal<LaunchSignupError | null>(null);
  protected readonly signedUp = signal(false);
  protected readonly formTitle = computed(() =>
    this.signedUp() ? 'launch.success.title' : 'launch.form.title',
  );

  protected readonly hasRoom = toSignal(
    inject(BreakpointObserver)
      .observe(ROOM_FOR_PANEL)
      .pipe(map(({ matches }) => matches)),
    { initialValue: false },
  );

  protected readonly form: LaunchSignupForm = new FormGroup(
    {
      storeName: new FormControl<string | null>(null, [
        Validators.required,
        notBlank,
        Validators.maxLength(150),
      ]),
      email: new FormControl<string | null>(null, [
        Validators.email,
        emailDomain,
        Validators.maxLength(256),
      ]),
      phone: new FormControl<string | null>(null, [phoneValidator]),
      // Never ticked beforehand: the consent is an act of the person (LGPD, Art. 8).
      consent: new FormControl(false, { nonNullable: true, validators: Validators.requiredTrue }),
    },
    { validators: contactRequired },
  );

  constructor() {
    // A visit that could not be counted is no reason to bother the visitor.
    this.launchService
      .registerVisit()
      .pipe(takeUntilDestroyed())
      .subscribe({ error: () => undefined });
    this.loadTerms();
  }

  protected loadTerms(): void {
    this.termsFailed.set(false);
    this.launchService
      .getTerms()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (terms) => this.terms.set(terms),
        error: () => this.termsFailed.set(true),
      });
  }

  protected signUp(): void {
    const terms = this.terms();
    const { storeName, email, phone, consent } = this.form.getRawValue();
    if (!terms || !consent || !storeName || this.sending()) {
      return;
    }

    this.sending.set(true);
    this.error.set(null);
    this.launchService
      .signUp({ storeName, email: email || null, phone: phone || null, termsVersion: terms.version })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.sending.set(false);
          this.signedUp.set(true);
        },
        error: (response: HttpErrorResponse) => {
          this.sending.set(false);
          this.onSignUpFailed(response.status);
        },
      });
  }

  private onSignUpFailed(status: number): void {
    if (status === 409) {
      // Another text was published meanwhile: what they accepted is not it.
      this.error.set('termsChanged');
      this.terms.set(null);
      this.form.controls.consent.reset();
      this.loadTerms();
      return;
    }
    this.error.set(status === 429 ? 'tooMany' : status === 400 ? 'invalid' : 'failed');
  }
}
