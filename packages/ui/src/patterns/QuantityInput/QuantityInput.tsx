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
import { qty } from "../../lib/format";
import { Input } from "../../primitives/Input/Input";
import "./QuantityInput.css";

/**
 * Messages for input the component rejects. No defaults (`D-353`): the app
 * passes translated strings; without them the field is marked invalid silently.
 */
export interface QuantityInputLabels {
  /** Shown when the fraction has more than 3 digits. */
  tooManyDecimals?: string;
  /** Shown for any other malformed/out-of-range value. */
  invalid?: string;
}

export interface QuantityInputProps
  extends Omit<
    InputHTMLAttributes<HTMLInputElement>,
    "value" | "onChange" | "type" | "size" | "inputMode" | "autoComplete"
  > {
  /** Normalised decimal string using `.` as separator (`"1250.5"`), `null` = empty. */
  value: string | null;
  /** Emits the normalised decimal string (`"."`), or `null` when empty. */
  onValueChange: (raw: string | null) => void;
  /** Separator mapping: `vi` groups `.` / decimals `,`; `en` the reverse. */
  locale?: string;
  /** `"0"` is valid when true (default). */
  allowZero?: boolean;
  /** Negative quantities are only accepted when true (default false). */
  allowNegative?: boolean;
  /** Inclusive minimum, checked after parsing. */
  min?: number;
  /** Inclusive maximum, checked after parsing. */
  max?: number;
  /** Optional unit suffix (`kg`); the app supplies it, never fetched. */
  unitLabel?: string;
  /** External invalid state (Zod/server error). */
  invalid?: boolean;
  /** `Escape` restores the value captured on focus (BR-22). */
  revertOnEscape?: boolean;
  labels?: QuantityInputLabels;
}

type QtyParse =
  | { kind: "empty" }
  | { kind: "value"; raw: string }
  | { kind: "provisional" }
  | { kind: "error"; error: "invalid" | "tooManyDecimals" };

function isEnglish(locale: string): boolean {
  return locale.toLowerCase().startsWith("en");
}

function displayFor(value: string | null, locale: string): string {
  if (value === null || value === "") return "";
  const numeric = Number(value);
  if (Number.isNaN(numeric)) return value;
  return qty(numeric, locale);
}

/**
 * Parse locale-formatted quantity text into the canonical `"."` decimal form.
 *
 * - `vi`: `.` groups thousands, `,` is the decimal separator; `en` is swapped.
 * - With a decimal separator present the integer part must be grouped exactly
 *   (so `1.2,5` is rejected, not guessed); without one, group separators are
 *   cosmetic and ignored so typing a long number keeps working.
 * - Fractions are checked for length *before* trimming trailing zeros
 *   (`1,2500` is 4 decimals → error; `1,200` normalises to `1.2`).
 */
function parseQuantityText(
  text: string,
  options: {
    locale: string;
    allowZero: boolean;
    allowNegative: boolean;
    min?: number;
    max?: number;
  }
): QtyParse {
  const { locale, allowZero, allowNegative, min, max } = options;
  const english = isEnglish(locale);
  const group = english ? "," : ".";
  const decimal = english ? "." : ",";
  let s = text.replace(/\s+/g, "");
  if (s === "") return { kind: "empty" };

  let negative = false;
  if (s.startsWith("-")) {
    negative = true;
    s = s.slice(1);
  }
  if (!/^[0-9.,]*$/.test(s)) return { kind: "error", error: "invalid" };
  if (negative && !allowNegative) return { kind: "error", error: "invalid" };
  if (s === "" || /^[.,]+$/.test(s)) return { kind: "provisional" };
  if (/[.,]$/.test(s)) return { kind: "provisional" };

  const decimalCount = s.split(decimal).length - 1;
  if (decimalCount > 1) return { kind: "error", error: "invalid" };

  let intPart = s;
  let fracPart: string | null = null;
  if (decimalCount === 1) {
    const index = s.indexOf(decimal);
    intPart = s.slice(0, index);
    fracPart = s.slice(index + 1);
    if (!/^\d+$/.test(fracPart)) return { kind: "error", error: "invalid" };
    if (fracPart.includes(group)) return { kind: "error", error: "invalid" };
  }

  let intDigits: string;
  if (intPart === "") {
    intDigits = "0";
  } else if (fracPart === null) {
    if (/^[.,]/.test(intPart) || /[.,]{2}/.test(intPart)) {
      return { kind: "error", error: "invalid" };
    }
    intDigits = intPart.replace(/[.,]/g, "");
    if (!/^\d+$/.test(intDigits)) return { kind: "error", error: "invalid" };
  } else {
    const parts = intPart.split(group);
    if (parts.some((part) => !/^\d+$/.test(part))) {
      return { kind: "error", error: "invalid" };
    }
    if (parts.length > 1) {
      if (parts[0].length < 1 || parts[0].length > 3) {
        return { kind: "error", error: "invalid" };
      }
      for (let i = 1; i < parts.length; i += 1) {
        if (parts[i].length !== 3) return { kind: "error", error: "invalid" };
      }
    }
    intDigits = parts.join("");
  }

  intDigits = intDigits.replace(/^0+(?=\d)/, "");
  let fraction = fracPart ?? "";
  if (fraction.length > 3) return { kind: "error", error: "tooManyDecimals" };
  fraction = fraction.replace(/0+$/, "");

  let raw = intDigits + (fraction ? `.${fraction}` : "");
  if (raw === "0" && !allowZero) return { kind: "error", error: "invalid" };
  if (negative && raw !== "0") raw = `-${raw}`;

  const numeric = Number(raw);
  if (max !== undefined && numeric > max) return { kind: "error", error: "invalid" };
  if (min !== undefined && numeric < min) return { kind: "error", error: "invalid" };

  return { kind: "value", raw };
}

/**
 * Decimal quantity input with 3 fraction digits (06 BR-12, `decimal(18,3)`).
 * The form value is normalised (`"1250.5"`, `"."` separator, no grouping); the
 * visible text goes through `format.qty`, so `vi` shows `1.250,5`.
 *
 * The interactive element (and `...rest`) is the `<input>`; `className` styles
 * it. The wrapper hosts the optional unit label and the inline error.
 */
export const QuantityInput = forwardRef<HTMLInputElement, QuantityInputProps>(
  function QuantityInput(
    {
      value,
      onValueChange,
      locale = "vi",
      allowZero = true,
      allowNegative = false,
      min,
      max,
      unitLabel,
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
    const [errorKey, setErrorKey] = useState<"invalid" | "tooManyDecimals" | null>(null);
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
      const result = parseQuantityText(typed, {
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
      <div className="ui-quantity-input">
        <div className="ui-quantity-input__field">
          <Input
            {...rest}
            ref={setRefs}
            id={id}
            className={cn("ui-quantity-input__control", className)}
            type="text"
            inputMode="decimal"
            autoComplete="off"
            value={display}
            onChange={handleChange}
            onFocus={handleFocus}
            onKeyDown={handleKeyDown}
            invalid={isInvalid}
            aria-invalid={isInvalid ? true : ariaInvalid}
            aria-describedby={describedBy}
          />
          {unitLabel ? (
            <span className="ui-quantity-input__unit">{unitLabel}</span>
          ) : null}
        </div>
        {message ? (
          <p id={errorId} role="alert" className="ui-quantity-input__error">
            {message}
          </p>
        ) : null}
      </div>
    );
  }
);
