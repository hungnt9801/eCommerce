import type { ReactNode } from "react";

import { cn } from "../../lib/cn";
import "./AppShell.css";

/**
 * AppShell frame (`UI-47`, `07` §3.1/§3.8, BR-10). Server-safe: pure markup,
 * zero hooks, zero `next/*` imports. The app supplies every slot and every
 * string; the package only owns the grid + skip link.
 *
 * Order is load-bearing: the skip link is the **first** focusable element in
 * the tab order, so it moves before the topbar and before the sidebar.
 */

/** Skip link contract — `href` defaults to `#${mainId}` (`#main`). */
export interface AppShellSkipLink {
  href?: string;
  /** Visible text; supplied by the app (the package holds no strings). */
  label: string;
}

export interface AppShellProps {
  /** Full-width top row; usually `Topbar`, which renders the `<header>`. */
  topbar: ReactNode;
  /** Left column inside `<aside aria-label={asideLabel}>`; usually `Sidebar`. */
  sidebar: ReactNode;
  /** Page content, placed inside `<main id={mainId} tabIndex={-1}>`. */
  children: ReactNode;
  /** First focusable element; jumps to the main landmark. */
  skipLink: AppShellSkipLink;
  /** `id` of the `<main>` landmark the skip link targets. Default `"main"`. */
  mainId?: string;
  /** Accessible name of the `<aside>` landmark. */
  asideLabel?: string;
  className?: string;
}

export function AppShell({
  topbar,
  sidebar,
  children,
  skipLink,
  mainId = "main",
  asideLabel,
  className,
}: AppShellProps) {
  return (
    <div className={cn("ui-app-shell", className)}>
      <a
        className="ui-app-shell__skip-link"
        href={skipLink.href ?? `#${mainId}`}
      >
        {skipLink.label}
      </a>
      <div className="ui-app-shell__topbar">{topbar}</div>
      <div className="ui-app-shell__body">
        <aside className="ui-app-shell__sidebar" aria-label={asideLabel}>
          {sidebar}
        </aside>
        <main id={mainId} tabIndex={-1} className="ui-app-shell__main">
          {children}
        </main>
      </div>
    </div>
  );
}
