import { FormControl } from '@angular/forms';
import { isValidPhone, phoneValidator } from './phone.validator';

describe('phone.validator', () => {
  it('accepts landlines and mobiles with DDD, masked or not', () => {
    expect(isValidPhone('1134567890')).toBe(true);
    expect(isValidPhone('(11) 3456-7890')).toBe(true);
    expect(isValidPhone('11934567890')).toBe(true);
    expect(isValidPhone('(11) 93456-7890')).toBe(true);
  });

  it('rejects a DDD with zero, an 11-digit number not starting with 9 and wrong lengths', () => {
    expect(isValidPhone('0134567890')).toBe(false);
    expect(isValidPhone('11834567890')).toBe(false);
    expect(isValidPhone('113456789')).toBe(false);
    expect(isValidPhone('119345678901')).toBe(false);
  });

  it('reports invalidPhone and lets empty values through', () => {
    expect(phoneValidator(new FormControl('113456789'))).toEqual({ invalidPhone: true });
    expect(phoneValidator(new FormControl(null))).toBeNull();
  });
});
