import { forwardRef, type HTMLAttributes } from "react";
import { cva, type VariantProps } from "class-variance-authority";

import { cn } from "../../lib/cn";
import "./Badge.css";

/**
 * Pill badge. The consumer picks the `tone`; the primitive never infers colour
 * from a business enum (BR-15). Each tone is a `-soft`/`-on-soft` pair measured
 * to AA in both themes.
 */
const badgeVariants = cva("ui-badge", {
  variants: {
    tone: {
      neutral: "ui-badge--neutral",
      success: "ui-badge--success",
      warning: "ui-badge--warning",
      warning2: "ui-badge--warning2",
      danger: "ui-badge--danger",
      info: "ui-badge--info",
      primary: "ui-badge--primary",
    },
    size: {
      sm: "ui-badge--sm",
      md: "ui-badge--md",
    },
  },
  defaultVariants: {
    tone: "neutral",
    size: "md",
  },
});

export interface BadgeProps
  extends HTMLAttributes<HTMLSpanElement>,
    VariantProps<typeof badgeVariants> {
  /** Adds a leading status dot (decorative, `currentColor`). */
  dot?: boolean;
}

export const Badge = forwardRef<HTMLSpanElement, BadgeProps>(function Badge(
  { className, tone, size, dot = false, children, ...rest },
  ref
) {
  return (
    <span ref={ref} className={cn(badgeVariants({ tone, size }), className)} {...rest}>
      {dot ? <span className="ui-badge__dot" aria-hidden="true" /> : null}
      {children}
    </span>
  );
});

export interface CountBadgeProps extends HTMLAttributes<HTMLSpanElement> {
  /** Number to show; `0` still renders in a neutral grey rather than hiding. */
  count: number;
}

/**
 * Compact numeric badge used by `Tabs`. The contrast-safe background
 * `--badge-count-bg-aa` is required (E4): white on the brighter brand blue is
 * only 3.68. Counts are supplied by the caller — never computed here.
 */
export const CountBadge = forwardRef<HTMLSpanElement, CountBadgeProps>(
  function CountBadge({ className, count, ...rest }, ref) {
    return (
      <span
        ref={ref}
        className={cn("ui-count-badge", count === 0 && "ui-count-badge--zero", className)}
        {...rest}
      >
        {count}
      </span>
    );
  }
);

export { badgeVariants };
