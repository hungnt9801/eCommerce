"use client";

import {
  forwardRef,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { Accordion as RadixAccordion } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Accordion.css";

/**
 * Accordion on Radix. `type="single"` (with optional `collapsible`) or
 * `type="multiple"`; the item is a `<button>` trigger inside a heading so
 * Enter/Space, ArrowUp/Down and Home/End work out of the box (BR-35/§4).
 */
export type AccordionProps = ComponentPropsWithoutRef<
  typeof RadixAccordion.Root
>;

export const Accordion = forwardRef<HTMLDivElement, AccordionProps>(
  function Accordion({ className, ...rest }, ref) {
    return (
      <RadixAccordion.Root
        ref={ref}
        className={cn("ui-accordion", className)}
        {...rest}
      />
    );
  }
);

/** Heading level wrapping the trigger; default `h3` (BR-35). */
export type AccordionHeadingLevel = "h2" | "h3" | "h4";

export interface AccordionItemProps
  extends Omit<
    ComponentPropsWithoutRef<typeof RadixAccordion.Item>,
    "title"
  > {
  /** Visible section title, rendered inside the trigger button. */
  title: ReactNode;
  /** Heading element that wraps the trigger (BR-35). */
  headingAs?: AccordionHeadingLevel;
}

function ChevronIcon() {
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

/**
 * One section: heading + trigger button + collapsible content. The chevron
 * rotates with `--motion-base`; the open/close height animation keeps the
 * surrounding layout from jumping (BR-35).
 */
export const AccordionItem = forwardRef<HTMLDivElement, AccordionItemProps>(
  function AccordionItem(
    { className, title, headingAs = "h3", children, ...rest },
    ref
  ) {
    const Heading = headingAs;

    return (
      <RadixAccordion.Item
        ref={ref}
        className={cn("ui-accordion__item", className)}
        {...rest}
      >
        <RadixAccordion.Header asChild>
          <Heading className="ui-accordion__heading">
            <RadixAccordion.Trigger className="ui-accordion__trigger">
              <span className="ui-accordion__title">{title}</span>
              <span className="ui-accordion__chevron" aria-hidden="true">
                <ChevronIcon />
              </span>
            </RadixAccordion.Trigger>
          </Heading>
        </RadixAccordion.Header>
        <RadixAccordion.Content className="ui-accordion__content">
          <div className="ui-accordion__content-inner">{children}</div>
        </RadixAccordion.Content>
      </RadixAccordion.Item>
    );
  }
);
