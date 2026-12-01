import {
  applyMask,
  CNPJ_MASK,
  maskedCaretPosition,
  maskInputElement,
  ZIP_CODE_MASK,
} from './mask.util';

describe('mask.util', () => {
  describe('applyMask', () => {
    it('formats a full zip code', () => {
      expect(applyMask('01310100', ZIP_CODE_MASK)).toBe('01310-100');
    });

    it('drops non-digits and extra digits', () => {
      expect(applyMask('01a310.100999', ZIP_CODE_MASK)).toBe('01310-100');
    });

    it('does not write a trailing literal', () => {
      expect(applyMask('01310', ZIP_CODE_MASK)).toBe('01310');
      expect(applyMask('013101', ZIP_CODE_MASK)).toBe('01310-1');
    });

    it('drops letters from digit-only slots', () => {
      expect(applyMask('0131a0100', ZIP_CODE_MASK)).toBe('01310-100');
    });

    it('fills alphanumeric slots with upper-cased letters and digits', () => {
      expect(applyMask('12abc34501de35', CNPJ_MASK)).toBe('12.ABC.345/01DE-35');
      expect(applyMask('11222333000181', CNPJ_MASK)).toBe('11.222.333/0001-81');
    });

    it('keeps the check digits numeric', () => {
      // "X" can't be a check digit: skipped, the "5" after it takes the slot.
      expect(applyMask('12ABC34501DE3X5', CNPJ_MASK)).toBe('12.ABC.345/01DE-35');
    });

    it('handles empty values', () => {
      expect(applyMask(null, ZIP_CODE_MASK)).toBe('');
      expect(applyMask('', ZIP_CODE_MASK)).toBe('');
    });
  });

  describe('maskedCaretPosition', () => {
    it('skips literals to stay after the same digit', () => {
      expect(maskedCaretPosition('01310-1', 6)).toBe(7);
      expect(maskedCaretPosition('01310-1', 5)).toBe(5);
      expect(maskedCaretPosition('01310-1', 0)).toBe(0);
    });
  });

  describe('maskInputElement', () => {
    it('masks the element and keeps the caret after the edited digit', () => {
      const input = document.createElement('input');
      document.body.appendChild(input);
      // User typed "9" in the middle of "01310-100" → "013190-100"
      input.value = '013190-100';
      input.setSelectionRange(5, 5);

      expect(maskInputElement(input, ZIP_CODE_MASK)).toBe('01319-010');
      expect(input.value).toBe('01319-010');
      expect(input.selectionStart).toBe(5);

      input.remove();
    });
  });
});
