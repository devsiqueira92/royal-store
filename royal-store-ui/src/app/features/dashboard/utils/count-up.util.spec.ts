import { countUpFrame, digitsOf, formatInto } from './count-up.util';

describe('count-up', () => {
  it('reads all digits as one number', () => {
    expect(digitsOf('R$ 1.234,56')).toBe(123456);
    expect(digitsOf('—')).toBe(0);
  });

  it('writes a smaller value into the target layout, dropping unused leading slots', () => {
    expect(formatInto('R$ 1.234,56', 4567)).toBe('R$ 45,67');
    expect(formatInto('R$ 1.234,56', 123456)).toBe('R$ 1.234,56');
    expect(formatInto('1.024', 24)).toBe('24');
    expect(formatInto('12,5%', 3)).toBe('0,3%');
  });

  it('keeps one digit before decimals', () => {
    expect(formatInto('R$ 1.234,56', 5)).toBe('R$ 0,05');
    expect(formatInto('R$ 1.234,56', 0)).toBe('R$ 0,00');
  });

  it('keeps signs and text outside the number', () => {
    expect(formatInto('-R$ 10,00', 500)).toBe('-R$ 5,00');
    expect(formatInto('sem dados', 5)).toBe('sem dados');
  });

  it('interpolates from the previous value and lands exactly on the target', () => {
    expect(countUpFrame('R$ 2,00', 100, 0.5)).toBe('R$ 1,50');
    expect(countUpFrame('R$ 2,00', 100, 1)).toBe('R$ 2,00');
  });
});
