"use client";

import { forwardRef, type ComponentPropsWithoutRef } from "react";
import { Tabs as RadixTabs } from "radix-ui";

import { cn } from "../../lib/cn";
import { CountBadge } from "../Badge/Badge";
import "./Tabs.css";

/**
 * Tabs on Radix. Radix owns `role="tab"`/`aria-selected`/`aria-controls` and the
 * arrow/Home/End keyboard model (BR-07/A-09). Activation is automatic by
 * default; focus loops inside the list. Counts are supplied by the caller — the
 * primitive never fetches or counts.
 */
export type TabsProps = ComponentPropsWithoutRef<typeof RadixTabs.Root>;

export const Tabs = forwardRef<HTMLDivElement, TabsProps>(function Tabs(
  { className, activationMode = "automatic", ...rest },
  ref
) {
  return (
    <RadixTabs.Root
      ref={ref}
      activationMode={activationMode}
      className={cn("ui-tabs", className)}
      {...rest}
    />
  );
});

export type TabsListProps = ComponentPropsWithoutRef<typeof RadixTabs.List>;

export const TabsList = forwardRef<HTMLDivElement, TabsListProps>(
  function TabsList({ className, loop = true, ...rest }, ref) {
    return (
      <RadixTabs.List
        ref={ref}
        loop={loop}
        className={cn("ui-tabs__list", className)}
        {...rest}
      />
    );
  }
);

export interface TabsTriggerProps
  extends ComponentPropsWithoutRef<typeof RadixTabs.Trigger> {
  /** Optional count rendered as a `CountBadge` after the label. */
  count?: number;
}

export const TabsTrigger = forwardRef<HTMLButtonElement, TabsTriggerProps>(
  function TabsTrigger({ className, count, children, ...rest }, ref) {
    return (
      <RadixTabs.Trigger
        ref={ref}
        className={cn("ui-tabs__trigger", className)}
        {...rest}
      >
        {children}
        {typeof count === "number" ? <CountBadge count={count} /> : null}
      </RadixTabs.Trigger>
    );
  }
);

export type TabsContentProps = ComponentPropsWithoutRef<typeof RadixTabs.Content>;

export const TabsContent = forwardRef<HTMLDivElement, TabsContentProps>(
  function TabsContent({ className, ...rest }, ref) {
    return (
      <RadixTabs.Content
        ref={ref}
        className={cn("ui-tabs__content", className)}
        {...rest}
      />
    );
  }
);
