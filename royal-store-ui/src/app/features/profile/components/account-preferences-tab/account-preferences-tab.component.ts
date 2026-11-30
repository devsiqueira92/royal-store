import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  OnInit,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SkeletonModule } from 'primeng/skeleton';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { Options } from '@app/shared/interceptors/options.interface';
import {
  AccountPreferences,
  PreferencesFormControls,
  ThemePreference,
} from '../../interfaces/user-account.interface';
import { TIME_ZONE_OPTIONS } from '../../mocks/user-profile.mock';
import { AccountFacade } from '../../facade/account.facade';

interface ThemeOption {
  value: ThemePreference;
  icon: string;
  labelKey: string;
}

interface SwitchRow {
  control: 'emailAlerts' | 'whatsappAlerts' | 'browserAlerts';
  icon: string;
  key: string;
}

/** Shown (and saved on the first POST) until the user has preferences of their own. */
const DEFAULT_PREFERENCES: AccountPreferences = {
  notifications: { email: true, whatsapp: false, browser: false },
  communication: { newsletter: false, weeklyReports: false, offers: false },
  theme: 'system',
  language: 'pt',
  timeZone: TIME_ZONE_OPTIONS.includes(
    Intl.DateTimeFormat().resolvedOptions().timeZone,
  )
    ? Intl.DateTimeFormat().resolvedOptions().timeZone
    : 'America/Sao_Paulo',
};

interface CheckRow {
  control: 'newsletter' | 'weeklyReports' | 'offers';
  key: string;
}

/**
 * Tab `preferences` — notification channels, product e-mails, theme and region, stored per user
 * through `api/account/preferences` (NgRx). Theme and language are applied by the store effect.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account-preferences-tab',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    CheckboxModule,
    SelectButtonModule,
    SkeletonModule,
    ToggleSwitchModule,
    SelectFieldComponent,
  ],
  templateUrl: './account-preferences-tab.component.html',
  styleUrl: './account-preferences-tab.component.scss',
})
export class AccountPreferencesTabComponent implements OnInit {
  private readonly facade = inject(AccountFacade);
  private readonly settled = this.facade.settled('preferences');

  /** Null while loading; defaults when the user never saved any (API answered 204). */
  protected readonly preferences = computed<AccountPreferences | null>(() =>
    this.settled() ? (this.facade.preferences() ?? DEFAULT_PREFERENCES) : null,
  );
  protected readonly saving = this.facade.pending('savePreferences');

  protected readonly switches: SwitchRow[] = [
    { control: 'emailAlerts', icon: 'pi pi-envelope', key: 'email' },
    { control: 'whatsappAlerts', icon: 'pi pi-whatsapp', key: 'whatsapp' },
    { control: 'browserAlerts', icon: 'pi pi-bell', key: 'browser' },
  ];

  protected readonly checks: CheckRow[] = [
    { control: 'newsletter', key: 'newsletter' },
    { control: 'weeklyReports', key: 'weeklyReports' },
    { control: 'offers', key: 'offers' },
  ];

  protected readonly themeOptions: ThemeOption[] = [
    {
      value: 'light',
      icon: 'pi pi-sun',
      labelKey: 'account.preferences.theme.light',
    },
    {
      value: 'dark',
      icon: 'pi pi-moon',
      labelKey: 'account.preferences.theme.dark',
    },
    // { value: 'system', icon: 'pi pi-desktop', labelKey: 'account.preferences.theme.system' },
  ];

  protected readonly languageOptions: Options[] = [
    { code: 'pt', description: 'Português (Brasil)' },
    { code: 'en', description: 'English (US)' },
  ];

  protected readonly timeZoneOptions: Options[] = TIME_ZONE_OPTIONS.map(
    zone => ({
      code: zone,
      description: `${zone.replace('America/', '').replace('_', ' ')} (${this.offsetOf(zone)})`,
    }),
  );

  protected readonly form = new FormGroup<PreferencesFormControls>({
    emailAlerts: new FormControl(true, { nonNullable: true }),
    whatsappAlerts: new FormControl(false, { nonNullable: true }),
    browserAlerts: new FormControl(false, { nonNullable: true }),
    newsletter: new FormControl(false, { nonNullable: true }),
    weeklyReports: new FormControl(false, { nonNullable: true }),
    offers: new FormControl(false, { nonNullable: true }),
    theme: new FormControl<ThemePreference>('system', { nonNullable: true }),
    language: new FormControl<'pt' | 'en'>('pt', { nonNullable: true }),
    timeZone: new FormControl('America/Sao_Paulo', { nonNullable: true }),
  });

  constructor() {
    effect(() => {
      const preferences = this.preferences();
      if (preferences) {
        this.populate(preferences);
      }
    });
  }

  ngOnInit(): void {
    this.facade.ensurePreferences();
  }

  protected onReset(): void {
    const preferences = this.preferences();
    if (preferences) {
      this.populate(preferences);
    }
  }

  protected onSubmit(): void {
    const value = this.form.getRawValue();
    const preferences: AccountPreferences = {
      notifications: {
        email: value.emailAlerts,
        whatsapp: value.whatsappAlerts,
        browser: value.browserAlerts,
      },
      communication: {
        newsletter: value.newsletter,
        weeklyReports: value.weeklyReports,
        offers: value.offers,
      },
      theme: value.theme,
      language: value.language,
      timeZone: value.timeZone,
    };

    this.facade.savePreferences(preferences);
  }

  private populate(preferences: AccountPreferences): void {
    this.form.reset({
      emailAlerts: preferences.notifications.email,
      whatsappAlerts: preferences.notifications.whatsapp,
      browserAlerts: preferences.notifications.browser,
      newsletter: preferences.communication.newsletter,
      weeklyReports: preferences.communication.weeklyReports,
      offers: preferences.communication.offers,
      theme: preferences.theme,
      language: preferences.language,
      timeZone: preferences.timeZone,
    });
  }

  /** `GMT-3` for the zone right now, from the browser's own tz database. */
  private offsetOf(timeZone: string): string {
    const part = new Intl.DateTimeFormat('en-US', {
      timeZone,
      timeZoneName: 'shortOffset',
    })
      .formatToParts(new Date())
      .find(p => p.type === 'timeZoneName');
    return part?.value ?? '';
  }
}
