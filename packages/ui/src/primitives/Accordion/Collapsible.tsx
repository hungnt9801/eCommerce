"use client";

import { forwardRef, type ComponentPropsWithoutRef } from "react";
import { Collapsible as RadixCollapsible } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Accordion.css";

/**
 * Standalone collapsible section on Radix — one trigger, one panel. Use it for
 * a single "show more" block; use `Accordion` when several sections share the
 * single/multiple behaviour (BR-35).
 */
export type CollapsibleProps = ComponentPropsWithoutRef<
  typeof RadixCollapsible.Root
>;

export const Collapsible = forwardRef<HTMLDivElement, CollapsibleProps>(
  function Collapsible({ className, ...rest }, ref) {
    return (
      <RadixCollapsible.Root
        ref={ref}
        className={cn("ui-collapsible", className)}
        {...rest}
      />
    );
  }
);

export type CollapsibleTriggerProps = ComponentPropsWithoutRef<
  typeof RadixCollapsible.Trigger
>;

/** Native `<button>` trigger; Enter/Space toggle the panel (BR-35). */
export const CollapsibleTrigger = forwardRef<
  HTMLButtonElement,
  CollapsibleTriggerProps
>(function CollapsibleTrigger({ className, ...rest }, ref) {
  return (
    <RadixCollapsible.Trigger
      ref={ref}
      className={cn("ui-collapsible__trigger", className)}
      {...rest}
    />
  );
});

export type CollapsibleContentProps = ComponentPropsWithoutRef<
  typeof RadixCollapsible.Content
>;

export const CollapsibleContent = forwardRef<
  HTMLDivElement,
  CollapsibleContentProps
>(function CollapsibleContent({ className, children, ...rest }, ref) {
  return (
    <RadixCollapsible.Content
      ref={ref}
      className={cn("ui-collapsible__content", className)}
      {...rest}
    >
      <div className="ui-collapsible__content-inner">{children}</div>
    </RadixCollapsible.Content>
  );
});
