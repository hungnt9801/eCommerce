"use client";

import {
  forwardRef,
  useEffect,
  useId,
  useRef,
  useState,
  type ForwardedRef,
  type HTMLAttributes,
  type KeyboardEvent,
  type ReactElement,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { Button } from "../../primitives/Button/Button";
import { Card } from "../../primitives/Card/Card";
import { IconButton } from "../../primitives/IconButton/IconButton";
import { Input } from "../../primitives/Input/Input";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import {
  Table,
  TableBody,
  TableCaption,
  TableCell,
  TableContainer,
  TableFooter,
  TableHead,
  TableHeader,
  TableRow,
} from "../../primitives/Table/Table";
import "./EditableGrid.css";

/**
 * Editable grid / line items (`UI-45`, BR-17, A-04/A-05). A native `<table>`
 * (never `role="grid"`) whose editable cells are real `<input>` elements with
 * an accessible name. Values are plain strings end to end so `1,5` and `1.5`
 * both survive; formatting is opt-in through `formatCell` on blur.
 *
 * The pattern never computes business totals: `totals` is caller-supplied and
 * only rendered in `<tfoot>`. Keyboard: Tab/Shift+Tab follow DOM order, Enter
 * moves down the same column (creating a row on the last line when allowed),
 * Esc restores the cell, ArrowUp/Down move by row.
 */

export type EditableGridColumnType =
  | "text"
  | "number"
  | "money"
  | "quantity"
  | "custom";

export interface EditableGridColumn<Row> {
  key: string;
  header: ReactNode;
  /** Input kind. `custom` delegates the cell to `renderCell`. */
  type?: EditableGridColumnType;
  /** Right-aligned tabular figures (also inferred from numeric types). */
  numeric?: boolean;
  width?: number | string;
  /** Renders display text instead of an input for this column. */
  readOnly?: boolean;
  /** Optional display formatting applied on blur and in `readOnly` mode. */
  formatCell?: (value: string, row: Row) => string;
  /** Replaces the built-in input (type `custom`). */
  renderCell?: (row: Row, value: string) => ReactNode;
  /** Marks the cell invalid: `aria-invalid` plus `labels.cellInvalid`. */
  invalid?: (value: string, row: Row) => boolean;
}

export interface EditableGridLabels {
  /** Accessible `<caption>` (visually hidden). */
  caption: string;
  /** Header of the 1-based row-number column. */
  rowNumber: string;
  /** Accessible name of the row actions column (visually hidden). */
  actions: string;
  addRow: string;
  deleteRow: (rowNumber: number) => string;
  cell: (columnLabel: string, rowLabel: string) => string;
  cellInvalid: string;
  totalRow: string;
  minRowsHint: (minRows: number) => string;
  loading: string;
  error: string;
  retry: string;
}

export interface EditableGridProps<Row>
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange" | "children"> {
  rows: Row[];
  columns: EditableGridColumn<Row>[];
  labels: EditableGridLabels;
  /** Stable key per line; focus and React keys survive inserts/deletes. */
  lineKey: (row: Row) => string;
  /** Emits the raw string; the grid keeps no copy of the row values. */
  onChange?: (rowKey: string, columnKey: string, rawValue: string) => void;
  onAddRow?: () => void;
  onDeleteRow?: (rowKey: string) => void;
  /** Display name used in the cell's accessible label (default: row number). */
  rowLabel?: (row: Row, rowNumber: number) => string;
  /** Minimum rows; the delete control disables at this size. */
  minRows?: number;
  /**
   * Attributes spread onto **every** data `<tr>` (never the `<tfoot>` row).
   * `rowNumber` is 1-based and does not change when `showRowNumber` is off.
   * The row `key` always comes from `lineKey`; do not pass `key` here.
   */
  rowProps?: (
    row: Row,
    rowNumber: number
  ) => HTMLAttributes<HTMLTableRowElement> &
    Record<string, string | number | undefined>;
  /** Render the 1-based row-number column (default `true`). */
  showRowNumber?: boolean;
  /** Caller-computed totals keyed by column; only rendered, never calculated. */
  totals?: Record<string, ReactNode>;
  readOnly?: boolean;
  /** Enter on the last line adds a row (default true). */
  enterCreatesRow?: boolean;
  loading?: boolean;
  error?: ReactNode;
  onRetry?: () => void;
}

const NUMERIC_TYPES: EditableGridColumnType[] = ["number", "money", "quantity"];

function isNumericColumn<Row>(column: EditableGridColumn<Row>): boolean {
  if (column.numeric !== undefined) return column.numeric;
  return NUMERIC_TYPES.includes(column.type ?? "text");
}

function columnLabel<Row>(column: EditableGridColumn<Row>): string {
  return typeof column.header === "string" ? column.header : column.key;
}

function cellValue<Row>(row: Row, key: string): string {
  const raw = (row as Record<string, unknown>)[key];
  if (raw === null || raw === undefined) return "";
  return typeof raw === "string" ? raw : String(raw);
}

interface EditableCellProps<Row> {
  column: EditableGridColumn<Row>;
  row: Row;
  rowIndex: number;
  rowLabel: string;
  value: string;
  readOnly: boolean;
  labels: EditableGridLabels;
  errorId: string;
  inputRef: (element: HTMLInputElement | null) => void;
  onChange: (value: string) => void;
  onKeyDown: (event: KeyboardEvent<HTMLInputElement>) => void;
}

function EditableCell<Row>({
  column,
  row,
  rowIndex,
  rowLabel,
  value,
  readOnly,
  labels,
  errorId,
  inputRef,
  onChange,
  onKeyDown,
}: EditableCellProps<Row>) {
  const [draft, setDraft] = useState(value);
  const [focused, setFocused] = useState(false);
  const original = useRef(value);

  // Follow external updates while the cell is not being edited.
  useEffect(() => {
    if (!focused) setDraft(value);
  }, [value, focused]);

  const cellReadOnly = readOnly || column.readOnly === true;

  if (cellReadOnly) {
    return (
      <span className="ui-editable-grid__readonly">
        {column.formatCell ? column.formatCell(value, row) : value}
      </span>
    );
  }

  if (column.renderCell) {
    return <>{column.renderCell(row, value)}</>;
  }

  const numeric = isNumericColumn(column);
  const invalid = column.invalid?.(draft, row) ?? false;

  return (
    <>
      <Input
        ref={inputRef}
        className={cn(
          "ui-editable-grid__input",
          numeric && "ui-editable-grid__input--numeric"
        )}
        value={draft}
        inputMode={numeric ? "decimal" : undefined}
        invalid={invalid}
        aria-label={labels.cell(columnLabel(column), rowLabel)}
        aria-describedby={invalid ? errorId : undefined}
        onChange={(event) => {
          setDraft(event.target.value);
          onChange(event.target.value);
        }}
        onFocus={() => {
          setFocused(true);
          original.current = draft;
        }}
        onBlur={() => {
          setFocused(false);
          const formatted = column.formatCell
            ? column.formatCell(draft, row)
            : draft;
          if (formatted !== draft) {
            setDraft(formatted);
            onChange(formatted);
          }
        }}
        onKeyDown={(event) => {
          if (event.key === "Escape") {
            event.preventDefault();
            event.stopPropagation();
            setDraft(original.current);
            onChange(original.current);
            return;
          }
          onKeyDown(event);
        }}
        data-editable-cell="true"
        data-row-index={rowIndex}
      />
      {invalid ? (
        <span id={errorId} className="ui-editable-grid__cell-error">
          {labels.cellInvalid}
        </span>
      ) : null}
    </>
  );
}

export type EditableGridComponent = <Row>(
  props: EditableGridProps<Row> & { ref?: ForwardedRef<HTMLDivElement> }
) => ReactElement;

const EditableGridBase = forwardRef<HTMLDivElement, EditableGridProps<unknown>>(
  function EditableGridBase(props, ref) {
    return <EditableGridInner {...props} forwardedRef={ref} />;
  }
);

export const EditableGrid = EditableGridBase as unknown as EditableGridComponent;

interface EditableGridInnerProps<Row> extends EditableGridProps<Row> {
  forwardedRef: ForwardedRef<HTMLDivElement>;
}

function EditableGridInner<Row>({
  rows,
  columns,
  labels,
  lineKey,
  onChange,
  onAddRow,
  onDeleteRow,
  rowLabel,
  minRows = 1,
  rowProps,
  showRowNumber = true,
  totals,
  readOnly = false,
  enterCreatesRow = true,
  loading = false,
  error,
  onRetry,
  forwardedRef,
  className,
  ...rest
}: EditableGridInnerProps<Row>) {
  const gridId = useId();
  const tableRef = useRef<HTMLTableElement | null>(null);
  const cellRefs = useRef(new Map<string, HTMLInputElement>());
  const pendingLastRow = useRef(false);

  const focusCell = (rowIndex: number, columnKey: string) => {
    const input = cellRefs.current.get(`${rowIndex}:${columnKey}`);
    input?.focus();
    input?.select();
  };

  // After `onAddRow` places a new line, focus its first editable input.
  useEffect(() => {
    if (!pendingLastRow.current) return;
    pendingLastRow.current = false;
    const table = tableRef.current;
    if (!table) return;
    const body = table.tBodies[table.tBodies.length - 1];
    if (!body) return;
    const lastRow = body.rows[body.rows.length - 1];
    lastRow
      ?.querySelector<HTMLInputElement>("input[data-editable-cell]")
      ?.focus();
  }, [rows.length]);

  const handleCellKeyDown = (
    event: KeyboardEvent<HTMLInputElement>,
    rowIndex: number,
    columnKey: string
  ) => {
    if (event.key === "Enter") {
      event.preventDefault();
      if (rowIndex + 1 < rows.length) {
        focusCell(rowIndex + 1, columnKey);
        return;
      }
      if (enterCreatesRow && onAddRow) {
        pendingLastRow.current = true;
        onAddRow();
      }
      return;
    }
    if (event.key === "ArrowDown") {
      event.preventDefault();
      if (rowIndex + 1 < rows.length) focusCell(rowIndex + 1, columnKey);
      return;
    }
    if (event.key === "ArrowUp") {
      event.preventDefault();
      if (rowIndex > 0) focusCell(rowIndex - 1, columnKey);
    }
    // Tab/Shift+Tab keep the browser's DOM-order traversal.
  };

  const showActions = onDeleteRow !== undefined && !readOnly;
  const totalColumns =
    (showRowNumber ? 1 : 0) + columns.length + (showActions ? 1 : 0);
  const showFooterRow = totals !== undefined && rows.length > 0;

  return (
    <Card
      ref={forwardedRef}
      padding="none"
      className={cn("ui-editable-grid", className)}
      {...rest}
    >
      {loading ? (
        <TableContainer className="ui-editable-grid__scroll" aria-busy="true">
          <div className="ui-editable-grid__status" role="status">
            {labels.loading}
          </div>
          <Table aria-hidden="true" className="ui-editable-grid__table">
            <TableBody>
              {Array.from({ length: 3 }, (_, rowIndex) => (
                <TableRow key={rowIndex}>
                  {Array.from({ length: totalColumns }, (_, cellIndex) => (
                    <TableCell key={cellIndex}>
                      <Skeleton height={12} />
                    </TableCell>
                  ))}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : error !== undefined ? (
        <div className="ui-editable-grid__error" role="alert">
          <p className="ui-editable-grid__error-text">{labels.error}</p>
          {typeof error === "string" ? (
            <p className="ui-editable-grid__error-code">{error}</p>
          ) : (
            error
          )}
          {onRetry ? (
            <Button
              type="button"
              size="sm"
              variant="secondary"
              onClick={onRetry}
            >
              {labels.retry}
            </Button>
          ) : null}
        </div>
      ) : (
        <>
          <TableContainer className="ui-editable-grid__scroll">
            <Table ref={tableRef} className="ui-editable-grid__table">
              <TableCaption visuallyHidden>{labels.caption}</TableCaption>
              <TableHeader>
                <TableRow>
                  {showRowNumber ? (
                    <TableHead className="ui-editable-grid__index-head">
                      {labels.rowNumber}
                    </TableHead>
                  ) : null}
                  {columns.map((column) => (
                    <TableHead
                      key={column.key}
                      numeric={isNumericColumn(column)}
                      style={{ width: column.width }}
                    >
                      {column.header}
                    </TableHead>
                  ))}
                  {showActions ? (
                    <TableHead className="ui-editable-grid__actions-head">
                      <span className="ui-editable-grid__sr">
                        {labels.actions}
                      </span>
                    </TableHead>
                  ) : null}
                </TableRow>
              </TableHeader>
              <TableBody>
                {rows.map((row, rowIndex) => {
                  const rowKey = lineKey(row);
                  const rowNumber = rowIndex + 1;
                  const name = rowLabel?.(row, rowNumber) ?? String(rowNumber);
                  const rowAttrs: HTMLAttributes<HTMLTableRowElement> &
                    Record<string, string | number | undefined> =
                    rowProps?.(row, rowNumber) ?? {};
                  const { className: rowClassName, ...rowRest } = rowAttrs;
                  return (
                    <TableRow
                      {...rowRest}
                      key={rowKey}
                      className={cn(
                        "ui-editable-grid__row",
                        rowClassName
                      )}
                    >
                      {showRowNumber ? (
                        <TableCell className="ui-editable-grid__index">
                          {rowNumber}
                        </TableCell>
                      ) : null}
                      {columns.map((column) => {
                        const numeric = isNumericColumn(column);
                        const errorId = `${gridId}-${rowIndex}-${column.key}-error`;
                        return (
                          <TableCell
                            key={column.key}
                            numeric={numeric}
                            className={cn(
                              "ui-editable-grid__cell",
                              numeric && "ui-editable-grid__cell--numeric"
                            )}
                            style={{ width: column.width }}
                          >
                            <EditableCell
                              column={column}
                              row={row}
                              rowIndex={rowIndex}
                              rowLabel={name}
                              value={cellValue(row, column.key)}
                              readOnly={readOnly}
                              labels={labels}
                              errorId={errorId}
                              inputRef={(element) => {
                                const id = `${rowIndex}:${column.key}`;
                                if (element) cellRefs.current.set(id, element);
                                else cellRefs.current.delete(id);
                              }}
                              onChange={(value) =>
                                onChange?.(rowKey, column.key, value)
                              }
                              onKeyDown={(event) =>
                                handleCellKeyDown(
                                  event,
                                  rowIndex,
                                  column.key
                                )
                              }
                            />
                          </TableCell>
                        );
                      })}
                      {showActions ? (
                        <TableCell className="ui-editable-grid__actions">
                          <IconButton
                            size="sm"
                            variant="ghost"
                            aria-label={labels.deleteRow(rowIndex + 1)}
                            title={
                              rows.length <= minRows
                                ? labels.minRowsHint(minRows)
                                : undefined
                            }
                            disabled={rows.length <= minRows}
                            onClick={() => onDeleteRow?.(rowKey)}
                          >
                            <svg
                              width="16"
                              height="16"
                              viewBox="0 0 16 16"
                              fill="none"
                              aria-hidden="true"
                              focusable="false"
                            >
                              <path
                                d="M4 4h8M6.5 4V3h3v1M5.5 4l.4 8h4.2l.4-8"
                                stroke="currentColor"
                                strokeWidth="1.4"
                                strokeLinecap="round"
                                strokeLinejoin="round"
                              />
                            </svg>
                          </IconButton>
                        </TableCell>
                      ) : null}
                    </TableRow>
                  );
                })}
              </TableBody>
              {showFooterRow ? (
                <TableFooter>
                  <TableRow>
                    {showRowNumber ? (
                      <TableCell className="ui-editable-grid__index">
                        {labels.totalRow}
                      </TableCell>
                    ) : null}
                    {columns.map((column) => (
                      <TableCell
                        key={column.key}
                        numeric={isNumericColumn(column)}
                        className={cn(
                          "ui-editable-grid__cell",
                          isNumericColumn(column) &&
                            "ui-editable-grid__cell--numeric"
                        )}
                      >
                        {totals?.[column.key] ?? null}
                      </TableCell>
                    ))}
                    {showActions ? (
                      <TableCell className="ui-editable-grid__actions" />
                    ) : null}
                  </TableRow>
                </TableFooter>
              ) : null}
            </Table>
          </TableContainer>
          {!readOnly && onAddRow ? (
            <div className="ui-editable-grid__footer">
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={onAddRow}
              >
                {labels.addRow}
              </Button>
            </div>
          ) : null}
        </>
      )}
    </Card>
  );
}
