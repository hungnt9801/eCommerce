import {
  forwardRef,
  type ElementType,
  type HTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import "./Card.css";

/**
 * Card surface (BR-31): `--surface-card` on a `--border-card` hairline with
 * `--shadow-sm`, `--radius` corners and `--space-4` padding. Static — no
 * interactive state — so it stays a server-friendly component.
 */

export type CardAs = "div" | "section" | "article";

export interface CardProps extends HTMLAttributes<HTMLElement> {
  /** Rendered element (default `div`). */
  as?: CardAs;
  /** `md` = `--space-4` padding; `none` for flush media/lists. */
  padding?: "md" | "none";
}

export const Card = forwardRef<HTMLElement, CardProps>(function Card(
  { className, as = "div", padding = "md", ...rest },
  ref
) {
  const Comp = as as ElementType;

  return (
    <Comp
      ref={ref}
      className={cn("ui-card", padding === "none" && "ui-card--flush", className)}
      {...rest}
    />
  );
});

export const CardHeader = forwardRef<HTMLDivElement, HTMLAttributes<HTMLDivElement>>(
  function CardHeader({ className, ...rest }, ref) {
    return (
      <div ref={ref} className={cn("ui-card__header", className)} {...rest} />
    );
  }
);

export type CardTitleAs = "h2" | "h3" | "h4";

export interface CardTitleProps extends HTMLAttributes<HTMLHeadingElement> {
  /** Heading level (default `h3`) so the page outline stays correct. */
  as?: CardTitleAs;
}

export const CardTitle = forwardRef<HTMLHeadingElement, CardTitleProps>(
  function CardTitle({ className, as = "h3", ...rest }, ref) {
    const Comp = as as ElementType;

    return (
      <Comp
        ref={ref}
        className={cn("ui-card__title", className)}
        {...rest}
      />
    );
  }
);

export const CardDescription = forwardRef<
  HTMLParagraphElement,
  HTMLAttributes<HTMLParagraphElement>
>(function CardDescription({ className, ...rest }, ref) {
  return (
    <p ref={ref} className={cn("ui-card__description", className)} {...rest} />
  );
});

export const CardActions = forwardRef<HTMLDivElement, HTMLAttributes<HTMLDivElement>>(
  function CardActions({ className, ...rest }, ref) {
    return (
      <div ref={ref} className={cn("ui-card__actions", className)} {...rest} />
    );
  }
);

export const CardContent = forwardRef<HTMLDivElement, HTMLAttributes<HTMLDivElement>>(
  function CardContent({ className, ...rest }, ref) {
    return (
      <div ref={ref} className={cn("ui-card__content", className)} {...rest} />
    );
  }
);

export const CardFooter = forwardRef<HTMLDivElement, HTMLAttributes<HTMLDivElement>>(
  function CardFooter({ className, ...rest }, ref) {
    return (
      <div ref={ref} className={cn("ui-card__footer", className)} {...rest} />
    );
  }
);
