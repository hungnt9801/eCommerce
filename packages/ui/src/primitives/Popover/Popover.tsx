"use client";

import {
  forwardRef,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { Popover as RadixPopover } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Popover.css";

/**
 * Popover on Radix. The trigger receives `aria-expanded`/`aria-controls` from
 * Radix; `Esc` and outside clicks close it and focus returns to the trigger.
 * `modal` turns on the focus trap and body scroll lock; the default is
 * non-modal so a light filter panel does not hijack the page (§3.3.2/BR-09).
 * The primitive never fetches — the caller owns content and data.
 */
export interface PopoverProps
  extends Omit<ComponentPropsWithoutRef<typeof RadixPopover.Content>, "asChild"> {
  /** Element that opens the popover. */
  trigger: ReactNode;
  /** Controlled open state (Radix). */
  open?: boolean;
  /** Uncontrolled initial open state (Radix). */
  defaultOpen?: boolean;
  /** Open state change callback (Radix). */
  onOpenChange?: (open: boolean) => void;
  /** Trap focus + lock scroll while open (default false). */
  modal?: boolean;
}

export const Popover = forwardRef<HTMLDivElement, PopoverProps>(function Popover(
  {
    trigger,
    open,
    defaultOpen,
    onOpenChange,
    modal = false,
    className,
    side = "bottom",
    align = "start",
    sideOffset = 4,
    collisionPadding = 8,
    children,
    ...rest
  },
  ref
) {
  return (
    <RadixPopover.Root
      open={open}
      defaultOpen={defaultOpen}
      onOpenChange={onOpenChange}
      modal={modal}
    >
      <RadixPopover.Trigger asChild>{trigger}</RadixPopover.Trigger>
      <RadixPopover.Portal>
        <RadixPopover.Content
          ref={ref}
          side={side}
          align={align}
          sideOffset={sideOffset}
          collisionPadding={collisionPadding}
          className={cn("ui-popover", className)}
          {...rest}
        >
          {children}
          <RadixPopover.Arrow className="ui-popover__arrow" width={12} height={6} />
        </RadixPopover.Content>
      </RadixPopover.Portal>
    </RadixPopover.Root>
  );
});
