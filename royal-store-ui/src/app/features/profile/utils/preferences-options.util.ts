import { Options } from '@app/shared/interceptors/options.interface';
import { AccountPreferences } from '../interfaces/user-account.interface';
import { TIME_ZONE_OPTIONS } from '../mocks/user-profile.mock';

const FALLBACK_TIME_ZONE = 'America/Sao_Paulo';

/** Credit card installments a store accepts: 1x (in full) up to 24x, 12x unless chosen otherwise. */
export const MIN_INSTALLMENTS = 1;
export const MAX_INSTALLMENTS_LIMIT = 24;
export const DEFAULT_MAX_INSTALLMENTS = 12;

/** Languages the app is translated into. */
export const LANGUAGE_OPTIONS: Options[] = [
  { code: 'pt', description: 'Português (Brasil)' },
  { code: 'en', description: 'English (US)' },
];

/** The browser's zone when it is one we list, São Paulo otherwise. */
export function defaultTimeZone(): string {
  const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
  return TIME_ZONE_OPTIONS.includes(zone) ? zone : FALLBACK_TIME_ZONE;
}

/** Brazilian zones as `São Paulo (GMT-3)`, the offset read from the browser's tz database. */
export function timeZoneOptions(): Options[] {
  return TIME_ZONE_OPTIONS.map(zone => ({
    code: zone,
    description: `${zone.replace('America/', '').replace('_', ' ')} (${offsetOf(zone)})`,
  }));
}

/** Shown (and saved on the first POST) until the user has preferences of their own. */
export function defaultPreferences(): AccountPreferences {
  return {
    notifications: { email: true, whatsapp: false, browser: false },
    communication: { newsletter: false, weeklyReports: false, offers: false },
    theme: 'system',
    language: 'pt',
    timeZone: defaultTimeZone(),
    useLoyalty: true,
    maxInstallments: DEFAULT_MAX_INSTALLMENTS,
  };
}

/** `GMT-3` for the zone right now. */
function offsetOf(timeZone: string): string {
  const part = new Intl.DateTimeFormat('en-US', {
    timeZone,
    timeZoneName: 'shortOffset',
  })
    .formatToParts(new Date())
    .find(p => p.type === 'timeZoneName');
  return part?.value ?? '';
}
