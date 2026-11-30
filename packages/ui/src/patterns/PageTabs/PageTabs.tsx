import { forwardRef, type HTMLAttributes, type MouseEvent, type ReactNode } from "react";

import { cn } from "../../lib/cn";
import { CountBadge } from "../../primitives/Badge/Badge";
import "./PageTabs.css";

/**
 * Page tabs pattern (`UI-45`, BR-13, A-09). Navigation rendered as links inside
 * `<nav aria-label>` with `aria-current="page"` on the active item — never
 * `role="tab"` (`D-359` ④). The app supplies `href` and may supply `renderLink`
 * for `next/link`; the package never imports `next/*`.
 */

export interface PageTabsItem {
  value: string;
  label: ReactNode;
  /** `0` still renders a grey badge; `undefined` renders none. */
  count?: number;
  href: string;
  disabled?: boolean;
}

export interface PageTabsRenderProps {
  href: string;
  className: string;
  "aria-current"?: "page";
  "aria-disabled"?: boolean;
  onClick?: (event: MouseEvent<HTMLAnchorElement>) => void;
  children: ReactNode;
}

export interface PageTabsLabels {
  /** Accessible name of the `<nav>` — **required**. */
  nav: string;
}

export interface PageTabsProps
  extends Omit<HTMLAttributes<HTMLElement>, "onChange"> {
  items: PageTabsItem[];
  /** `value` of the current item. */
  value: string;
  /** Replace the default `<a>` (e.g. `next/link`). */
  renderLink?: (item: PageTabsItem, props: PageTabsRenderProps) => ReactNode;
  labels: PageTabsLabels;
}

function defaultRenderLink(_item: PageTabsItem, props: PageTabsRenderProps) {
  return <a {...props}>{props.children}</a>;
}

export const PageTabs = forwardRef<HTMLElement, PageTabsProps>(
  function PageTabs(
    { items, value, renderLink = defaultRenderLink, labels, className, ...rest },
    ref
  ) {
    return (
      <nav
        {...rest}
        ref={ref}
        aria-label={labels.nav}
        className={cn("ui-page-tabs", className)}
      >
        <ul className="ui-page-tabs__list">
          {items.map((item) => {
            const active = item.value === value;
            const props: PageTabsRenderProps = {
              href: item.href,
              className: cn(
                "ui-page-tabs__link",
                active && "ui-page-tabs__link--active",
                item.disabled && "ui-page-tabs__link--disabled"
              ),
              ...(active ? { "aria-current": "page" as const } : {}),
              ...(item.disabled ? { "aria-disabled": true } : {}),
              onClick: item.disabled
                ? (event: MouseEvent<HTMLAnchorElement>) => event.preventDefault()
                : undefined,
              children: (
                <>
                  <span className="ui-page-tabs__label">{item.label}</span>
                  {item.count !== undefined ? (
                    <CountBadge
                      count={item.count}
                      className="ui-page-tabs__count"
                    />
                  ) : null}
                </>
              ),
            };

            return (
              <li key={item.value} className="ui-page-tabs__item">
                {renderLink(item, props)}
              </li>
            );
          })}
        </ul>
      </nav>
    );
  }
);
