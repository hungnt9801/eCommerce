"use client";

import { forwardRef, type ComponentPropsWithoutRef } from "react";
import * as RadixCheckbox from "radix-ui/checkbox";

import { cn } from "../../lib/cn";
import "./Checkbox.css";

export interface CheckboxProps
  extends ComponentPropsWithoutRef<typeof RadixCheckbox.Root> {
  /** Marks the box invalid: `aria-invalid` + `--danger` border. */
  invalid?: boolean;
  /**
   * `false` = the box is UI state only (for example a row selector) and never
   * takes part in a `<form>`: Radix then skips its hidden native `<input>`,
   * which otherwise mounts, measures the button (forced layout) and unmounts
   * again on every mount. Markup, keyboard and ARIA stay the same. Keep the
   * default for any box that a form submits, resets or listens to.
   */
  formControl?: boolean;
}

/**
 * Checkbox on Radix. The interactive root is a 32x32 hit area wrapping an
 * 18x18 visual box; the check glyph is decorative (state comes from Radix).
 */
export const Checkbox = forwardRef<HTMLButtonElement, CheckboxProps>(function Checkbox(
  { className, invalid = false, formControl = true, children, ...rest },
  ref
) {
  void children;

  const rootClassName = cn(
    "ui-checkbox",
    invalid && "ui-checkbox--invalid",
    className
  );
  const ariaInvalid = invalid ? true : rest["aria-invalid"];

  const box = (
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
  );

  if (!formControl) {
    const {
      checked,
      defaultChecked,
      onCheckedChange,
      required,
      disabled,
      name,
      form,
      value,
      ...buttonProps
    } = rest;
    // Same composition as `RadixCheckbox.Root` minus its `BubbleInput`.
    return (
      <RadixCheckbox.unstable_Provider
        checked={checked}
        defaultChecked={defaultChecked}
        onCheckedChange={onCheckedChange}
        required={required}
        disabled={disabled}
        name={name}
        form={form}
        value={value}
      >
        <RadixCheckbox.unstable_Trigger
          ref={ref}
          className={rootClassName}
          {...buttonProps}
          aria-invalid={ariaInvalid}
        >
          {box}
        </RadixCheckbox.unstable_Trigger>
      </RadixCheckbox.unstable_Provider>
    );
  }

  return (
    <RadixCheckbox.Root
      ref={ref}
      className={rootClassName}
      {...rest}
      aria-invalid={ariaInvalid}
    >
      {box}
    </RadixCheckbox.Root>
  );
});
