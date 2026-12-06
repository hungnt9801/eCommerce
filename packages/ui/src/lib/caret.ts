/**
 * Caret helpers for controlled numeric inputs (`MoneyInput`/`QuantityInput`).
 *
 * The displayed value is regrouped on every keystroke, so the caret must be
 * restored by **digit count** rather than by character index: the number of
 * digits to the left of the caret survives regrouping while its index does not.
 * Pure functions, no DOM access — unit-testable and safe on the server.
 */

function isDigit(code: number): boolean {
  return code >= 48 && code <= 57;
}

/** Number of ASCII digits in `value` before `caret` (clamped to the string). */
export function countDigitsBefore(value: string, caret: number): number {
  const end = Math.max(0, Math.min(caret, value.length));
  let digits = 0;
  for (let i = 0; i < end; i += 1) {
    if (isDigit(value.charCodeAt(i))) digits += 1;
  }
  return digits;
}

/** Character index just after the `digits`-th ASCII digit (end if fewer). */
export function caretAfterDigits(value: string, digits: number): number {
  if (digits <= 0) return 0;
  let seen = 0;
  for (let i = 0; i < value.length; i += 1) {
    if (isDigit(value.charCodeAt(i))) {
      seen += 1;
      if (seen === digits) return i + 1;
    }
  }
  return value.length;
}
