"use client";

import { forwardRef, type HTMLAttributes, type ReactNode } from "react";

import { cn } from "../../lib/cn";
import { Kbd } from "../../primitives/Kbd/Kbd";
import "./Topbar.css";

/**
 * Topbar (`UI-47`, `07` §3.2, BR-03). Presentational only: the app supplies the
 * brand, the business switcher, the search handler and the user menu as slots.
 *
 * Height is a **layout constant** (52px) — `02` §3.6 has no `--topbar-h` token yet
 * (`07` BR-03). No theme/density switch strip: those moved into the user menu
 * (`D-346`). The package holds zero strings — `search.label` is app-supplied.
 */

export interface TopbarSearch {
  /** Visible/accessibility label for the search trigger (e.g. “Tìm kiếm…”). */
  label: string;
  /** Keys shown inside the `Kbd` chip; default `["Ctrl", "K"]`. */
  hotkey?: string[];
  /** `aria-keyshortcuts` value; default `"Control+K"`. */
  shortcut?: string;
  /** Opens the command palette (the app owns the palette + routing). */
  onOpen: () => void;
}

export interface TopbarLabels {
  /** Static business label rendered when no `businessSwitcher` slot is given. */
  businessLabel?: string;
}

export interface TopbarProps
  extends Omit<HTMLAttributes<HTMLElement>, "children"> {
  /** Brand text/node (`APP_NAME` — never the Nhanh logo, U4). */
  brand?: ReactNode;
  /** `BusinessSwitcher` or any app-supplied switcher node. */
  businessSwitcher?: ReactNode;
  /** Search trigger config — omitted means no search button. */
  search?: TopbarSearch;
  /** `UserMenu` or any app-supplied right-side node. */
  userMenu?: ReactNode;
  labels?: TopbarLabels;
}

function SearchIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <circle cx="7" cy="7" r="4.5" stroke="currentColor" strokeWidth="1.5" />
      <path
        d="M10.5 10.5L13.5 13.5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

export const Topbar = forwardRef<HTMLElement, TopbarProps>(function Topbar(
  { brand, businessSwitcher, search, userMenu, labels, className, ...rest },
  ref
) {
  const searchHotkey = search?.hotkey ?? ["Ctrl", "K"];

  return (
    <header ref={ref} className={cn("ui-topbar", className)} {...rest}>
      <div className="ui-topbar__left">
        {brand !== undefined && brand !== null ? (
          <div className="ui-topbar__brand">{brand}</div>
        ) : null}
        {businessSwitcher !== undefined && businessSwitcher !== null ? (
          <div className="ui-topbar__business">{businessSwitcher}</div>
        ) : labels?.businessLabel ? (
          <span className="ui-topbar__business-label">
            {labels.businessLabel}
          </span>
        ) : null}
      </div>

      {search ? (
        <button
          type="button"
          className="ui-topbar__search"
          /*
            WCAG 2.5.3 (`label-content-name-mismatch`): the visible text is the
            label **plus** the rendered hotkey chip ("Ctrl + K"), so the
            accessible name must contain both. The chip itself is decorative;
            `aria-keyshortcuts` still exposes the real shortcut to AT.
          */
          aria-label={`${search.label} ${searchHotkey.join(" + ")}`}
          aria-keyshortcuts={search.shortcut ?? "Control+K"}
          onClick={search.onOpen}
        >
          <span className="ui-topbar__search-icon" aria-hidden="true">
            <SearchIcon />
          </span>
          <span className="ui-topbar__search-label">{search.label}</span>
          <Kbd keys={searchHotkey} className="ui-topbar__search-kbd" />
        </button>
      ) : null}

      <div className="ui-topbar__right">{userMenu}</div>
    </header>
  );
});
