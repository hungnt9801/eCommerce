"use client";

import {
  forwardRef,
  useEffect,
  useRef,
  type InputHTMLAttributes,
  type KeyboardEvent,
} from "react";

import { cn } from "../../lib/cn";
import { IconButton } from "../../primitives/IconButton/IconButton";
import { Input } from "../../primitives/Input/Input";
import "./BarcodeInput.css";

export interface BarcodeInputProps
  extends Omit<InputHTMLAttributes<HTMLInputElement>, "value" | "onChange" | "type" | "size"> {
  /** Raw text in the field (controlled). */
  value: string;
  /** Emits the raw text; the caller owns any quantity side effect. */
  onValueChange: (value: string) => void;
  /** Called once per scan (Enter with a value, or the scan button). */
  onScan: (code: string) => void;
  /** **Required** accessible name for the scan button (aria-label). */
  scanLabel: string;
  /** Clear the field after a successful scan (default true). */
  clearOnScan?: boolean;
  /** `Escape` clears the field (default true). */
  clearOnEscape?: boolean;
  /** Focus the input on mount (default false). */
  autoFocus?: boolean;
}

function BarcodeIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true">
      <path
        d="M4 5v14M7 5v14M10 5v10M13 5v14M16 5v10M19 5v14"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

/**
 * Barcode field for POS/receiving (06 BR-13). `Enter` with a value emits
 * `onScan` **once**, optionally clears the field and keeps focus; `Enter` on an
 * empty field is left alone so the surrounding form submits as usual. Pasting a
 * long code does **not** scan — the caller decides when to process it (no
 * quantity change or API call happens here). Scanners that send no `Enter` are
 * out of scope for v1.
 *
 * The interactive element (and `...rest`) is the `<input>`; the wrapper lays
 * out the trailing scan `IconButton` only.
 */
export const BarcodeInput = forwardRef<HTMLInputElement, BarcodeInputProps>(
  function BarcodeInput(
    {
      value,
      onValueChange,
      onScan,
      scanLabel,
      clearOnScan = true,
      clearOnEscape = true,
      autoFocus = false,
      className,
      onKeyDown,
      ...rest
    },
    ref
  ) {
    const inputRef = useRef<HTMLInputElement | null>(null);

    // Focus imperatively instead of the `autoFocus` attribute: the attribute is
    // an accessibility lint error and cannot be opted out of at the type level.
    useEffect(() => {
      if (autoFocus) inputRef.current?.focus();
    }, [autoFocus]);

    const setRefs = (node: HTMLInputElement | null) => {
      inputRef.current = node;
      if (typeof ref === "function") ref(node);
      else if (ref) ref.current = node;
    };

    const runScan = () => {
      const code = value.trim();
      if (code === "") return;
      onScan(code);
      if (clearOnScan) onValueChange("");
      inputRef.current?.focus();
    };

    const handleKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
      onKeyDown?.(event);
      if (event.defaultPrevented) return;
      if (event.key === "Enter") {
        if (value.trim() === "") return; // let the form submit normally
        event.preventDefault();
        runScan();
        return;
      }
      if (event.key === "Escape" && clearOnEscape && value !== "") {
        event.preventDefault();
        onValueChange("");
      }
    };

    return (
      <div className="ui-barcode-input">
        <Input
          {...rest}
          ref={setRefs}
          className={cn("ui-barcode-input__control", className)}
          type="text"
          autoComplete="off"
          value={value}
          onChange={(event) => onValueChange(event.target.value)}
          onKeyDown={handleKeyDown}
        />
        <IconButton type="button" variant="outline" aria-label={scanLabel} onClick={runScan}>
          <BarcodeIcon />
        </IconButton>
      </div>
    );
  }
);
