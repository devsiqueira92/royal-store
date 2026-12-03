import { formatNumberInput, NumberInputFormat, readNumberInput, readPastedNumber } from './number-input.util';

const percent: NumberInputFormat = { decimals: 2, allowNegative: true, emptyIsZero: false };

/** Types key by key with the caret at the end, as the field does; "<" is backspace. */
const type = (keys: string, format = percent, start = ''): { text: string; value: number | null } =>
  [...keys].reduce<{ text: string; value: number | null }>(
    ({ text, value }, key) =>
      key === '<'
        ? readNumberInput(text.slice(0, -1), format, { previous: value, deleting: true })
        : readNumberInput(text + key, format, { previous: value }),
    { text: start, value: start ? Number(start) : null },
  );

describe('number input filled from the right', () => {
  it('places the decimals without a separator, and ignores one that is typed', () => {
    expect(type('3')).toEqual({ text: '0.03', value: 0.03 });
    expect(type('315')).toEqual({ text: '3.15', value: 3.15 });
    expect(type('3,15')).toEqual({ text: '3.15', value: 3.15 });
    expect(type('5', percent, '12.00')).toEqual({ text: '120.05', value: 120.05 });
  });

  it('accepts a minus before, in the middle or after, and takes it back', () => {
    expect(type('-')).toEqual({ text: '-', value: null });
    expect(type('-315').value).toBe(-3.15);
    expect(type('3-15').value).toBe(-3.15);
    expect(type('315-')).toEqual({ text: '-3.15', value: -3.15 });
    expect(type('315--').value).toBe(3.15);
    expect(type('-0').value).toBe(0);
    expect(type('-315', { ...percent, allowNegative: false }).value).toBe(3.15);
  });

  it('can be emptied with backspace', () => {
    expect(type('315<')).toEqual({ text: '0.31', value: 0.31 });
    expect(type('5<')).toEqual({ text: '0.00', value: 0 });
    expect(type('5<<')).toEqual({ text: '', value: null });
    expect(type('-5<<')).toEqual({ text: '', value: null });
    expect(type('0')).toEqual({ text: '0.00', value: 0 });
  });

  it('keeps currency at zero when emptied', () => {
    const currency = { decimals: 2, allowNegative: false, emptyIsZero: true };
    expect(readNumberInput('', currency)).toEqual({ text: '0.00', value: 0 });
    expect(type('5<<', currency)).toEqual({ text: '0.00', value: 0 });
    expect(type('123456', currency).value).toBe(1234.56);
  });

  it('follows the number of decimals', () => {
    expect(type('500', { ...percent, decimals: 3 }).text).toBe('0.500');
    expect(type('12', { ...percent, decimals: 0 })).toEqual({ text: '12', value: 12 });
  });

  it('leaves free typing alone', () => {
    const free = { ...percent, decimals: null };
    expect(readNumberInput('2,', free)).toEqual({ text: '2,', value: 2 });
    expect(readNumberInput('2,5', free)).toEqual({ text: '2,5', value: 2.5 });
    expect(readNumberInput('', free)).toEqual({ text: '', value: null });
  });

  it('formats what comes from the control', () => {
    expect([formatNumberInput(12, 2), formatNumberInput(-5.5, 2), formatNumberInput('7.2', 2)]).toEqual([
      '12.00',
      '-5.50',
      '7.20',
    ]);
    expect([formatNumberInput(null, 2), formatNumberInput('', 2), formatNumberInput('x', 2)]).toEqual(['', '', '']);
    expect(formatNumberInput(63.5, null)).toBe('63.5');
  });

  it('pastes a number as written', () => {
    expect(readPastedNumber('12', percent)).toBe(12);
    expect(readPastedNumber(' -3,5 % ', percent)).toBe(-3.5);
    expect(readPastedNumber('-3,5', { ...percent, allowNegative: false })).toBe(3.5);
    expect(readPastedNumber('3,15\n5,39', percent)).toBeNull();
  });
});
