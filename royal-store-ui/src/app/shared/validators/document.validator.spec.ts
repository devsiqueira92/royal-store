import { FormControl } from '@angular/forms';
import { documentValidator, isValidCpf, isValidDocument } from './document.validator';

describe('document.validator', () => {
  it('validates CPF check digits', () => {
    expect(isValidCpf('123.456.789-09')).toBe(true);
    expect(isValidCpf('12345678900')).toBe(false);
    expect(isValidCpf('11111111111')).toBe(false);
    expect(isValidCpf('1234567890A')).toBe(false);
  });

  it('accepts a CPF or either CNPJ format', () => {
    expect(isValidDocument('12345678909')).toBe(true);
    expect(isValidDocument('11.222.333/0001-81')).toBe(true);
    expect(isValidDocument('12.ABC.345/01DE-35')).toBe(true);
  });

  it('rejects other lengths and wrong check digits', () => {
    expect(isValidDocument('123456789')).toBe(false);
    expect(isValidDocument('12ABC34501DE36')).toBe(false);
  });

  it('reports invalidDocument and lets empty values through', () => {
    expect(documentValidator(new FormControl('12345678900'))).toEqual({ invalidDocument: true });
    expect(documentValidator(new FormControl(null))).toBeNull();
  });
});
