"use client";

import {
  Children,
  forwardRef,
  isValidElement,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import * as RadixSelect from "radix-ui/select";

import { cn } from "../../lib/cn";
import "./Select.css";

/**
 * Select on Radix. The trigger reuses the input recipe (`--control-h` height,
 * `--border-strong` boundary, input focus ring); the content is a dropdown on
 * `--surface-overlay`/`--shadow-md` at `--z-dialog`, so a list opened inside a
 * Dialog stays above it. Selected items show a decorative check glyph and use
 * `--text`. Radix owns the combobox/listbox roles, arrow navigation and
 * typeahead (BR-07).
 */
export const Select = RadixSelect.Root;

export type SelectProps = ComponentPropsWithoutRef<typeof RadixSelect.Root>;

function ChevronDownIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M4 6L8 10L12 6"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function CheckIcon() {
  return (
    <svg
      width="16"
      height="16"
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
  );
}

export const SelectTrigger = forwardRef<
  HTMLButtonElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Trigger>
>(function SelectTrigger({ className, children, ...rest }, ref) {
  return (
    <RadixSelect.Trigger
      ref={ref}
      className={cn("ui-select__trigger", className)}
      {...rest}
    >
      {children}
      <RadixSelect.Icon className="ui-select__icon">
        <ChevronDownIcon />
      </RadixSelect.Icon>
    </RadixSelect.Trigger>
  );
});

export const SelectValue = forwardRef<
  HTMLSpanElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Value>
>(function SelectValue({ className, ...rest }, ref) {
  return (
    <RadixSelect.Value
      ref={ref}
      className={cn("ui-select__value", className)}
      {...rest}
    />
  );
});

function isElementOf(node: ReactNode, type: unknown): boolean {
  return isValidElement(node) && node.type === type;
}

/**
 * Radix positions the list (`item-aligned`) only once a Viewport is mounted;
 * without one the content is never placed and lands below the page. So the
 * wrapper adds it, keeps the scroll buttons outside it, and leaves a caller's
 * own `SelectViewport` (a direct child) alone.
 */
function withViewport(children: ReactNode): ReactNode {
  const nodes = Children.toArray(children);
  if (nodes.some((node) => isElementOf(node, SelectViewport))) return children;

  const up = nodes.filter((node) => isElementOf(node, SelectScrollUpButton));
  const down = nodes.filter((node) => isElementOf(node, SelectScrollDownButton));
  const items = nodes.filter((node) => !up.includes(node) && !down.includes(node));
  return (
    <>
      {up}
      <SelectViewport>{items}</SelectViewport>
      {down}
    </>
  );
}

/**
 * Portalled to `body`: a transformed ancestor (Dialog, Drawer) would otherwise
 * become the containing block of the fixed-position list and displace it.
 */
export const SelectContent = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Content>
>(function SelectContent({ className, children, ...rest }, ref) {
  return (
    <RadixSelect.Portal>
      <RadixSelect.Content
        ref={ref}
        className={cn("ui-select__content", className)}
        {...rest}
      >
        {withViewport(children)}
      </RadixSelect.Content>
    </RadixSelect.Portal>
  );
});

export const SelectViewport = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Viewport>
>(function SelectViewport({ className, ...rest }, ref) {
  return (
    <RadixSelect.Viewport
      ref={ref}
      className={cn("ui-select__viewport", className)}
      {...rest}
    />
  );
});

export const SelectItem = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Item>
>(function SelectItem({ className, children, ...rest }, ref) {
  return (
    <RadixSelect.Item
      ref={ref}
      className={cn("ui-select__item", className)}
      {...rest}
    >
      <span className="ui-select__item-indicator" aria-hidden="true">
        <RadixSelect.ItemIndicator>
          <CheckIcon />
        </RadixSelect.ItemIndicator>
      </span>
      <RadixSelect.ItemText>{children}</RadixSelect.ItemText>
    </RadixSelect.Item>
  );
});

export const SelectGroup = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Group>
>(function SelectGroup({ className, ...rest }, ref) {
  return (
    <RadixSelect.Group
      ref={ref}
      className={cn("ui-select__group", className)}
      {...rest}
    />
  );
});

export const SelectLabel = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Label>
>(function SelectLabel({ className, ...rest }, ref) {
  return (
    <RadixSelect.Label
      ref={ref}
      className={cn("ui-select__label", className)}
      {...rest}
    />
  );
});

export const SelectSeparator = forwardRef<
  HTMLDivElement,
  ComponentPropsWithoutRef<typeof RadixSelect.Separator>
>(function SelectSeparator({ className, ...rest }, ref) {
  return (
    <RadixSelect.Separator
      ref={ref}
      className={cn("ui-select__separator", className)}
      {...rest}
    />
  );
});

/** Scroll buttons need an `aria-label` from the caller (they are icon-only). */
export interface SelectScrollButtonProps
  extends Omit<
    ComponentPropsWithoutRef<typeof RadixSelect.ScrollUpButton>,
    "aria-label"
  > {
  "aria-label": string;
}

export const SelectScrollUpButton = forwardRef<
  HTMLDivElement,
  SelectScrollButtonProps
>(function SelectScrollUpButton({ className, children, ...rest }, ref) {
  return (
    <RadixSelect.ScrollUpButton
      ref={ref}
      className={cn("ui-select__scroll-button", className)}
      {...rest}
    >
      {children ?? (
        <svg
          width="16"
          height="16"
          viewBox="0 0 16 16"
          fill="none"
          aria-hidden="true"
          focusable="false"
        >
          <path
            d="M4 10L8 6L12 10"
            stroke="currentColor"
            strokeWidth="1.5"
            strokeLinecap="round"
            strokeLinejoin="round"
          />
        </svg>
      )}
    </RadixSelect.ScrollUpButton>
  );
});

export const SelectScrollDownButton = forwardRef<
  HTMLDivElement,
  SelectScrollButtonProps
>(function SelectScrollDownButton({ className, children, ...rest }, ref) {
  return (
    <RadixSelect.ScrollDownButton
      ref={ref}
      className={cn("ui-select__scroll-button", className)}
      {...rest}
    >
      {children ?? (
        <svg
          width="16"
          height="16"
          viewBox="0 0 16 16"
          fill="none"
          aria-hidden="true"
          focusable="false"
        >
          <path
            d="M4 6L8 10L12 6"
            stroke="currentColor"
            strokeWidth="1.5"
            strokeLinecap="round"
            strokeLinejoin="round"
          />
        </svg>
      )}
    </RadixSelect.ScrollDownButton>
  );
});
