"use client";

import { forwardRef, type ComponentPropsWithoutRef } from "react";
import { RadioGroup as RadixRadioGroup } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Radio.css";

export type RadioGroupProps = ComponentPropsWithoutRef<typeof RadixRadioGroup.Root>;

/**
 * Radio group on Radix. Accepts `aria-labelledby` (or `aria-label`) to name the
 * group; arrow keys move and select items (BR-07).
 */
export const RadioGroup = forwardRef<HTMLDivElement, RadioGroupProps>(
  function RadioGroup({ className, ...rest }, ref) {
    return (
      <RadixRadioGroup.Root
        ref={ref}
        className={cn("ui-radio-group", className)}
        {...rest}
      />
    );
  }
);

export interface RadioProps
  extends ComponentPropsWithoutRef<typeof RadixRadioGroup.Item> {
  /** Marks the radio invalid: `aria-invalid` + `--danger` border. */
  invalid?: boolean;
}

export const Radio = forwardRef<HTMLButtonElement, RadioProps>(function Radio(
  { className, invalid = false, children, ...rest },
  ref
) {
  void children;

  return (
    <RadixRadioGroup.Item
      ref={ref}
      className={cn("ui-radio", invalid && "ui-radio--invalid", className)}
      {...rest}
      aria-invalid={invalid ? true : rest["aria-invalid"]}
    >
      <RadixRadioGroup.Indicator className="ui-radio__indicator" />
    </RadixRadioGroup.Item>
  );
});
