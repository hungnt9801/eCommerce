"use client";

import {
  forwardRef,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { ToggleGroup as RadixToggleGroup } from "radix-ui";

import { cn } from "../../lib/cn";
import "./ToggleGroup.css";

/** `sm` = 32px (`--space-8`), `md` = `--control-h` (36/32 theo mật độ). */
export type ToggleGroupSize = "sm" | "md";

type RadixToggleGroupProps = ComponentPropsWithoutRef<
  typeof RadixToggleGroup.Root
>;

/**
 * Segmented control on Radix. `type="single"` (default) or `"multiple"`.
 * The group name is **required** at the type level (BR-36/§5) so assistive
 * tech always announces what the segment set controls.
 */
export type ToggleGroupProps = RadixToggleGroupProps & {
  /** Accessible name of the group — required (BR-36). */
  "aria-label": string;
  /** Item height: `md` follows `--control-h`, `sm` is 32px. */
  size?: ToggleGroupSize;
};

export const ToggleGroup = forwardRef<HTMLDivElement, ToggleGroupProps>(
  function ToggleGroup({ className, size = "md", ...rest }, ref) {
    return (
      <RadixToggleGroup.Root
        ref={ref}
        className={cn(
          "ui-toggle-group",
          `ui-toggle-group--${size}`,
          className
        )}
        {...rest}
      />
    );
  }
);

export interface ToggleGroupItemProps
  extends ComponentPropsWithoutRef<typeof RadixToggleGroup.Item> {
  /** Optional leading icon (decorative — the label stays in `children`). */
  icon?: ReactNode;
}

/**
 * One segment. The pressed state is signalled by a raised `--surface` fill plus
 * an inset `--border-strong` ring (≥3:1, not colour alone — BR-36/§3.2); Radix
 * reports it via `aria-pressed` and `data-state="on"`.
 */
export const ToggleGroupItem = forwardRef<
  HTMLButtonElement,
  ToggleGroupItemProps
>(function ToggleGroupItem({ className, icon, children, ...rest }, ref) {
  return (
    <RadixToggleGroup.Item
      ref={ref}
      className={cn("ui-toggle-group__item", className)}
      {...rest}
    >
      {icon ? (
        <span className="ui-toggle-group__icon" aria-hidden="true">
          {icon}
        </span>
      ) : null}
      {children}
    </RadixToggleGroup.Item>
  );
});
