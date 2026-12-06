"use client";

import {
  forwardRef,
  useEffect,
  useState,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { resolveDefaultStorage, type UiStorage } from "../../lib/storage";
import {
  Accordion,
  AccordionItem,
} from "../../primitives/Accordion/Accordion";
import { IconButton } from "../../primitives/IconButton/IconButton";
import { Tooltip } from "../../primitives/Tooltip/Tooltip";
import "./Sidebar.css";

/**
 * Sidebar pattern (`UI-47`, `07` §3.6, BR-07/BR-08). Presentational only: the
 * app filters the menu by permission, drops empty groups, computes `active`
 * and supplies `href`/`renderLink` (e.g. `next/link`). The package never
 * imports `next/*`, never reads the URL and holds zero strings — every label
 * arrives through props.
 *
 * Expanded: one `Accordion` (`type="multiple"`, every group open) with the
 * group name as the heading. Collapsed: no group headings, a flat list of
 * icon-only links with a `Tooltip`; active state keeps a non-colour cue
 * (`aria-current` + left bar) so it is not colour-only (BR-18).
 *
 * Widths 256/64px, the 28px toggle, 20px icon, 11px group label, 10px note
 * badge and 6px fallback dot are layout constants the spec pins — `02` §3.6
 * has no `--sidebar-*` token yet, same as the 52px topbar (BR-03/BR-07).
 */

export interface SidebarItem {
  id: string;
  label: ReactNode;
  href: string;
  /** Decorative icon node (e.g. Phosphor 20px). Missing ⇒ a 6px dot. */
  icon?: ReactNode;
  /** Current route — the app computes this, the package never reads the URL. */
  active?: boolean;
  disabled?: boolean;
  /** Small badge (e.g. “sắp có”) shown next to the label while expanded. */
  note?: ReactNode;
}

export interface SidebarGroup {
  id: string;
  label: ReactNode;
  items: SidebarItem[];
}

export interface SidebarRenderProps {
  href: string;
  className: string;
  "aria-current"?: "page";
  "aria-disabled"?: boolean;
  title?: string;
  children: ReactNode;
}

export interface SidebarLabels {
  /** `aria-label` of the toggle when collapsed (opens the sidebar). */
  expand: string;
  /** `aria-label` of the toggle when expanded (collapses the sidebar). */
  collapse: string;
  /** Accessible name of the `<nav>` landmark. */
  nav: string;
  /** Screen-reader message when `groups` is empty. */
  empty: string;
}

export interface SidebarProps
  extends Omit<HTMLAttributes<HTMLElement>, "children" | "onChange"> {
  /** Menu the app already filtered by permission; empty groups are dropped. */
  groups: SidebarGroup[];
  /** Controlled collapsed state — wins over storage. */
  collapsed?: boolean;
  /** Uncontrolled initial state; default expanded. */
  defaultCollapsed?: boolean;
  /** Fires on every toggle (controlled and uncontrolled). */
  onCollapsedChange?: (collapsed: boolean) => void;
  /**
   * App-owned storage key (e.g. `nh:shell:collapsed:v1:<business>`). Uncontrolled
   * only: the remembered value is restored after mount, so SSR renders open.
   */
  collapsedStorageKey?: string;
  /** Storage adapter; defaults to `window.localStorage` on the client (`null` on SSR). */
  storage?: UiStorage;
  /** Replace the default `<a>` (e.g. `next/link`). */
  renderLink?: (item: SidebarItem, props: SidebarRenderProps) => ReactNode;
  labels: SidebarLabels;
}

function defaultRenderLink(_item: SidebarItem, props: SidebarRenderProps) {
  return <a {...props}>{props.children}</a>;
}

function CollapseIcon() {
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
        d="M7.5 4.5L4 8l3.5 3.5M12 4.5L8.5 8l3.5 3.5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function ExpandIcon() {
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
        d="M8.5 4.5L12 8l-3.5 3.5M4 4.5L7.5 8 4 11.5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function ItemContent({
  item,
  collapsed,
}: {
  item: SidebarItem;
  collapsed: boolean;
}) {
  return (
    <>
      <span className="ui-sidebar__icon" aria-hidden="true">
        {item.icon ?? <span className="ui-sidebar__dot" />}
      </span>
      {collapsed ? (
        // Icon-only: the accessible name comes from this visually hidden label;
        // the tooltip is supplemental.
        <span className="ui-sidebar__sr-only">{item.label}</span>
      ) : (
        <span className="ui-sidebar__label">{item.label}</span>
      )}
      {!collapsed && item.note !== undefined && item.note !== null ? (
        <span className="ui-sidebar__note">{item.note}</span>
      ) : null}
    </>
  );
}

function WithTooltip({
  collapsed,
  label,
  children,
}: {
  collapsed: boolean;
  label: ReactNode;
  children: ReactNode;
}) {
  if (!collapsed) return <>{children}</>;
  return <Tooltip content={label}>{children}</Tooltip>;
}

export const Sidebar = forwardRef<HTMLElement, SidebarProps>(function Sidebar(
  {
    groups,
    collapsed,
    defaultCollapsed = false,
    onCollapsedChange,
    collapsedStorageKey,
    storage,
    renderLink = defaultRenderLink,
    labels,
    className,
    style,
    ...rest
  },
  ref
) {
  const controlled = collapsed !== undefined;
  const [internalCollapsed, setInternalCollapsed] =
    useState<boolean>(defaultCollapsed);

  // Uncontrolled only: restore the remembered value after mount. Never read
  // storage during render, so SSR always renders the sidebar open (BR-07).
  useEffect(() => {
    if (controlled || !collapsedStorageKey) return;
    const store = storage ?? resolveDefaultStorage();
    if (!store) return;
    let raw: string | null = null;
    try {
      raw = store.getItem(collapsedStorageKey);
    } catch {
      return;
    }
    if (raw === "true") setInternalCollapsed(true);
    else if (raw === "false") setInternalCollapsed(false);
  }, [controlled, collapsedStorageKey, storage]);

  const isCollapsed = controlled ? collapsed : internalCollapsed;

  const toggle = () => {
    const next = !isCollapsed;
    if (!controlled) setInternalCollapsed(next);
    if (collapsedStorageKey) {
      const store = storage ?? resolveDefaultStorage();
      if (store) {
        try {
          store.setItem(collapsedStorageKey, next ? "true" : "false");
        } catch {
          // Storage may be blocked (private mode / quota) — ignore (BR-07).
        }
      }
    }
    onCollapsedChange?.(next);
  };

  const renderItem = (item: SidebarItem, key: string = item.id) => {
    const active = item.active === true;

    if (item.disabled) {
      return (
        <li key={key} className="ui-sidebar__item">
          <WithTooltip collapsed={isCollapsed} label={item.label}>
            <span
              className="ui-sidebar__link ui-sidebar__link--disabled"
              aria-disabled="true"
            >
              <ItemContent item={item} collapsed={isCollapsed} />
            </span>
          </WithTooltip>
        </li>
      );
    }

    const props: SidebarRenderProps = {
      href: item.href,
      className: cn("ui-sidebar__link", active && "ui-sidebar__link--active"),
      ...(active ? { "aria-current": "page" as const } : {}),
      ...(isCollapsed && typeof item.label === "string"
        ? { title: item.label }
        : {}),
      children: <ItemContent item={item} collapsed={isCollapsed} />,
    };

    return (
      <li key={key} className="ui-sidebar__item">
        <WithTooltip collapsed={isCollapsed} label={item.label}>
          {renderLink(item, props)}
        </WithTooltip>
      </li>
    );
  };

  const isEmpty = groups.length === 0;

  return (
    <aside
      ref={ref}
      className={cn(
        "ui-sidebar",
        isCollapsed && "ui-sidebar--collapsed",
        className
      )}
      style={{ width: isCollapsed ? 64 : 256, ...style }}
      data-collapsed={isCollapsed ? "true" : "false"}
      {...rest}
    >
      <nav className="ui-sidebar__nav" aria-label={labels.nav}>
        <div className="ui-sidebar__toggle-row">
          <IconButton
            className="ui-sidebar__toggle"
            size="sm"
            variant="ghost"
            aria-label={isCollapsed ? labels.expand : labels.collapse}
            aria-expanded={!isCollapsed}
            onClick={toggle}
          >
            {isCollapsed ? <ExpandIcon /> : <CollapseIcon />}
          </IconButton>
        </div>

        {isEmpty ? (
          <p className="ui-sidebar__sr-only">{labels.empty}</p>
        ) : isCollapsed ? (
          // Collapsed: no group headings, one flat icon-only list.
          <ul className="ui-sidebar__list">
            {groups.flatMap((group) =>
              group.items.map((item) =>
                renderItem(item, `${group.id}:${item.id}`)
              )
            )}
          </ul>
        ) : (
          <Accordion
            type="multiple"
            defaultValue={groups.map((group) => group.id)}
            className="ui-sidebar__groups"
          >
            {groups.map((group) => (
              <AccordionItem
                key={group.id}
                value={group.id}
                headingAs="h3"
                className="ui-sidebar__group"
                title={
                  <span className="ui-sidebar__group-label">
                    {group.label}
                  </span>
                }
              >
                <ul className="ui-sidebar__list">
                  {group.items.map((item) => renderItem(item))}
                </ul>
              </AccordionItem>
            ))}
          </Accordion>
        )}
      </nav>
    </aside>
  );
});
