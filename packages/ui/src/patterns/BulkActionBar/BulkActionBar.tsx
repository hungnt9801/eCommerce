"use client";

import {
  forwardRef,
  useEffect,
  useState,
  type HTMLAttributes,
  type KeyboardEventHandler,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { AlertDialog } from "../../primitives/AlertDialog/AlertDialog";
import { Button } from "../../primitives/Button/Button";
import { Card } from "../../primitives/Card/Card";
import {
  DropdownMenu,
  type MenuItem,
} from "../../primitives/DropdownMenu/DropdownMenu";
import "./BulkActionBar.css";

/**
 * Bulk action bar pattern (`UI-45`, BR-14, `D-359`). Renders only while
 * `selectedCount > 0`, so it never reserves space before a selection exists.
 *
 * The first action is the primary button; the rest live in a "more actions"
 * dropdown (non-destructive first, destructive last behind a separator).
 * Destructive actions always go through `AlertDialog` (overlay clicks never
 * confirm). While `running` the whole bar is disabled, `aria-busy` and the
 * primary button shows the loading label; a short activation lock also stops a
 * double click from firing the action twice (`nextjs-admin-rules` F7).
 *
 * Results are reported in three separate groups (success / skipped / failed)
 * and never merged (`BillTable` precedent). The pattern never calls APIs —
 * the caller owns action visibility and server-side checks (§4.4).
 */

export interface BulkActionConfirm {
  title: string;
  description: string;
  confirm: string;
  cancel: string;
}

interface BulkActionBase {
  key: string;
  label: string;
  icon?: ReactNode;
  onSelect: () => void;
  /** Opens an `AlertDialog` before running when present. */
  confirm?: BulkActionConfirm;
}

/** Destructive actions must carry `confirm` so a dialog always guards them. */
export type BulkAction =
  | (BulkActionBase & { tone?: "default" })
  | (BulkActionBase & { tone: "danger"; confirm: BulkActionConfirm });

export interface BulkActionBarResult {
  success: number;
  skipped: number;
  failed: number;
  /** Optional expanded list (e.g. per-row failures). */
  details?: ReactNode;
}

export interface BulkActionBarLabels {
  selected: (count: number) => string;
  /** Accessible name of the `role="region"` bar. */
  selectedRegion: string;
  clear: string;
  running: string;
  success: (count: number) => string;
  skipped: (count: number) => string;
  failed: (count: number) => string;
  /** Trigger of the secondary actions menu. */
  actionsMenu: string;
}

export interface BulkActionBarProps
  extends Omit<HTMLAttributes<HTMLElement>, "children"> {
  /** `0` (or less) unmounts the bar entirely (BR-14). */
  selectedCount: number;
  actions?: BulkAction[];
  /** Clears the selection; also fired by `Esc` while the bar has focus. */
  onClear: () => void;
  running?: boolean;
  result?: BulkActionBarResult;
  /** Native sticky positioning over the table (off by default). */
  sticky?: boolean;
  labels: BulkActionBarLabels;
}

/** Duplicate-click window for synchronous actions (F7). */
const ACTIVATE_LOCK_MS = 250;

function isOverlayEvent(target: EventTarget | null): boolean {
  if (!(target instanceof Element)) return false;
  return Boolean(
    target.closest("[role='dialog'],[role='alertdialog'],[role='menu']")
  );
}

export const BulkActionBar = forwardRef<HTMLElement, BulkActionBarProps>(
  function BulkActionBar(
    {
      selectedCount,
      actions = [],
      onClear,
      running = false,
      result,
      sticky = false,
      labels,
      className,
      onKeyDown,
      ...rest
    },
    ref
  ) {
    const [pending, setPending] = useState<{
      action: BulkAction;
      confirm: BulkActionConfirm;
    } | null>(null);
    const [activating, setActivating] = useState(false);

    // A cleared selection also dismisses any confirm dialog still open.
    useEffect(() => {
      if (selectedCount > 0) return;
      setPending(null);
      setActivating(false);
    }, [selectedCount]);

    // Release the duplicate-click lock once nothing is in flight.
    useEffect(() => {
      if (!activating || running) return;
      const timer = window.setTimeout(
        () => setActivating(false),
        ACTIVATE_LOCK_MS
      );
      return () => window.clearTimeout(timer);
    }, [activating, running]);

    if (selectedCount <= 0) return null;

    const busy = running || activating;

    const activate = (action: BulkAction) => {
      if (busy) return;
      if (action.confirm) {
        setPending({ action, confirm: action.confirm });
        return;
      }
      setActivating(true);
      action.onSelect();
    };

    const confirmPending = () => {
      if (!pending) return;
      const { action } = pending;
      setPending(null);
      setActivating(true);
      action.onSelect();
    };

    const handleKeyDown: KeyboardEventHandler<HTMLElement> = (event) => {
      onKeyDown?.(event);
      if (event.defaultPrevented) return;
      if (event.key !== "Escape") return;
      // Menus and dialogs portal their keydown through the React tree; let
      // them own the key instead of clearing the selection (§4.1).
      if (isOverlayEvent(event.target)) return;
      event.preventDefault();
      onClear();
    };

    const [primary, ...restActions] = actions;

    const menuItems: MenuItem[] = [];
    let separatorAdded = false;
    restActions.forEach((action) => {
      if (action.tone === "danger" && !separatorAdded) {
        menuItems.push({ type: "separator" });
        separatorAdded = true;
      }
      menuItems.push({
        label: action.label,
        icon: action.icon,
        destructive: action.tone === "danger",
        disabled: busy,
        onSelect: () => activate(action),
      });
    });

    return (
      <>
        <Card
          {...rest}
          ref={ref}
          padding="none"
          role="region"
          aria-label={labels.selectedRegion}
          aria-busy={busy || undefined}
          data-running={running || undefined}
          onKeyDown={handleKeyDown}
          className={cn(
            "ui-bulk-actions",
            sticky && "ui-bulk-actions--sticky",
            className
          )}
        >
          <div className="ui-bulk-actions__selection">
            <span
              className="ui-bulk-actions__count"
              aria-live="polite"
            >
              {labels.selected(selectedCount)}
            </span>
            <Button
              variant="link"
              disabled={running}
              onClick={() => onClear()}
            >
              {labels.clear}
            </Button>
          </div>

          {primary ? (
            <div className="ui-bulk-actions__actions">
              <Button
                variant={primary.tone === "danger" ? "danger" : "primary"}
                iconStart={primary.icon}
                loading={running}
                labels={{ loading: labels.running }}
                disabled={activating}
                onClick={() => activate(primary)}
              >
                {primary.label}
              </Button>
              {menuItems.length > 0 ? (
                <DropdownMenu
                  trigger={
                    <Button
                      variant="secondary"
                      disabled={busy}
                      iconEnd={<ChevronDownIcon />}
                    >
                      {labels.actionsMenu}
                    </Button>
                  }
                  items={menuItems}
                />
              ) : null}
            </div>
          ) : null}

          {result ? (
            <div className="ui-bulk-actions__results">
              <div role="status" aria-live="polite">
                <ul className="ui-bulk-actions__result-list">
                  <li className="ui-bulk-actions__result ui-bulk-actions__result--success">
                    {labels.success(result.success)}
                  </li>
                  <li className="ui-bulk-actions__result ui-bulk-actions__result--skipped">
                    {labels.skipped(result.skipped)}
                  </li>
                  <li className="ui-bulk-actions__result ui-bulk-actions__result--failed">
                    {labels.failed(result.failed)}
                  </li>
                </ul>
              </div>
              {result.details != null ? (
                <div className="ui-bulk-actions__details">
                  {result.details}
                </div>
              ) : null}
            </div>
          ) : null}
        </Card>

        <AlertDialog
          open={pending !== null}
          onOpenChange={(open) => {
            if (!open) setPending(null);
          }}
          title={pending?.confirm.title ?? ""}
          description={pending?.confirm.description ?? ""}
          labels={{
            confirm: pending?.confirm.confirm ?? "",
            cancel: pending?.confirm.cancel ?? "",
          }}
          onConfirm={confirmPending}
          tone={pending?.action.tone === "danger" ? "danger" : "default"}
        />
      </>
    );
  }
);

function ChevronDownIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M4 6L8 10L12 6"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}
