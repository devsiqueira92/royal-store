import { FormControl } from '@angular/forms';
import { cnpjValidator, isValidCnpj } from './cnpj.validator';

describe('cnpj.validator', () => {
  it('accepts the alphanumeric format (Receita Federal example)', () => {
    expect(isValidCnpj('12ABC34501DE35')).toBe(true);
    expect(isValidCnpj('12.ABC.345/01DE-35')).toBe(true);
    expect(isValidCnpj('12abc34501de35')).toBe(true);
  });

  it('keeps accepting numeric CNPJs', () => {
    expect(isValidCnpj('11222333000181')).toBe(true);
    expect(isValidCnpj('11.222.333/0001-81')).toBe(true);
  });

  it('rejects wrong check digits', () => {
    expect(isValidCnpj('12ABC34501DE36')).toBe(false);
    expect(isValidCnpj('11222333000182')).toBe(false);
  });

  it('rejects letters in the check digits, wrong lengths and repeated characters', () => {
    expect(isValidCnpj('12ABC34501DEA5')).toBe(false);
    expect(isValidCnpj('12ABC34501DE3')).toBe(false);
    expect(isValidCnpj('00000000000000')).toBe(false);
    expect(isValidCnpj('AAAAAAAAAAAAAA')).toBe(false);
  });

  it('reports invalidCnpj and lets empty values through', () => {
    expect(cnpjValidator(new FormControl('12ABC34501DE36'))).toEqual({ invalidCnpj: true });
    expect(cnpjValidator(new FormControl('12ABC34501DE35'))).toBeNull();
    expect(cnpjValidator(new FormControl(null))).toBeNull();
  });
});
