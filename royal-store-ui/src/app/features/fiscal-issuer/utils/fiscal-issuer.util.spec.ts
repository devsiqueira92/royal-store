import { FormControl } from '@angular/forms';
import { TaxRegime } from '../interfaces/fiscal-issuer.interface';
import {
  certificateStatusOf,
  enumOptions,
  issuerStateRegistrationValidator,
  issuerZipCodeValidator,
  readFileAsBase64,
} from './fiscal-issuer.util';

describe('fiscal-issuer.util', () => {
  const today = new Date(2026, 11, 8);

  it('rates the certificate by its expiry', () => {
    expect(certificateStatusOf(false, null, today)).toBe('missing');
    expect(certificateStatusOf(true, null, today)).toBe('valid');
    expect(certificateStatusOf(true, '2027-06-01', today)).toBe('valid');
    expect(certificateStatusOf(true, '2027-01-07', today)).toBe('expiring');
    expect(certificateStatusOf(true, '2026-12-08', today)).toBe('expiring');
    expect(certificateStatusOf(true, '2026-12-07', today)).toBe('expired');
  });

  it('accepts digits only as the issuer state registration', () => {
    const errors = (value: string | null) => issuerStateRegistrationValidator(new FormControl(value));
    expect(errors(null)).toBeNull();
    expect(errors('110.042.490.114')).toBeNull();
    expect(errors('ISENTO')).toEqual({ issuerStateRegistration: true });
    expect(errors('1'.repeat(21))).toEqual({ issuerStateRegistration: true });
  });

  it('accepts masked and bare zip codes', () => {
    expect(issuerZipCodeValidator(new FormControl('01310-100'))).toBeNull();
    expect(issuerZipCodeValidator(new FormControl('01310100'))).toBeNull();
    expect(issuerZipCodeValidator(new FormControl('0131'))).toEqual({ invalidZipCode: true });
  });

  it('turns enum values into select options', () => {
    expect(enumOptions([TaxRegime.Mei, TaxRegime.Normal], 'x')).toEqual([
      { code: '4', description: 'x.4' },
      { code: '3', description: 'x.3' },
    ]);
  });

  it('reads a file as base64 without the data-URL prefix', async () => {
    expect(await readFileAsBase64(new Blob(['abc']))).toBe(btoa('abc'));
  });
});
