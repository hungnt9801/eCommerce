"use client";

import { forwardRef, type ComponentPropsWithoutRef } from "react";
import { Switch as RadixSwitch } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Switch.css";

export type SwitchProps = ComponentPropsWithoutRef<typeof RadixSwitch.Root>;

/**
 * Switch on Radix: 36x20 track, thumb on `--surface`. Space toggles; the
 * `aria-checked` state is owned by Radix (BR-07).
 */
export const Switch = forwardRef<HTMLButtonElement, SwitchProps>(function Switch(
  { className, children, ...rest },
  ref
) {
  void children;

  return (
    <RadixSwitch.Root ref={ref} className={cn("ui-switch", className)} {...rest}>
      <RadixSwitch.Thumb className="ui-switch__thumb" />
    </RadixSwitch.Root>
  );
});
