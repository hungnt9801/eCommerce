"use client";

import {
  createContext,
  forwardRef,
  useContext,
  type HTMLAttributes,
  type KeyboardEvent,
  type TableHTMLAttributes,
  type TdHTMLAttributes,
  type ThHTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import "./Table.css";

/**
 * Presentation-only semantic table (BR-30). It renders a real `<table>` — not
 * a `div role="grid"` — and never sorts, filters or selects rows itself:
 * `TableRow.selected` is display-only, controlled by the caller (sorting and
 * bulk select belong to `DataTable`, `WP-45`).
 */

interface TableContextValue {
  interactive: boolean;
}

const TableContext = createContext<TableContextValue>({ interactive: false });

/** Header and footer rows are never interactive, even on an interactive table. */
const STATIC_ROW_CONTEXT: TableContextValue = { interactive: false };

export const TableContainer = forwardRef<
  HTMLDivElement,
  HTMLAttributes<HTMLDivElement>
>(function TableContainer({ className, ...rest }, ref) {
  return (
    <div
      ref={ref}
      className={cn("ui-table-container", className)}
      {...rest}
    />
  );
});

export type TableDensity = "comfortable" | "compact";

export interface TableProps extends TableHTMLAttributes<HTMLTableElement> {
  /** Pins the header row while the container scrolls (`--z-sticky`). */
  stickyHeader?: boolean;
  /** Sets `data-density` on the table (compact only changes `--row-h`). */
  density?: TableDensity;
  /** Makes every row focusable and `Enter`-activatable by default. */
  interactive?: boolean;
}

export const Table = forwardRef<HTMLTableElement, TableProps>(function Table(
  { className, stickyHeader = false, density, interactive = false, ...rest },
  ref
) {
  return (
    <TableContext.Provider value={{ interactive }}>
      <table
        ref={ref}
        className={cn("ui-table", stickyHeader && "ui-table--sticky", className)}
        data-density={density}
        {...rest}
      />
    </TableContext.Provider>
  );
});

export const TableHeader = forwardRef<
  HTMLTableSectionElement,
  HTMLAttributes<HTMLTableSectionElement>
>(function TableHeader({ className, ...rest }, ref) {
  return (
    <TableContext.Provider value={STATIC_ROW_CONTEXT}>
      <thead ref={ref} className={cn("ui-table__head", className)} {...rest} />
    </TableContext.Provider>
  );
});

export const TableBody = forwardRef<
  HTMLTableSectionElement,
  HTMLAttributes<HTMLTableSectionElement>
>(function TableBody({ className, ...rest }, ref) {
  return (
    <tbody ref={ref} className={cn("ui-table__body", className)} {...rest} />
  );
});

export const TableFooter = forwardRef<
  HTMLTableSectionElement,
  HTMLAttributes<HTMLTableSectionElement>
>(function TableFooter({ className, ...rest }, ref) {
  return (
    <TableContext.Provider value={STATIC_ROW_CONTEXT}>
      <tfoot ref={ref} className={cn("ui-table__tfoot", className)} {...rest} />
    </TableContext.Provider>
  );
});

export interface TableRowProps extends HTMLAttributes<HTMLTableRowElement> {
  /**
   * Display-only selection flag from the caller: renders `aria-selected` plus
   * the `--primary-soft` row and theme-aware left rule. The table keeps no
   * state and never toggles this itself (BR-30).
   */
  selected?: boolean;
  /** Focusable row (`tabIndex=0`) whose `Enter` calls `onActivate`. */
  interactive?: boolean;
  /** Called when an interactive row is activated with `Enter`. */
  onActivate?: () => void;
}

export const TableRow = forwardRef<HTMLTableRowElement, TableRowProps>(
  function TableRow(
    {
      className,
      selected = false,
      interactive,
      onActivate,
      onClick,
      onKeyDown,
      tabIndex,
      ...rest
    },
    ref
  ) {
    const context = useContext(TableContext);
    const isInteractive = interactive ?? context.interactive;

    const handleKeyDown = (event: KeyboardEvent<HTMLTableRowElement>) => {
      onKeyDown?.(event);
      if (
        isInteractive &&
        event.key === "Enter" &&
        !event.defaultPrevented &&
        onActivate
      ) {
        event.preventDefault();
        onActivate();
      }
    };

    return (
      <tr
        ref={ref}
        className={cn(
          "ui-table__row",
          isInteractive && "ui-table__row--interactive",
          selected && "ui-table__row--selected",
          className
        )}
        aria-selected={selected ? true : undefined}
        tabIndex={isInteractive ? (tabIndex ?? 0) : tabIndex}
        onClick={onClick}
        onKeyDown={handleKeyDown}
        {...rest}
      />
    );
  }
);

export type TableSort = "asc" | "desc" | "none";

const ARIA_SORT: Record<TableSort, "ascending" | "descending" | "none"> = {
  asc: "ascending",
  desc: "descending",
  none: "none",
};

export interface TableHeadProps extends ThHTMLAttributes<HTMLTableCellElement> {
  /** Right-aligned, tabular figures (numbers, money, quantities). */
  numeric?: boolean;
  /**
   * Display-only sort indicator — renders `aria-sort` but never reorders the
   * rows (sorting is `DataTable`'s job, `WP-45`).
   */
  sort?: TableSort;
}

export const TableHead = forwardRef<HTMLTableCellElement, TableHeadProps>(
  function TableHead(
    { className, numeric = false, sort, scope = "col", ...rest },
    ref
  ) {
    return (
      <th
        ref={ref}
        scope={scope}
        className={cn(
          "ui-table__th",
          numeric && "ui-table__cell--numeric",
          className
        )}
        aria-sort={sort ? ARIA_SORT[sort] : undefined}
        {...rest}
      />
    );
  }
);

export interface TableCellProps extends TdHTMLAttributes<HTMLTableCellElement> {
  /** Right-aligned, tabular figures (numbers, money, quantities). */
  numeric?: boolean;
}

export const TableCell = forwardRef<HTMLTableCellElement, TableCellProps>(
  function TableCell({ className, numeric = false, ...rest }, ref) {
    return (
      <td
        ref={ref}
        className={cn(
          "ui-table__td",
          numeric && "ui-table__cell--numeric",
          className
        )}
        {...rest}
      />
    );
  }
);

export interface TableCaptionProps
  extends HTMLAttributes<HTMLTableCaptionElement> {
  /** Hides the caption visually while keeping it for assistive tech. */
  visuallyHidden?: boolean;
}

export const TableCaption = forwardRef<
  HTMLTableCaptionElement,
  TableCaptionProps
>(function TableCaption({ className, visuallyHidden = false, ...rest }, ref) {
  return (
    <caption
      ref={ref}
      className={cn(
        "ui-table__caption",
        visuallyHidden && "ui-table__caption--hidden",
        className
      )}
      {...rest}
    />
  );
});
