import {
  forwardRef,
  type AnchorHTMLAttributes,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import "./Breadcrumb.css";

export interface BreadcrumbEntry {
  label: ReactNode;
  /** Omit on the current (last) entry; it renders as plain text. */
  href?: string;
  /** Native tooltip for truncated labels. */
  title?: string;
}

export interface BreadcrumbProps
  extends Omit<HTMLAttributes<HTMLElement>, "aria-label" | "children"> {
  /** Accessible name of the `<nav>` — **required** at the type level (BR-33). */
  "aria-label": string;
  /** Declarative entries; alternative to composing children. */
  items?: BreadcrumbEntry[];
  /**
   * Collapses the middle of `items` to a static `…` when the list is longer
   * (minimal implementation — no dropdown yet, BR-33/§6).
   */
  maxItems?: number;
  /** Separator rendered `aria-hidden` (default `/`). */
  separator?: ReactNode;
  children?: ReactNode;
}

const DEFAULT_SEPARATOR = "/";

export const BreadcrumbItem = forwardRef<
  HTMLLIElement,
  HTMLAttributes<HTMLLIElement>
>(function BreadcrumbItem({ className, ...rest }, ref) {
  return (
    <li ref={ref} className={cn("ui-breadcrumb__item", className)} {...rest} />
  );
});

export const BreadcrumbLink = forwardRef<
  HTMLAnchorElement,
  AnchorHTMLAttributes<HTMLAnchorElement>
>(function BreadcrumbLink({ className, children, ...rest }, ref) {
  return (
    <a ref={ref} className={cn("ui-breadcrumb__link", className)} {...rest}>
      {children}
    </a>
  );
});

export const BreadcrumbCurrent = forwardRef<
  HTMLSpanElement,
  HTMLAttributes<HTMLSpanElement>
>(function BreadcrumbCurrent({ className, ...rest }, ref) {
  return (
    <span
      {...rest}
      ref={ref}
      aria-current="page"
      className={cn("ui-breadcrumb__current", className)}
    />
  );
});

function EntryView({ entry, current }: { entry: BreadcrumbEntry; current: boolean }) {
  if (current) {
    return (
      <BreadcrumbItem>
        <BreadcrumbCurrent title={entry.title}>{entry.label}</BreadcrumbCurrent>
      </BreadcrumbItem>
    );
  }

  if (entry.href) {
    return (
      <BreadcrumbItem>
        <BreadcrumbLink href={entry.href} title={entry.title}>
          {entry.label}
        </BreadcrumbLink>
      </BreadcrumbItem>
    );
  }

  return (
    <BreadcrumbItem>
      <span className="ui-breadcrumb__text" title={entry.title}>
        {entry.label}
      </span>
    </BreadcrumbItem>
  );
}

function Separator({ children }: { children: ReactNode }) {
  return (
    <li className="ui-breadcrumb__sep" aria-hidden="true">
      {children}
    </li>
  );
}

function ItemsList({
  items,
  maxItems,
  separator,
}: {
  items: BreadcrumbEntry[];
  maxItems?: number;
  separator: ReactNode;
}) {
  const collapsed = Boolean(
    maxItems && maxItems >= 2 && items.length > maxItems
  );

  if (collapsed) {
    const first = items[0];
    const last = items[items.length - 1];

    return (
      <>
        <EntryView key="first" entry={first} current={false} />
        <Separator key="sep-collapsed-1">{separator}</Separator>
        <BreadcrumbItem key="ellipsis">
          <span className="ui-breadcrumb__ellipsis" aria-hidden="true">
            …
          </span>
        </BreadcrumbItem>
        <Separator key="sep-collapsed-2">{separator}</Separator>
        <EntryView key="last" entry={last} current />
      </>
    );
  }

  const nodes: ReactNode[] = [];

  items.forEach((entry, index) => {
    if (index > 0) {
      nodes.push(
        <Separator key={`sep-${index}`}>{separator}</Separator>
      );
    }
    nodes.push(
      <EntryView
        key={`item-${index}`}
        entry={entry}
        current={index === items.length - 1}
      />
    );
  });

  return <>{nodes}</>;
}

/**
 * Breadcrumb navigation on `<nav>` + `<ol>` (BR-33). The last entry is plain
 * text with `aria-current="page"`; separators are `aria-hidden`; long labels
 * are truncated with `…` and exposed via `title`.
 */
export const Breadcrumb = forwardRef<HTMLElement, BreadcrumbProps>(
  function Breadcrumb(
    {
      className,
      "aria-label": ariaLabel,
      items,
      maxItems,
      separator = DEFAULT_SEPARATOR,
      children,
      ...rest
    },
    ref
  ) {
    const content =
      items && items.length > 0 ? (
        <ItemsList items={items} maxItems={maxItems} separator={separator} />
      ) : (
        children
      );

    return (
      <nav
        {...rest}
        ref={ref}
        aria-label={ariaLabel}
        className={cn("ui-breadcrumb", className)}
      >
        <ol className="ui-breadcrumb__list">{content}</ol>
      </nav>
    );
  }
);
