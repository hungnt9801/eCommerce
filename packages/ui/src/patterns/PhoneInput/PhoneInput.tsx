"use client";

import {
  forwardRef,
  useEffect,
  useId,
  useState,
  type ChangeEvent,
  type InputHTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import { Input } from "../../primitives/Input/Input";
import "./PhoneInput.css";

/**
 * A phone number the receiver accepts: 10–11 digits starting with `0`
 * (06 BR-14). Empty is valid; the component never adds `required` on its own.
 */
const PHONE_PATTERN = /^0\d{9,10}$/;

/**
 * Clean the text a person typed into a phone field.
 *
 * Separators people use in phone numbers (whitespace, `.`, `-`, `(`, `)`) are
 * removed. With `stripCountryCode` (the `normalize` default) a complete `+84`
 * prefix becomes `0` once, so `+84 912 345 678` → `0912345678`. A leading `+`
 * is kept **while it is still being typed** (`+`, `+8`) so the prefix can be
 * completed before it turns into `0`; the emitted value never keeps it.
 */
function cleanPhoneText(raw: string, stripCountryCode: boolean): string {
  const text = raw.replace(/[\s.\-()]/g, "");
  if (stripCountryCode && text.startsWith("+84")) {
    return `0${text.slice(3).replace(/\D+/g, "")}`;
  }
  if (text.startsWith("+")) {
    return `+${text.slice(1).replace(/\D+/g, "")}`;
  }
  return text.replace(/\D+/g, "");
}

/**
 * Raw phone value: the digits of `raw` after cleaning separators and (by
 * default) converting a leading `+84` to `0`. Other country prefixes are not
 * guessed — their digits remain and fail validation instead.
 */
export function normalizePhone(raw: string, stripCountryCode = true): string {
  return cleanPhoneText(raw, stripCountryCode).replace(/\D+/g, "");
}

/** True when `value` matches `^0\d{9,10}$` (10–11 digits, leading `0`). */
export function isValidPhone(value: string): boolean {
  return PHONE_PATTERN.test(value);
}

/**
 * Value emitted while the display is `display`. A leading `+` that has not
 * completed the `+84` prefix commits nothing (it is still being typed); with
 * `normalize` off the entered prefix is kept instead of guessed.
 */
function phoneValue(display: string, stripCountryCode: boolean): string {
  if (display.startsWith("+")) {
    return stripCountryCode ? "" : display;
  }
  return display.replace(/\D+/g, "");
}

/**
 * Message the component shows for an invalid number. There is **no default**
 * (`D-353`): the app passes the translated string; without it the field is
 * still marked invalid but no inline message is rendered (a surrounding
 * `FormItem` may show its own schema message instead).
 */
export interface PhoneInputLabels {
  /** Shown for a non-empty value that fails `isValidPhone`. */
  invalid?: string;
}

export interface PhoneInputProps
  extends Omit<
    InputHTMLAttributes<HTMLInputElement>,
    "value" | "onChange" | "type" | "size" | "inputMode" | "autoComplete"
  > {
  /** Raw digits (`"0901234567"`); never regrouped or truncated. */
  value: string;
  /** Emits the normalised raw digits (separators removed, `+84` → `0`). */
  onValueChange: (raw: string) => void;
  /** Convert a leading `+84` to `0` once (default true). */
  normalize?: boolean;
  /** External invalid state (Zod/server error) — adds `aria-invalid`. */
  invalid?: boolean;
  labels?: PhoneInputLabels;
}

/**
 * Vietnamese phone input (06 BR-14). The value stays **raw digits**: input is
 * cleaned as it is typed but never reformatted for display or cut to length.
 * Validity is `^0\d{9,10}$`; an invalid non-empty value sets `aria-invalid` and
 * (when `labels.invalid` is given) renders an inline message. Empty is valid
 * unless the caller's schema says otherwise. No country-code picker.
 *
 * The interactive element (and `...rest`) is the `<input>`; the wrapper only
 * hosts the inline error so it cannot steal `id`/`name` from the control when
 * used inside `FormItem`.
 */
export const PhoneInput = forwardRef<HTMLInputElement, PhoneInputProps>(
  function PhoneInput(
    {
      value,
      onValueChange,
      normalize = true,
      invalid = false,
      labels,
      className,
      id,
      "aria-describedby": ariaDescribedBy,
      "aria-invalid": ariaInvalid,
      ...rest
    },
    ref
  ) {
    const errorId = useId();
    const [draft, setDraft] = useState(value);

    // Keep the caret-visible display in step with an external value change
    // (server reset, form reset) without erasing a half-typed `+84` prefix:
    // if the current display already normalises to the incoming value, it is
    // the same content and the user keeps typing.
    useEffect(() => {
      setDraft((current) =>
        phoneValue(current, normalize) === value ? current : value
      );
    }, [value, normalize]);

    const externalInvalid =
      invalid || ariaInvalid === true || ariaInvalid === "true";
    const internalInvalid =
      !externalInvalid && value !== "" && !isValidPhone(value);
    const message = internalInvalid ? labels?.invalid : undefined;
    const isInvalid = externalInvalid || internalInvalid;
    const describedBy =
      [ariaDescribedBy, message ? errorId : undefined].filter(Boolean).join(" ") ||
      undefined;

    const handleChange = (event: ChangeEvent<HTMLInputElement>) => {
      const display = cleanPhoneText(event.target.value, normalize);
      setDraft(display);
      const next = phoneValue(display, normalize);
      if (next !== value) {
        onValueChange(next);
      } else if (event.target.value !== display) {
        // Separators were removed but the value is unchanged: React would skip
        // the re-render, so sync the DOM here to drop the removed characters.
        event.target.value = display;
      }
    };

    return (
      <div className="ui-phone-input">
        <Input
          {...rest}
          ref={ref}
          id={id}
          className={cn("ui-phone-input__control", className)}
          type="text"
          inputMode="tel"
          autoComplete="tel"
          value={draft}
          onChange={handleChange}
          invalid={isInvalid}
          aria-invalid={isInvalid ? true : ariaInvalid}
          aria-describedby={describedBy}
        />
        {message ? (
          <p id={errorId} role="alert" className="ui-phone-input__error">
            {message}
          </p>
        ) : null}
      </div>
    );
  }
);
