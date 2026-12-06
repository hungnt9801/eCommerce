"use client";

import {
  forwardRef,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import "./EmptyState.css";

export interface EmptyStateProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "title" | "children"> {
  /** Required heading; the app supplies the wording (empty vs filtered). */
  title: ReactNode;
  /** Supporting sentence (optional). */
  description?: ReactNode;
  /** Decorative illustration; hidden from assistive technology. */
  icon?: ReactNode;
  /** Primary action area (optional); the app owns the control. */
  action?: ReactNode;
  /** `sm` is the compact variant used inside cards and drawers. */
  size?: "sm" | "md";
  /** Heading level; defaults to `h3` so the page keeps exactly one `h1`. */
  titleAs?: "h2" | "h3" | "h4";
}

/**
 * Empty state for "no rows yet" and "nothing matched the filter"
 * (06 BR-17/BR-37). It deliberately carries **no** `role="alert"` — empty is
 * not an error. The copy comes from props, so filtered-empty and
 * never-created copy stay distinct without any string in the package.
 */
export const EmptyState = forwardRef<HTMLDivElement, EmptyStateProps>(
  function EmptyState(
    {
      className,
      title,
      description,
      icon,
      action,
      size = "md",
      titleAs = "h3",
      ...rest
    },
    ref
  ) {
    const Heading = titleAs;

    return (
      <div
        {...rest}
        ref={ref}
        className={cn("ui-empty-state", `ui-empty-state--${size}`, className)}
      >
        {icon ? (
          <div className="ui-empty-state__icon" aria-hidden="true">
            {icon}
          </div>
        ) : null}
        <Heading className="ui-empty-state__title">{title}</Heading>
        {description ? (
          <p className="ui-empty-state__description">{description}</p>
        ) : null}
        {action ? <div className="ui-empty-state__action">{action}</div> : null}
      </div>
    );
  }
);
