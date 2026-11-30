"use client";

import {
  forwardRef,
  useId,
  useState,
  type HTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import { Button } from "../../primitives/Button/Button";
import { Checkbox } from "../../primitives/Checkbox/Checkbox";
import { IconButton } from "../../primitives/IconButton/IconButton";
import { Input } from "../../primitives/Input/Input";
import { Popover } from "../../primitives/Popover/Popover";
import "./ColumnChooser.css";

/**
 * Column chooser pattern (`UI-45`, BR-04/BR-15, `D-359`). A `Popover` (never
 * a `Dialog`) with one `Checkbox` per column in declaration order.
 *
 * The component is fully controlled: it receives `visible` keys and emits
 * `onChange`; it never reads or writes `localStorage` — column memory stays in
 * `DataTable` (`columnStorageKey` + `UiStorage`). Pinned/locked columns cannot
 * be hidden, and the last visible column can never be unchecked (BR-04).
 * `Esc`/outside click close the popover and Radix returns focus to the trigger.
 */

export interface ColumnChooserColumn {
  key: string;
  label: string;
  /** Sticky column: cannot be hidden (BR-04). */
  pinned?: boolean | "left" | "right";
  /** `false` locks the column like a pinned one. */
  hideable?: boolean;
}

export interface ColumnChooserLabels {
  /** Trigger accessible name and dialog label. */
  title: string;
  reset: string;
  search: string;
  /** Explanation under the list when a column is locked. */
  pinnedHint: string;
}

export interface ColumnChooserProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange"> {
  columns: ColumnChooserColumn[];
  /** Visible column keys (controlled). */
  visible: string[];
  onChange: (keys: string[]) => void;
  /** Restores the caller's default set; the button is hidden when absent. */
  onReset?: () => void;
  /** Defaults to `columns.length > 10`. */
  searchable?: boolean;
  labels: ColumnChooserLabels;
}

function isLocked(column: ColumnChooserColumn): boolean {
  return (
    column.pinned === true ||
    column.pinned === "left" ||
    column.pinned === "right" ||
    column.hideable === false
  );
}

export const ColumnChooser = forwardRef<HTMLDivElement, ColumnChooserProps>(
  function ColumnChooser(
    {
      columns,
      visible,
      onChange,
      onReset,
      searchable,
      labels,
      className,
      ...rest
    },
    ref
  ) {
    const baseId = useId();
    const hintId = `${baseId}-hint`;
    const [query, setQuery] = useState("");

    const showSearch = searchable ?? columns.length > 10;
    const normalized = query.trim().toLowerCase();
    const filtered = normalized
      ? columns.filter((column) =>
          column.label.toLowerCase().includes(normalized)
        )
      : columns;

    const visibleCount = columns.filter((column) =>
      visible.includes(column.key)
    ).length;
    const hasLocked = columns.some(isLocked);

    const toggle = (column: ColumnChooserColumn, next: boolean) => {
      if (isLocked(column)) return;
      const visibleInOrder = columns
        .filter((item) => visible.includes(item.key))
        .map((item) => item.key);

      if (next) {
        if (visibleInOrder.includes(column.key)) return;
        const set = new Set(visibleInOrder);
        set.add(column.key);
        onChange(columns.filter((item) => set.has(item.key)).map((item) => item.key));
        return;
      }

      // Never allow hiding every column (BR-04).
      if (visibleInOrder.length <= 1) return;
      onChange(visibleInOrder.filter((key) => key !== column.key));
    };

    return (
      <div
        {...rest}
        ref={ref}
        className={cn("ui-column-chooser", className)}
      >
        <Popover
          aria-label={labels.title}
          trigger={
            <IconButton variant="ghost" aria-label={labels.title}>
              <ColumnsIcon />
            </IconButton>
          }
          onOpenChange={(open) => {
            if (!open) setQuery("");
          }}
        >
          <div className="ui-column-chooser__panel">
            {showSearch ? (
              <Input
                type="search"
                className="ui-column-chooser__search"
                aria-label={labels.search}
                placeholder={labels.search}
                value={query}
                onChange={(event) => setQuery(event.target.value)}
              />
            ) : null}

            <ul className="ui-column-chooser__list">
              {filtered.map((column, index) => {
                const checked = visible.includes(column.key);
                const locked = isLocked(column);
                const lastVisible = checked && visibleCount <= 1;
                const labelId = `${baseId}-column-${index}`;

                return (
                  <li key={column.key} className="ui-column-chooser__item">
                    <Checkbox
                      checked={checked}
                      disabled={locked || lastVisible}
                      aria-labelledby={labelId}
                      aria-describedby={locked ? hintId : undefined}
                      onCheckedChange={(next) => toggle(column, next === true)}
                    />
                    <span id={labelId} className="ui-column-chooser__label">
                      {column.label}
                    </span>
                    {locked ? (
                      <span className="ui-column-chooser__lock" aria-hidden="true">
                        <LockIcon />
                      </span>
                    ) : null}
                  </li>
                );
              })}
            </ul>

            {hasLocked ? (
              <p id={hintId} className="ui-column-chooser__hint">
                {labels.pinnedHint}
              </p>
            ) : null}

            {onReset ? (
              <div className="ui-column-chooser__footer">
                <Button variant="link" onClick={() => onReset()}>
                  {labels.reset}
                </Button>
              </div>
            ) : null}
          </div>
        </Popover>
      </div>
    );
  }
);

function ColumnsIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <rect
        x="2"
        y="2.5"
        width="3.5"
        height="11"
        rx="0.5"
        stroke="currentColor"
        strokeWidth="1.2"
      />
      <rect
        x="6.25"
        y="2.5"
        width="3.5"
        height="11"
        rx="0.5"
        stroke="currentColor"
        strokeWidth="1.2"
      />
      <rect
        x="10.5"
        y="2.5"
        width="3.5"
        height="11"
        rx="0.5"
        stroke="currentColor"
        strokeWidth="1.2"
      />
    </svg>
  );
}

function LockIcon() {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <rect
        x="3.5"
        y="7"
        width="9"
        height="6.5"
        rx="1"
        stroke="currentColor"
        strokeWidth="1.2"
      />
      <path
        d="M5.5 7V5.5a2.5 2.5 0 0 1 5 0V7"
        stroke="currentColor"
        strokeWidth="1.2"
        strokeLinecap="round"
      />
    </svg>
  );
}
