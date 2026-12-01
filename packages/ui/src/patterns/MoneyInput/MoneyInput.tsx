"use client";

import {
  forwardRef,
  useEffect,
  useId,
  useLayoutEffect,
  useRef,
  useState,
  type ChangeEvent,
  type FocusEvent,
  type InputHTMLAttributes,
  type KeyboardEvent,
} from "react";

import { caretAfterDigits, countDigitsBefore } from "../../lib/caret";
import { cn } from "../../lib/cn";
import { money } from "../../lib/format";
import { Input } from "../../primitives/Input/Input";
import "./MoneyInput.css";

/**
 * Messages the component shows for input it rejects. They have **no default**
 * (`D-353`): the app passes translated strings via `labels`, the package keeps
 * zero display strings. Without a label the field is still marked invalid but
 * no message is rendered.
 */
export interface MoneyInputLabels {
  /** Shown when the typed text has a fractional part (VND has 0 decimals). */
  invalidInteger?: string;
  /** Shown when the amount has more than 15 digits. */
  tooLarge?: string;
}

export interface MoneyInputProps
  extends Omit<
    InputHTMLAttributes<HTMLInputElement>,
    "value" | "onChange" | "type" | "size" | "inputMode" | "autoComplete"
  > {
  /** Raw digits (`"150000"`) or a leading-minus raw (`"-5000"`); `null` = empty. */
  value: string | null;
  /** Emits the raw digits (no grouping), or `null` when the field is empty. */
  onValueChange: (raw: string | null) => void;
  /** `vi` groups with `.`; `en` groups with `,` (06 `D-347`). */
  locale?: string;
  /** `"0"` is valid when true (default). */
  allowZero?: boolean;
  /** Negative amounts are only accepted when true (default false). */
  allowNegative?: boolean;
  /** Inclusive minimum, checked after parsing to a number. */
  min?: number;
  /** Inclusive maximum, checked after parsing to a number. */
  max?: number;
  /** External invalid state (server/Zod error) — adds `aria-invalid` + `--danger`. */
  invalid?: boolean;
  /** `Escape` restores the value captured on focus (BR-22). */
  revertOnEscape?: boolean;
  labels?: MoneyInputLabels;
}

type MoneyParse =
  | { kind: "empty" }
  | { kind: "value"; raw: string }
  | { kind: "provisional" }
  | { kind: "error"; error: "invalidInteger" | "tooLarge" };

function isEnglish(locale: string): boolean {
  return locale.toLowerCase().startsWith("en");
}

function displayFor(value: string | null, locale: string): string {
  if (value === null || value === "") return "";
  const numeric = Number(value);
  if (Number.isNaN(numeric)) return value;
  return money(numeric, locale);
}

/**
 * Parse the text currently in the input into raw VND digits.
 *
 * Grouping is chosen by locale (`vi` `.`, `en` `,`) but the *other* separator is
 * accepted as a group only when it is followed by exactly 3 digits; otherwise it
 * is a fractional part and VND rejects it (`invalidInteger`). Typing states that
 * end in a separator are `provisional`: the caller keeps the typed text so the
 * next keystroke can complete the group.
 */
function parseMoneyText(
  text: string,
  options: {
    locale: string;
    allowZero: boolean;
    allowNegative: boolean;
    min?: number;
    max?: number;
  }
): MoneyParse {
  const { locale, allowZero, allowNegative, min, max } = options;
  const otherSeparator = isEnglish(locale) ? "." : ",";
  let s = text.replace(/\s+/g, "");
  if (s === "") return { kind: "empty" };

  let negative = false;
  if (s.startsWith("-")) {
    negative = true;
    s = s.slice(1);
  }
  if (!/^[0-9.,]*$/.test(s)) return { kind: "error", error: "invalidInteger" };
  if (s === "") return negative && !allowNegative
    ? { kind: "error", error: "invalidInteger" }
    : { kind: "provisional" };
  if (/^[.,]+$/.test(s)) return { kind: "provisional" };
  if (/[.,]$/.test(s)) return { kind: "provisional" };

  // Any occurrence of the non-group separator must be a complete group of 3.
  let cursor = 0;
  for (let i = 0; i < s.length; i += 1) {
    if (s[i] !== otherSeparator) continue;
    cursor = i + 1;
    let run = 0;
    while (cursor < s.length && /[0-9]/.test(s[cursor])) {
      run += 1;
      cursor += 1;
    }
    if (run !== 3) return { kind: "error", error: "invalidInteger" };
    i = cursor - 1;
  }

  const digits = s.replace(/[.,]/g, "");
  if (!/^\d+$/.test(digits)) return { kind: "error", error: "invalidInteger" };
  if (digits.length > 15) return { kind: "error", error: "tooLarge" };

  const normalized = digits.replace(/^0+(?=\d)/, "");
  if (normalized === "0" && !allowZero) {
    return { kind: "error", error: "invalidInteger" };
  }
  if (negative && !allowNegative) {
    return { kind: "error", error: "invalidInteger" };
  }
  if (normalized === "0") negative = false;

  const numeric = Number(negative ? `-${normalized}` : normalized);
  if (max !== undefined && numeric > max) return { kind: "error", error: "tooLarge" };
  if (min !== undefined && numeric < min) return { kind: "error", error: "invalidInteger" };

  return { kind: "value", raw: negative ? `-${normalized}` : normalized };
}

/**
 * Integer VND input (06 BR-11). The form value is the **raw digit string**
 * (`"150000"`, `null` when empty); the visible text is regrouped through
 * `format.money`, so `vi` shows `150.000` and `en` shows `150,000`. No `₫` is
 * rendered inside the field — the currency sign belongs to totals only.
 *
 * The interactive element (and `...rest`) is the `<input>`; `className` styles
 * it. The wrapper only hosts the inline error so it cannot steal `id`/`name`
 * from the control when used inside `FormItem`.
 */
export const MoneyInput = forwardRef<HTMLInputElement, MoneyInputProps>(
  function MoneyInput(
    {
      value,
      onValueChange,
      locale = "vi",
      allowZero = true,
      allowNegative = false,
      min,
      max,
      invalid = false,
      revertOnEscape = false,
      labels,
      className,
      id,
      onFocus,
      onKeyDown,
      "aria-describedby": ariaDescribedBy,
      "aria-invalid": ariaInvalid,
      ...rest
    },
    ref
  ) {
    const formatted = displayFor(value, locale);
    const [display, setDisplay] = useState(formatted);
    const [errorKey, setErrorKey] = useState<"invalidInteger" | "tooLarge" | null>(null);
    const errorId = useId();
    const inputRef = useRef<HTMLInputElement | null>(null);
    const pendingCaret = useRef<number | null>(null);
    const lastDigits = useRef(0);
    const revertValue = useRef<string | null>(value);

    useEffect(() => {
      setDisplay(displayFor(value, locale));
      setErrorKey(null);
    }, [value, locale]);

    useLayoutEffect(() => {
      const target = inputRef.current;
      const digits = pendingCaret.current;
      if (!target || digits === null) return;
      pendingCaret.current = null;
      const position = caretAfterDigits(display, digits);
      target.setSelectionRange(position, position);
    }, [display]);

    const setRefs = (node: HTMLInputElement | null) => {
      inputRef.current = node;
      if (typeof ref === "function") ref(node);
      else if (ref) ref.current = node;
    };

    const handleChange = (event: ChangeEvent<HTMLInputElement>) => {
      const target = event.target;
      const typed = target.value;
      const caret = target.selectionStart ?? typed.length;
      const digitsBefore = countDigitsBefore(typed, caret);
      const committed = displayFor(value, locale);
      const result = parseMoneyText(typed, {
        locale,
        allowZero,
        allowNegative,
        min,
        max,
      });

      if (result.kind === "provisional") {
        lastDigits.current = digitsBefore;
        pendingCaret.current = digitsBefore;
        setErrorKey(null);
        setDisplay(typed);
        return;
      }

      if (result.kind === "error") {
        setErrorKey(result.error);
        setDisplay(committed);
        target.value = committed;
        const position = caretAfterDigits(
          committed,
          Math.min(lastDigits.current, committed.length)
        );
        target.setSelectionRange(position, position);
        return;
      }

      const nextDisplay = result.kind === "empty" ? "" : displayFor(result.raw, locale);
      lastDigits.current = digitsBefore;
      pendingCaret.current = digitsBefore;
      setErrorKey(null);
      setDisplay(nextDisplay);
      if (nextDisplay === display) {
        target.value = nextDisplay;
        const position = caretAfterDigits(nextDisplay, digitsBefore);
        target.setSelectionRange(position, position);
      }
      const nextRaw = result.kind === "empty" ? null : result.raw;
      if ((value ?? null) !== nextRaw) onValueChange(nextRaw);
    };

    const handleFocus = (event: FocusEvent<HTMLInputElement>) => {
      revertValue.current = value;
      onFocus?.(event);
    };

    const handleKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
      onKeyDown?.(event);
      if (event.defaultPrevented || event.key !== "Escape" || !revertOnEscape) return;
      event.preventDefault();
      setErrorKey(null);
      setDisplay(displayFor(revertValue.current, locale));
      if ((value ?? null) !== (revertValue.current ?? null)) {
        onValueChange(revertValue.current);
      }
    };

    const message = errorKey ? labels?.[errorKey] : undefined;
    const isInvalid =
      invalid || errorKey !== null || ariaInvalid === true || ariaInvalid === "true";
    const describedBy =
      [ariaDescribedBy, message ? errorId : undefined].filter(Boolean).join(" ") ||
      undefined;

    return (
      <div className="ui-money-input">
        <Input
          {...rest}
          ref={setRefs}
          id={id}
          className={cn("ui-money-input__control", className)}
          type="text"
          inputMode="numeric"
          autoComplete="off"
          value={display}
          onChange={handleChange}
          onFocus={handleFocus}
          onKeyDown={handleKeyDown}
          invalid={isInvalid}
          aria-invalid={isInvalid ? true : ariaInvalid}
          aria-describedby={describedBy}
        />
        {message ? (
          <p id={errorId} role="alert" className="ui-money-input__error">
            {message}
          </p>
        ) : null}
      </div>
    );
  }
);
