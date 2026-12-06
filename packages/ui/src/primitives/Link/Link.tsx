"use client";

import {
  forwardRef,
  type AnchorHTMLAttributes,
  type ReactNode,
} from "react";
import * as Slot from "radix-ui/slot";

import { cn } from "../../lib/cn";
import "./Link.css";

interface LinkBaseProps
  extends Omit<AnchorHTMLAttributes<HTMLAnchorElement>, "href"> {
  href: string;
  /**
   * Opens in a new tab: adds `target="_blank"`, `rel="noopener noreferrer"`,
   * a decorative 12px icon and the screen-reader text `labels.external`.
   */
  external?: boolean;
  /** Renders the single child instead of an `<a>` (e.g. `next/link`). */
  asChild?: boolean;
}

/**
 * `labels.external` is required at the type level whenever `external` is set
 * (BR-40/§5), so the new-tab behaviour is never conveyed by the icon alone.
 */
export type LinkProps = LinkBaseProps &
  (
    | { external: true; labels: { external: string } }
    | { external?: false; labels?: { external?: string } }
  );

function ExternalIcon(): ReactNode {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 12 12"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M4.5 2H2.5C2.224 2 2 2.224 2 2.5v7c0 .276.224.5.5.5h7c.276 0 .5-.224.5-.5V7.5"
        stroke="currentColor"
        strokeWidth="1.25"
        strokeLinecap="round"
      />
      <path
        d="M7 2h3v3M10 2 5.5 6.5"
        stroke="currentColor"
        strokeWidth="1.25"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

/**
 * Inline text link (BR-40). Colour reads `--link-text` (AA) and hover switches
 * to `--link-hover` with an underline; `:focus-visible` follows the shared
 * outline recipe (04 §3.1). It never changes font size and has **no** disabled
 * state — use `Button` when navigation must be blocked (`D-357` P3 #10).
 *
 * With `asChild` the props merge onto the single child (e.g. `next/link`); the
 * external icon can only be appended to the native `<a>`, so `asChild` +
 * `external` only sets `target`/`rel` — the consumer owns the child's hint.
 */
export const Link = forwardRef<HTMLAnchorElement, LinkProps>(function Link(
  props,
  ref
) {
  const {
    className,
    href,
    external = false,
    asChild = false,
    labels,
    children,
    ...rest
  } = props;

  const Comp = asChild ? Slot.Slot : "a";
  const externalLabel = external ? labels?.external : undefined;

  return (
    <Comp
      {...rest}
      ref={ref}
      href={href}
      className={cn("ui-link", className)}
      {...(external ? { target: "_blank", rel: "noopener noreferrer" } : {})}
    >
      {asChild ? (
        children
      ) : (
        <>
          {children}
          {external ? (
            <span className="ui-link__external">
              <ExternalIcon />
              {externalLabel ? (
                <span className="ui-link__sr">{externalLabel}</span>
              ) : null}
            </span>
          ) : null}
        </>
      )}
    </Comp>
  );
});
