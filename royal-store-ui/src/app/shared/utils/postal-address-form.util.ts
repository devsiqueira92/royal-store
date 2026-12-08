import { FormControl } from '@angular/forms';
import { Options } from '@app/shared/interceptors/options.interface';
import { ZipCodeAddress } from '@app/shared/interfaces/zip-code-address.interface';

const BRAZILIAN_STATES = [
  'AC',
  'AL',
  'AP',
  'AM',
  'BA',
  'CE',
  'DF',
  'ES',
  'GO',
  'MA',
  'MT',
  'MS',
  'MG',
  'PA',
  'PB',
  'PR',
  'PE',
  'PI',
  'RJ',
  'RN',
  'RS',
  'RO',
  'RR',
  'SC',
  'SP',
  'SE',
  'TO',
];

export const STATE_OPTIONS: Options[] = BRAZILIAN_STATES.map(state => ({
  code: state,
  description: state,
}));

/** Accepts the masked ("01310-100") and bare ("01310100") forms. */
export const ZIP_CODE_PATTERN = /^\d{5}-?\d{3}$/;

/**
 * Filled in from the zip code (ViaCEP). They start disabled, on new and
 * persisted records alike, and only open up for typing when a zip code
 * lookup fails.
 */
export const ZIP_CODE_LOOKUP_FIELDS = [
  'street',
  'neighborhood',
  'city',
  'state',
] as const;

export type ZipCodeLookupField = (typeof ZIP_CODE_LOOKUP_FIELDS)[number];

/**
 * The controls ViaCEP fills in. Usually a form group's own `controls`
 * (customer address, supplier); a form with other names maps them, e.g.
 * billing's `district` as `neighborhood`.
 */
export type ZipCodeLookupControls = Record<
  ZipCodeLookupField,
  FormControl<string | null>
>;

/** Locks the lookup fields; called when the form is built. */
export function lockZipCodeLookupFields(controls: ZipCodeLookupControls): void {
  for (const field of ZIP_CODE_LOOKUP_FIELDS) {
    controls[field].disable();
  }
}

/**
 * Fills in what the zip code lookup answered and keeps the fields locked, so
 * they always match the zip code. Blank answers (zip codes covering a whole
 * town have no street or neighborhood) clear the field instead of keeping a
 * value from another zip code. The complement is the unit, which the zip code
 * doesn't tell, so it is left alone.
 */
export function applyZipCodeLookup(
  controls: ZipCodeLookupControls,
  address: ZipCodeAddress,
): void {
  const answers: Record<ZipCodeLookupField, string> = {
    street: address.street,
    neighborhood: address.neighborhood,
    city: address.city,
    state: address.state,
  };

  for (const field of ZIP_CODE_LOOKUP_FIELDS) {
    const control = controls[field];
    control.setValue(answers[field] || null);
    control.disable();
  }
}

/**
 * The lookup failed: clears what a previous zip code may have filled in, so
 * an address from another zip code isn't saved under this one, and opens the
 * fields for the user to type.
 */
export function openZipCodeLookupFields(controls: ZipCodeLookupControls): void {
  for (const field of ZIP_CODE_LOOKUP_FIELDS) {
    const control = controls[field];
    control.setValue(null);
    control.enable();
  }
}

/**
 * The zip code was left empty or invalid: nothing backs the lookup fields
 * anymore, so they are cleared and locked until a lookup answers.
 */
export function clearZipCodeLookupFields(controls: ZipCodeLookupControls): void {
  for (const field of ZIP_CODE_LOOKUP_FIELDS) {
    const control = controls[field];
    control.setValue(null);
    control.disable();
  }
}
