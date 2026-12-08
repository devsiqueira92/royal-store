import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { Options } from '@app/shared/interceptors/options.interface';
import { ZIP_CODE_PATTERN } from '@app/shared/utils/postal-address-form.util';
import { FiscalEnvironment, TaxRegime } from '../interfaces/fiscal-issuer.interface';

/** Days before expiry when the certificate starts to warn. */
export const CERTIFICATE_WARNING_DAYS = 30;

export const TAX_REGIME_VALUES: readonly TaxRegime[] = [
  TaxRegime.Mei,
  TaxRegime.SimplesNacional,
  TaxRegime.SimplesNacionalExcessoSublimite,
  TaxRegime.Normal,
];

export const ENVIRONMENT_VALUES: readonly FiscalEnvironment[] = [
  FiscalEnvironment.Homologation,
  FiscalEnvironment.Production,
];

/** `select-field` options: the code is the enum number as text, the description a translation key. */
export const enumOptions = <T extends number>(values: readonly T[], prefix: string): Options[] =>
  values.map(value => ({ code: String(value), description: `${prefix}.${value}` }));

/** An NFC-e issuer is an ICMS taxpayer: digits only (up to 20), never "ISENTO". Empty passes: pair with `required`. */
export const issuerStateRegistrationValidator: ValidatorFn = (
  control: AbstractControl<string | null>,
): ValidationErrors | null => {
  const value = (control.value ?? '').replace(/[.\-/\s]/g, '');
  if (!value) {
    return null;
  }
  return /^\d{1,20}$/.test(value) ? null : { issuerStateRegistration: true };
};

export type CertificateStatus = 'missing' | 'valid' | 'expiring' | 'expired';

/** `expiresOn` is `yyyy-MM-dd`; `today` is injected so it can be tested. */
export const certificateStatusOf = (
  registered: boolean,
  expiresOn: string | null,
  today: Date = new Date(),
): CertificateStatus => {
  if (!registered) {
    return 'missing';
  }
  if (!expiresOn) {
    return 'valid';
  }
  const [year, month, day] = expiresOn.split('-').map(Number);
  const expiry = Date.UTC(year, month - 1, day);
  const now = Date.UTC(today.getFullYear(), today.getMonth(), today.getDate());
  const daysLeft = Math.round((expiry - now) / 86_400_000);
  if (daysLeft < 0) {
    return 'expired';
  }
  return daysLeft <= CERTIFICATE_WARNING_DAYS ? 'expiring' : 'valid';
};

/** Base64 of a file, without the `data:...;base64,` prefix the browser adds. */
export const readFileAsBase64 = (file: Blob): Promise<string> =>
  new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const result = String(reader.result ?? '');
      resolve(result.slice(result.indexOf(',') + 1));
    };
    reader.onerror = () => reject(reader.error);
    reader.readAsDataURL(file);
  });

/** Masked ("01310-100") or bare zip code, with the same error key as the other address forms. Empty passes. */
export const issuerZipCodeValidator: ValidatorFn = (
  control: AbstractControl<string | null>,
): ValidationErrors | null => {
  const value = control.value ?? '';
  return !value || ZIP_CODE_PATTERN.test(value) ? null : { invalidZipCode: true };
};
