import { forwardRef, type HTMLAttributes, type ReactNode } from "react";

import { cn } from "../../lib/cn";
import "./DescriptionList.css";

export interface DescriptionListProps
  extends HTMLAttributes<HTMLDListElement> {
  /** Grid columns; collapses to one column at ≤1024px (BR-39). */
  columns?: 1 | 2 | 3;
}

/**
 * Term/value pairs on `<dl>` with a CSS grid. Purely presentational; empty
 * values are the caller's business — the primitive never prints a placeholder
 * (BR-39).
 */
export const DescriptionList = forwardRef<HTMLDListElement, DescriptionListProps>(
  function DescriptionList({ className, columns = 1, ...rest }, ref) {
    return (
      <dl
        ref={ref}
        className={cn("ui-desc-list", `ui-desc-list--${columns}`, className)}
        {...rest}
      />
    );
  }
);

export interface DescriptionItemProps
  extends HTMLAttributes<HTMLDivElement> {
  /** Label in the `<dt>`. */
  term: ReactNode;
  /** Tabular figures for numbers, left-aligned (BR-39). */
  numeric?: boolean;
}

/** `<dt>` + `<dd>` pair wrapped in a `<div>` so the list can be a grid. */
export const DescriptionItem = forwardRef<HTMLDivElement, DescriptionItemProps>(
  function DescriptionItem(
    { className, term, numeric = false, children, ...rest },
    ref
  ) {
    return (
      <div
        ref={ref}
        className={cn("ui-desc-list__item", className)}
        {...rest}
      >
        <dt className="ui-desc-list__term">{term}</dt>
        <dd
          className={cn(
            "ui-desc-list__value",
            numeric && "ui-desc-list__value--numeric"
          )}
        >
          {children}
        </dd>
      </div>
    );
  }
);
