import {
  applyMask,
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
