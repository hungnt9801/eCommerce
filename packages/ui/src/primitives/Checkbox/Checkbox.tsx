"use client";

import { forwardRef, type ComponentPropsWithoutRef } from "react";
import { Checkbox as RadixCheckbox } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Checkbox.css";

export interface CheckboxProps
  extends ComponentPropsWithoutRef<typeof RadixCheckbox.Root> {
  /** Marks the box invalid: `aria-invalid` + `--danger` border. */
  invalid?: boolean;
}

/**
 * Checkbox on Radix. The interactive root is a 32x32 hit area wrapping an
 * 18x18 visual box; the check glyph is decorative (state comes from Radix).
 */
export const Checkbox = forwardRef<HTMLButtonElement, CheckboxProps>(function Checkbox(
  { className, invalid = false, children, ...rest },
  ref
) {
  void children;

  return (
    <RadixCheckbox.Root
      ref={ref}
      className={cn("ui-checkbox", invalid && "ui-checkbox--invalid", className)}
      {...rest}
      aria-invalid={invalid ? true : rest["aria-invalid"]}
    >
      <span className="ui-checkbox__box" aria-hidden="true">
        <RadixCheckbox.Indicator className="ui-checkbox__indicator">
          <svg
            width="12"
            height="12"
            viewBox="0 0 16 16"
            fill="none"
            aria-hidden="true"
            focusable="false"
          >
            <path
              d="M3.5 8.5L6.5 11.5L12.5 4.5"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              strokeLinejoin="round"
            />
          </svg>
        </RadixCheckbox.Indicator>
      </span>
    </RadixCheckbox.Root>
  );
});
