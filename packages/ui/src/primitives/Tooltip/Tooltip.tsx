"use client";

import {
  forwardRef,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { Tooltip as RadixTooltip } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Tooltip.css";

/**
 * Tooltip on Radix. `content` is **required at the type level** so a tooltip
 * cannot ship empty (BR-24). Radix wires `aria-describedby` from the bubble to
 * the trigger and shows it on hover *and* keyboard focus; `Esc` hides it. A
 * tooltip never traps focus and must only hold supplemental text (BR-09/§3.3.1).
 */
export interface TooltipProps
  extends Omit<
    ComponentPropsWithoutRef<typeof RadixTooltip.Content>,
    "children" | "content"
  > {
  /** Bubble body — required prop (BR-24). */
  content: ReactNode;
  /** Trigger element; receives `aria-describedby` from Radix. */
  children: ReactNode;
  /** Hover/focus open delay in milliseconds (spec default 300). */
  delayDuration?: number;
  /** Grace period before a following tooltip can open (spec default 100). */
  skipDelayDuration?: number;
}

export const Tooltip = forwardRef<HTMLDivElement, TooltipProps>(function Tooltip(
  {
    content,
    children,
    className,
    side = "top",
    align = "center",
    sideOffset = 4,
    delayDuration = 300,
    skipDelayDuration = 100,
    ...rest
  },
  ref
) {
  return (
    <RadixTooltip.Provider
      delayDuration={delayDuration}
      skipDelayDuration={skipDelayDuration}
    >
      <RadixTooltip.Root>
        <RadixTooltip.Trigger asChild>{children}</RadixTooltip.Trigger>
        <RadixTooltip.Portal>
          <RadixTooltip.Content
            ref={ref}
            side={side}
            align={align}
            sideOffset={sideOffset}
            className={cn("ui-tooltip", className)}
            {...rest}
          >
            {content}
            <RadixTooltip.Arrow
              className="ui-tooltip__arrow"
              width={10}
              height={5}
            />
          </RadixTooltip.Content>
        </RadixTooltip.Portal>
      </RadixTooltip.Root>
    </RadixTooltip.Provider>
  );
});
