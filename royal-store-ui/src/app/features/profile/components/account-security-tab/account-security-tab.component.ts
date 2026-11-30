import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { FloatLabelModule } from 'primeng/floatlabel';
import { PasswordModule } from 'primeng/password';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TimelineModule } from 'primeng/timeline';
import { FormErrorComponent } from '@app/shared/components/form-fields/form-error/form-error.component';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { passwordsMatchValidator } from '@app/shared/validators/password-match.validator';
import {
  AccountSecurity,
  ChangePasswordFormControls,
  DeviceType,
  SecurityEventType,
  TwoFactorSetup,
} from '../../interfaces/user-account.interface';
import { AccountFacade } from '../../facade/account.facade';
import { AccountActionService } from '../../services/account-action.service';
import { UserAccountMockService } from '../../services/user-account-mock.service';
import { TwoFactorSetupDialogComponent } from '../two-factor-setup-dialog/two-factor-setup-dialog.component';
import {
  focusFirstInvalid,
  passwordRulesOf,
  passwordRulesValidator,
} from '../../utils/account-validators';

const DEVICE_ICONS: Record<DeviceType, string> = {
  desktop: 'pi pi-desktop',
  mobile: 'pi pi-mobile',
  tablet: 'pi pi-tablet',
};

const EVENT_ICONS: Record<SecurityEventType, string> = {
  login: 'pi pi-sign-in',
  failedLogin: 'pi pi-times-circle',
  passwordChanged: 'pi pi-key',
  twoFactorEnabled: 'pi pi-shield',
  twoFactorDisabled: 'pi pi-shield',
  newDevice: 'pi pi-desktop',
  sessionsEnded: 'pi pi-sign-out',
  accountDeletionRequested: 'pi pi-trash',
};

const RISKY_EVENTS: SecurityEventType[] = [
  'failedLogin',
  'twoFactorDisabled',
  'newDevice',
  'accountDeletionRequested',
];

/**
 * Tab `security` — sessions and the security log come from `api/account/*` (NgRx); password and
 * 2FA have no endpoints yet and stay on the mock service.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account-security-tab',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    DialogModule,
    FloatLabelModule,
    PasswordModule,
    SkeletonModule,
    TagModule,
    TimelineModule,
    FormErrorComponent,
    PlainDatePipe,
    TwoFactorSetupDialogComponent,
  ],
  providers: [AccountActionService],
  templateUrl: './account-security-tab.component.html',
  styleUrl: './account-security-tab.component.scss',
})
export class AccountSecurityTabComponent implements OnInit {
  private readonly accountService = inject(UserAccountMockService);
  private readonly facade = inject(AccountFacade);
  private readonly actions = inject(AccountActionService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Password + 2FA state (mock). Its sessions/activity are ignored: those come from the API. */
  private readonly mockSecurity = signal<AccountSecurity | null>(null);
  private readonly sessionsSettled = this.facade.settled('sessions');
  private readonly activitySettled = this.facade.settled('activity');

  protected readonly security = computed<AccountSecurity | null>(() => {
    const mock = this.mockSecurity();
    if (!mock || !this.sessionsSettled() || !this.activitySettled()) {
      return null;
    }
    return { ...mock, sessions: this.facade.sessions(), activity: this.facade.activity() };
  });
  protected readonly twoFactorSetup = signal<TwoFactorSetup | null>(null);

  protected readonly changingPassword = computed(() => this.actions.isPending('changePassword'));
  protected readonly startingTwoFactor = computed(() => this.actions.isPending('startTwoFactor'));
  protected readonly confirmingTwoFactor = computed(() => this.actions.isPending('enableTwoFactor'));
  protected readonly disablingTwoFactor = computed(() => this.actions.isPending('disableTwoFactor'));
  protected readonly endingSessions = this.facade.pending('endOtherSessions');

  protected readonly deviceIcons = DEVICE_ICONS;

  protected readonly passwordForm = new FormGroup<ChangePasswordFormControls>(
    {
      currentPassword: new FormControl(null, [Validators.required]),
      password: new FormControl(null, [Validators.required, passwordRulesValidator]),
      confirmPassword: new FormControl(null, [Validators.required]),
    },
    { validators: passwordsMatchValidator() },
  );

  /** Live checklist under the strength meter: which rule is still missing. */
  private readonly newPassword = toSignal(this.passwordForm.controls.password.valueChanges, {
    initialValue: null,
  });
  protected readonly ruleChecks = computed(() => {
    const rules = passwordRulesOf(this.newPassword());
    return [
      { key: 'length', met: rules.length },
      { key: 'letter', met: rules.letter },
      { key: 'number', met: rules.number },
    ];
  });

  protected readonly twoFactorEnabled = computed(() => this.security()?.twoFactor.enabled ?? false);
  protected readonly otherSessions = computed(
    () => this.security()?.sessions.filter(session => !session.isCurrent).length ?? 0,
  );

  protected readonly setupOpen = signal(false);
  protected readonly backupCodesOpen = signal(false);
  protected readonly codesCopied = signal(false);

  constructor() {
    // Enrolment confirmed → swap the setup dialog for the backup codes.
    effect(() => {
      if (this.twoFactorEnabled() && this.setupOpen()) {
        this.setupOpen.set(false);
        this.backupCodesOpen.set(true);
      }
    });
  }

  ngOnInit(): void {
    this.facade.loadSecurity();
    this.actions.load(this.accountService.getSecurity(), security => this.mockSecurity.set(security));
  }

  protected eventIcon(type: SecurityEventType): string {
    return EVENT_ICONS[type];
  }

  protected isRisky(type: SecurityEventType): boolean {
    return RISKY_EVENTS.includes(type);
  }

  protected onChangePassword(): void {
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      focusFirstInvalid(this.host.nativeElement);
      return;
    }

    const { currentPassword, password } = this.passwordForm.getRawValue();
    const request = { currentPassword: currentPassword!, password: password! };
    this.actions.run('changePassword', this.accountService.changePassword(request), security => {
      this.mockSecurity.set(security);
      this.passwordForm.reset();
      this.actions.toast('passwordChanged');
    });
  }

  protected onStartTwoFactor(): void {
    this.setupOpen.set(true);
    this.twoFactorSetup.set(null);
    this.actions.run('startTwoFactor', this.accountService.startTwoFactorSetup(), setup =>
      this.twoFactorSetup.set(setup),
    );
  }

  protected onConfirmTwoFactor(code: string): void {
    this.actions.run('enableTwoFactor', this.accountService.confirmTwoFactor(code), security => {
      this.mockSecurity.set(security);
      this.twoFactorSetup.set(null);
      this.actions.toast('twoFactorEnabled');
    });
  }

  protected onDisableTwoFactor(): void {
    this.actions.confirm('disableTwoFactor', () =>
      this.actions.run('disableTwoFactor', this.accountService.disableTwoFactor(), security => {
        this.mockSecurity.set(security);
        this.actions.toast('twoFactorDisabled', 'warn');
      }),
    );
  }

  protected onEndOtherSessions(): void {
    this.actions.confirm('endOtherSessions', () =>
      this.facade.endOtherSessions(),
    );
  }

  protected openBackupCodes(): void {
    this.codesCopied.set(false);
    this.backupCodesOpen.set(true);
  }

  protected async copyBackupCodes(): Promise<void> {
    await navigator.clipboard.writeText(this.backupCodes().join('\n'));
    this.codesCopied.set(true);
  }

  protected downloadBackupCodes(): void {
    const content = `Royal Store — backup codes\n\n${this.backupCodes().join('\n')}\n`;
    const url = URL.createObjectURL(new Blob([content], { type: 'text/plain' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'royal-store-backup-codes.txt';
    link.click();
    URL.revokeObjectURL(url);
  }

  private backupCodes(): string[] {
    return this.security()?.twoFactor.backupCodes ?? [];
  }
}
