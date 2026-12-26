"use client";

import {
  forwardRef,
  lazy,
  Suspense,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ForwardedRef,
  type HTMLAttributes,
  type ReactElement,
  type ReactNode,
} from "react";
import {
  tableFeatures,
  useTable,
  type ColumnDef as TanStackColumnDef,
  type RowData,
} from "@tanstack/react-table";

import { cn } from "../../lib/cn";
import { int } from "../../lib/format";
import { resolveDefaultStorage, type UiStorage } from "../../lib/storage";
import {
  ColumnChooser,
  type ColumnChooserColumn,
  type ColumnChooserLabels,
} from "../ColumnChooser/ColumnChooser";
import { Button } from "../../primitives/Button/Button";
import { Checkbox } from "../../primitives/Checkbox/Checkbox";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import { Card } from "../../primitives/Card/Card";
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
import "./DataTable.css";

/**
 * Data table pattern (`UI-45`, `D-359`). Controlled: sort, selection, page,
 * column visibility and filters live in the app (URL/`TableState`); the table
 * only renders, announces state and emits callbacks (BR-33). It has no router,
 * URL or API-client imports of its own.
 *
 * Virtualisation lives in `DataTableVirtual.tsx` and is loaded with `import()`
 * only when the row count crosses the threshold, so a 20-row list never ships
 * the virtualisation chunk (BR-29, `D-359` ①).
 */

const DataTableVirtualBody = lazy(() => import("./DataTableVirtual"));

const TABLE_FEATURES = tableFeatures({});

/** `--row-h` is 52 / 40; the virtualizer needs the pixel value (BR-08). */
const ROW_HEIGHT = { comfortable: 52, compact: 40 } as const;
const DEFAULT_VIRTUAL_THRESHOLD = 200;
const DEFAULT_VIRTUAL_OVERSCAN = 6;
/** Fallback offset for pinned columns that declare a non-numeric width (BR-05). */
const PIN_FALLBACK_WIDTH = 160;

export interface DataTableSort {
  key: string;
  direction: "asc" | "desc";
}

export type DataTableSelection = Set<string> | "allMatching";

export type DataTableDensity = "comfortable" | "compact";

export type DataTableSummary<Row> =
  | "sum"
  | "count"
  | ((rows: Row[]) => ReactNode);

export interface DataTableColumn<Row> {
  key: string;
  header: ReactNode;
  cell: (row: Row) => ReactNode;
  /** Renders a sort button and `aria-sort` when active (BR-02). */
  sortable?: boolean;
  /** Right-aligned tabular figures. */
  numeric?: boolean;
  width?: number | string;
  /** Sticky column: at most 2 left + 1 right are honoured (BR-05). */
  pinned?: "left" | "right";
  /** `false` keeps the column visible in the chooser. */
  hideable?: boolean;
  defaultHidden?: boolean;
  /** Raw value for the export button (BR-20). */
  csvValue?: (row: Row) => string;
  /** Row summary override; falls back to the `summary` prop (BR-06). */
  summary?: DataTableSummary<Row>;
  /** Renders this cell as `<th scope="row">`. */
  rowHeader?: boolean;
}

export interface DataTableLabels {
  caption: string;
  loading: string;
  empty: string;
  emptyFiltered: string;
  error: string;
  retry: string;
  selectRow: (rowName: string) => string;
  selectAllPage: string;
  selectAllMatching: (total: number) => string;
  clearSelection: string;
  sortAsc: (column: string) => string;
  sortDesc: (column: string) => string;
  sortNone: (column: string) => string;
  groupCount: (count: number) => string;
  totalRow: string;
  clearFilters: string;
}

export interface DataTableGroup {
  /** Stable group key (merged when repeated). */
  key: string;
  /** Group header content (for example a date or a status). */
  label: ReactNode;
}

export interface DataTableVirtualOptions {
  /** Row count at which virtualisation turns on (default 200). */
  threshold?: number;
  overscan?: number;
}

/** Renders the built-in `ColumnChooser` trigger in the table toolbar (BR-04). */
export interface DataTableColumnChooserOptions {
  labels: ColumnChooserLabels;
  /** Defaults to `columns.length > 10` in `ColumnChooser`. */
  searchable?: boolean;
}

export interface DataTableProps<Row>
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  rows: Row[];
  columns: DataTableColumn<Row>[];
  /** Required stable key for selection across pages (BR-03). */
  rowKey: (row: Row) => string;
  labels: DataTableLabels;
  sort?: DataTableSort | null;
  onSortChange?: (sort: DataTableSort | null) => void;
  selectable?: boolean;
  selection?: DataTableSelection;
  onSelectionChange?: (selection: Set<string> | "allMatching") => void;
  /** Off by default (`D-359` ⑨). */
  allowSelectAllMatching?: boolean;
  /** Enables the "select all matching" hint when the page is fully selected. */
  totalCount?: number;
  /** Clears a `"allMatching"` selection when it turns on. */
  onClearSelection?: () => void;
  /**
   * Signature of the active tab + filters (`tab + JSON(filters)`). When it
   * changes the pattern clears the selection (BR-03, `01` §13.2).
   */
  selectionResetKey?: string | number;
  visibleColumns?: string[];
  /**
   * Emitted whenever the column set changes through the built-in
   * `ColumnChooser` (BR-04). In controlled mode the caller must apply the new
   * keys to `visibleColumns`; the pattern never overwrites caller state.
   */
  onVisibleColumnsChange?: (keys: string[]) => void;
  /**
   * Enables column memory (BR-04). Uncontrolled: the pattern restores on mount
   * and persists every toggle. Controlled (`visibleColumns` + this key): the
   * pattern persists the accepted set once the caller applies it, but never
   * reads storage itself.
   */
  columnStorageKey?: string;
  storage?: UiStorage;
  /** Renders the `ColumnChooser` trigger inside the toolbar. */
  columnChooser?: DataTableColumnChooserOptions;
  density?: DataTableDensity;
  virtual?: boolean | DataTableVirtualOptions;
  /**
   * `list` (default) keeps one `<tbody>`. `grouped` renders one `<tbody>` per
   * group and needs `groupBy` (BR-16). Additive: the default keeps every
   * existing prop behaving exactly as before.
   */
  mode?: "list" | "grouped";
  /** Required in `grouped` mode; rows sharing a key form one group. */
  groupBy?: (row: Row) => DataTableGroup;
  /** Optional display order for group keys; unknown keys keep first-seen order. */
  groupOrder?: string[];
  summary?: Record<string, DataTableSummary<Row>>;
  stickyHeader?: boolean;
  rowHeaderKey?: string;
  loading?: boolean;
  error?: ReactNode;
  onRetry?: () => void;
  emptyVariant?: "empty" | "emptyFiltered";
  emptyAction?: ReactNode;
  onClearFilters?: () => void;
  onRowActivate?: (row: Row) => void;
  toolbar?: ReactNode;
  footer?: ReactNode;
  caption?: string;
  /**
   * Bounds the scroll container (`.ui-datatable__scroll`). `number` means px,
   * a string is used verbatim (`"70vh"`). When set, the container also gets
   * `overflow-y: auto` and `tabIndex={0}` so a virtualised list scrolls inside
   * the window and the scroll region is keyboard-focusable (WCAG 2.1.1,
   * `D-360` ①). Undefined keeps the existing behaviour exactly (no style, no
   * tabIndex); the default is never set by the pattern.
   */
  maxHeight?: number | string;
}

function columnName<Row>(column: DataTableColumn<Row>): string {
  return typeof column.header === "string" ? column.header : column.key;
}

function defaultVisibleKeys<Row>(columns: DataTableColumn<Row>[]): string[] {
  const keys = columns
    .filter((column) => !column.defaultHidden)
    .map((column) => column.key);
  return keys.length > 0 ? keys : columns.slice(0, 1).map((column) => column.key);
}

function normalizeVisibleKeys<Row>(
  columns: DataTableColumn<Row>[],
  stored: unknown
): string[] | null {
  if (!Array.isArray(stored)) return null;
  if (!stored.every((key) => typeof key === "string")) return null;
  const allowed = new Set(columns.map((column) => column.key));
  const kept = new Set(stored.filter((key) => allowed.has(key)));
  // Pinned and non-hideable columns always stay visible; unknown keys dropped.
  const result = columns
    .filter(
      (column) =>
        column.pinned !== undefined ||
        column.hideable === false ||
        kept.has(column.key)
    )
    .map((column) => column.key);
  return result.length > 0 ? result : defaultVisibleKeys(columns);
}

/** Default set restored by the chooser's "reset" action (BR-04). */
function resetVisibleKeys<Row>(columns: DataTableColumn<Row>[]): string[] {
  return (
    normalizeVisibleKeys(columns, defaultVisibleKeys(columns)) ??
    defaultVisibleKeys(columns)
  );
}

function chooserColumns<Row>(
  columns: DataTableColumn<Row>[]
): ColumnChooserColumn[] {
  return columns.map((column) => ({
    key: column.key,
    label: columnName(column),
    pinned: column.pinned,
    hideable: column.hideable,
  }));
}

function persistVisibleKeys(
  store: UiStorage | null,
  key: string,
  keys: string[]
): void {
  if (!store) return;
  try {
    store.setItem(key, JSON.stringify(keys));
  } catch {
    // Storage full / private mode: keep the chosen columns for this session.
  }
}

function summaryValue<Row>(
  definition: DataTableSummary<Row>,
  columnKey: string,
  rows: Row[]
): ReactNode {
  if (typeof definition === "function") return definition(rows);
  if (definition === "count") return int(rows.length);
  let total = 0;
  for (const row of rows) {
    const value = (row as Record<string, unknown>)[columnKey];
    if (typeof value === "number" && Number.isFinite(value)) total += value;
  }
  return int(total);
}

interface PinnedInfo {
  side: "left" | "right";
  offset: number;
}

interface BuiltGroup {
  key: string;
  label: ReactNode;
  /** Indices into the ordered table row model (sort order is preserved). */
  indexes: number[];
}

/** Applies the caller's `groupOrder`; keys not listed keep first-seen order. */
function orderGroups(groups: BuiltGroup[], order?: string[]): BuiltGroup[] {
  if (!order || order.length === 0) return groups;
  const rank = new Map<string, number>();
  order.forEach((key, index) => rank.set(key, index));
  return [...groups].sort((a, b) => {
    const rankA = rank.get(a.key);
    const rankB = rank.get(b.key);
    if (rankA === undefined && rankB === undefined) return 0;
    if (rankA === undefined) return 1;
    if (rankB === undefined) return -1;
    return rankA - rankB;
  });
}

function buildGroups<Row>(
  rows: Row[],
  groupBy: (row: Row) => DataTableGroup,
  groupOrder?: string[]
): BuiltGroup[] {
  const byKey = new Map<string, BuiltGroup>();
  const groups: BuiltGroup[] = [];
  for (let index = 0; index < rows.length; index += 1) {
    const info = groupBy(rows[index]);
    let group = byKey.get(info.key);
    if (!group) {
      group = { key: info.key, label: info.label, indexes: [] };
      byKey.set(info.key, group);
      groups.push(group);
    }
    group.indexes.push(index);
  }
  return orderGroups(groups, groupOrder);
}

function computePins<Row>(
  columns: DataTableColumn<Row>[]
): Map<string, PinnedInfo> {
  const pins = new Map<string, PinnedInfo>();
  let leftCount = 0;
  let leftOffset = 0;
  for (const column of columns) {
    if (column.pinned !== "left") continue;
    if (leftCount >= 2) continue;
    pins.set(column.key, { side: "left", offset: leftOffset });
    leftOffset +=
      typeof column.width === "number" ? column.width : PIN_FALLBACK_WIDTH;
    leftCount += 1;
  }
  let rightCount = 0;
  let rightOffset = 0;
  for (let index = columns.length - 1; index >= 0; index -= 1) {
    const column = columns[index];
    if (column.pinned !== "right") continue;
    if (rightCount >= 1) continue;
    pins.set(column.key, { side: "right", offset: rightOffset });
    rightOffset +=
      typeof column.width === "number" ? column.width : PIN_FALLBACK_WIDTH;
    rightCount += 1;
  }
  return pins;
}

function pinStyle(info: PinnedInfo | undefined) {
  if (!info) return undefined;
  return info.side === "left"
    ? { left: info.offset }
    : { right: info.offset };
}

function pinClassName(info: PinnedInfo | undefined): string | undefined {
  if (!info) return undefined;
  return info.side === "left"
    ? "ui-datatable__pin-left"
    : "ui-datatable__pin-right";
}

export type DataTableComponent = <Row>(
  props: DataTableProps<Row> & { ref?: ForwardedRef<HTMLDivElement> }
) => ReactElement;

const DataTableBase = forwardRef<HTMLDivElement, DataTableProps<unknown>>(
  function DataTableBase(props, ref) {
    return <DataTableInner {...props} forwardedRef={ref} />;
  }
);

export const DataTable = DataTableBase as unknown as DataTableComponent;

interface DataTableInnerProps<Row> extends DataTableProps<Row> {
  forwardedRef: ForwardedRef<HTMLDivElement>;
}

function DataTableInner<Row>({
  rows,
  columns,
  rowKey,
  labels,
  sort = null,
  onSortChange,
  selectable = false,
  selection,
  onSelectionChange,
  allowSelectAllMatching = false,
  totalCount,
  onClearSelection,
  selectionResetKey,
  visibleColumns,
  onVisibleColumnsChange,
  columnStorageKey,
  storage,
  columnChooser,
  density = "comfortable",
  virtual = { threshold: DEFAULT_VIRTUAL_THRESHOLD, overscan: DEFAULT_VIRTUAL_OVERSCAN },
  mode = "list",
  groupBy,
  groupOrder,
  summary,
  stickyHeader = false,
  rowHeaderKey,
  loading = false,
  error,
  onRetry,
  emptyVariant = "empty",
  emptyAction,
  onClearFilters,
  onRowActivate,
  toolbar,
  footer,
  caption,
  maxHeight,
  forwardedRef,
  className,
  ...rest
}: DataTableInnerProps<Row>) {
  const scrollRef = useRef<HTMLDivElement | null>(null);
  const columnsRef = useRef(columns);
  columnsRef.current = columns;

  const controlledVisibility = visibleColumns !== undefined;
  const [internalVisible, setInternalVisible] = useState<string[]>(() =>
    defaultVisibleKeys(columns)
  );

  const columnsSignature = columns
    .map(
      (column) =>
        `${column.key}:${column.pinned ?? ""}:${column.hideable === false ? 0 : 1}`
    )
    .join("|");

  // Uncontrolled only: restore the remembered set on mount, drop unknown keys,
  // never allow an empty set (BR-04). Controlled callers restore their own
  // state, so the pattern must not read storage behind their back.
  useEffect(() => {
    if (controlledVisibility || !columnStorageKey) return;
    const store = storage ?? resolveDefaultStorage();
    if (!store) return;
    let raw: string | null = null;
    try {
      raw = store.getItem(columnStorageKey);
    } catch {
      return;
    }
    if (raw === null) return;
    let parsed: unknown;
    try {
      parsed = JSON.parse(raw);
    } catch {
      return;
    }
    const currentColumns = columnsRef.current;
    const normalized = normalizeVisibleKeys(currentColumns, parsed);
    if (!normalized) return;
    setInternalVisible(normalized);
    persistVisibleKeys(store, columnStorageKey, normalized);
    // `columnsSignature` stands in for the array so an inline `columns` literal
    // does not re-run the effect (and re-write storage) on every render.
  }, [controlledVisibility, columnStorageKey, storage, columnsSignature]);

  // Controlled + `columnStorageKey`: persist the set the caller accepted. We
  // skip the first render so a caller that seeds state from storage is not
  // overwritten by the default set before it restores (BR-04).
  const visibleSignature = visibleColumns?.join("|") ?? null;
  const lastControlledSignature = useRef<string | null>(null);
  useEffect(() => {
    if (!controlledVisibility || !columnStorageKey) return;
    if (visibleSignature === null) return;
    if (lastControlledSignature.current === null) {
      lastControlledSignature.current = visibleSignature;
      return;
    }
    if (lastControlledSignature.current === visibleSignature) return;
    lastControlledSignature.current = visibleSignature;
    const store = storage ?? resolveDefaultStorage();
    if (!store) return;
    const normalized = normalizeVisibleKeys(columnsRef.current, visibleColumns);
    if (!normalized) return;
    persistVisibleKeys(store, columnStorageKey, normalized);
  }, [
    controlledVisibility,
    columnStorageKey,
    storage,
    visibleSignature,
    visibleColumns,
  ]);

  const effectiveVisible = controlledVisibility
    ? visibleColumns
    : internalVisible;

  // Single funnel for every column-visibility change (BR-04): the built-in
  // chooser and callers both end up here. Controlled mode only emits; the
  // caller's `visibleColumns` stays the source of truth.
  const emitVisibleColumns = (next: string[]) => {
    const normalized =
      normalizeVisibleKeys(columnsRef.current, next) ??
      defaultVisibleKeys(columnsRef.current);
    if (!controlledVisibility) {
      setInternalVisible(normalized);
      if (columnStorageKey) {
        persistVisibleKeys(
          storage ?? resolveDefaultStorage(),
          columnStorageKey,
          normalized
        );
      }
    }
    onVisibleColumnsChange?.(normalized);
  };
  const visibleSet = new Set(effectiveVisible);
  let visibleColumnDefs = columns.filter((column) => visibleSet.has(column.key));
  if (visibleColumnDefs.length === 0) {
    visibleColumnDefs = columns.slice(0, 1);
  }

  const pinned = useMemo(
    () => computePins(visibleColumnDefs),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [columnsSignature, effectiveVisible.join("|")]
  );

  const tanstackColumns = useMemo<
    Array<TanStackColumnDef<typeof TABLE_FEATURES, RowData>>
  >(
    () =>
      visibleColumnDefs.map((column) => ({
        id: column.key,
        header: () => column.header,
        cell: (context) => column.cell(context.row.original as Row),
      })),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [columnsSignature, effectiveVisible.join("|")]
  );

  const table = useTable({
    features: TABLE_FEATURES,
    columns: tanstackColumns,
    data: rows as RowData[],
    getRowId: (row) => rowKey(row as Row),
  });

  const tableRows = table.getRowModel().rows;
  const rowOriginals = tableRows.map((row) => row.original as Row);
  const rowIds = tableRows.map((row) => row.id);

  // Grouped mode (BR-16): one `<tbody>` per group. Rows keep the caller's
  // order, so sorting stays intra-group. Virtualisation is disabled: the
  // grouped body is not a single indexable row list.
  const groups =
    mode === "grouped" && groupBy
      ? buildGroups(rowOriginals, groupBy, groupOrder)
      : [];
  const isGrouped = mode === "grouped" && groupBy !== undefined;
  const [collapsedGroups, setCollapsedGroups] = useState<Set<string>>(
    () => new Set<string>()
  );
  const toggleGroup = (groupKey: string) => {
    setCollapsedGroups((previous) => {
      const next = new Set(previous);
      if (next.has(groupKey)) next.delete(groupKey);
      else next.add(groupKey);
      return next;
    });
  };

  const selectedSet =
    selection instanceof Set ? selection : new Set<string>();
  const allMatching = selection === "allMatching";
  const pageKeys = rowIds;
  const selectedOnPage = allMatching
    ? pageKeys.length
    : pageKeys.filter((key) => selectedSet.has(key)).length;
  const headerChecked: boolean | "indeterminate" = allMatching
    ? true
    : pageKeys.length > 0 && selectedOnPage === pageKeys.length
      ? true
      : selectedOnPage > 0
        ? "indeterminate"
        : false;

  const emitSelection = (next: Set<string> | "allMatching") => {
    onSelectionChange?.(next);
  };

  const toggleAllOnPage = (checked: boolean | "indeterminate") => {
    if (checked === true || checked === "indeterminate") {
      emitSelection(new Set(pageKeys));
      return;
    }
    emitSelection(new Set<string>());
  };

  const toggleRow = (key: string) => {
    const next = allMatching
      ? new Set<string>(pageKeys)
      : new Set<string>(selectedSet);
    if (next.has(key)) next.delete(key);
    else next.add(key);
    emitSelection(next);
  };

  const resetSignatureRef = useRef(selectionResetKey);
  useEffect(() => {
    if (resetSignatureRef.current === selectionResetKey) return;
    resetSignatureRef.current = selectionResetKey;
    onSelectionChange?.(new Set<string>());
  }, [selectionResetKey, onSelectionChange]);

  const virtualEnabled =
    virtual === false
      ? false
      : virtual === true
        ? true
        : rows.length >=
          (virtual?.threshold ?? DEFAULT_VIRTUAL_THRESHOLD);
  const isVirtual =
    !isGrouped &&
    virtualEnabled &&
    !loading &&
    error === undefined &&
    rows.length > 0;
  const overscan =
    typeof virtual === "object"
      ? (virtual.overscan ?? DEFAULT_VIRTUAL_OVERSCAN)
      : DEFAULT_VIRTUAL_OVERSCAN;
  const rowHeight = ROW_HEIGHT[density];

  const columnCount = visibleColumnDefs.length + (selectable ? 1 : 0);
  const showTable = !loading && error === undefined;
  const showSummary =
    showTable &&
    rows.length > 0 &&
    visibleColumnDefs.some(
      (column) => column.summary !== undefined || summary?.[column.key]
    );

  const rowLabel = (row: Row): string => {
    const headerColumn = visibleColumnDefs.find(
      (column) => column.rowHeader || column.key === rowHeaderKey
    );
    if (headerColumn) {
      const content = headerColumn.cell(row);
      if (typeof content === "string" || typeof content === "number") {
        return String(content);
      }
    }
    return rowKey(row);
  };

  const sortDirection = (key: string): "asc" | "desc" | null =>
    sort?.key === key ? sort.direction : null;

  const nextSort = (key: string): DataTableSort | null => {
    const direction = sortDirection(key);
    if (direction === "asc") return { key, direction: "desc" };
    if (direction === "desc") return null;
    return { key, direction: "asc" };
  };

  const changeSort = (key: string) => {
    onSortChange?.(nextSort(key));
  };

  const renderRow = (rowIndex: number): ReactNode => {
    const row = rowOriginals[rowIndex];
    const key = rowIds[rowIndex];
    if (row === undefined || key === undefined) return null;
    const selected = allMatching || selectedSet.has(key);
    return (
      <TableRow
        key={key}
        selected={selected}
        interactive={onRowActivate !== undefined}
        onActivate={
          onRowActivate ? () => onRowActivate(row) : undefined
        }
        onClick={
          onRowActivate
            ? (event) => {
                const target = event.target;
                if (
                  target instanceof HTMLElement &&
                  target.closest(".ui-datatable__select-cell")
                ) {
                  return;
                }
                onRowActivate(row);
              }
            : undefined
        }
        aria-rowindex={isVirtual ? rowIndex + 2 : undefined}
        className="ui-datatable__row"
      >
        {selectable ? (
          <TableCell className="ui-datatable__select-cell">
            <Checkbox
              checked={selected}
              formControl={false}
              onCheckedChange={() => toggleRow(key)}
              aria-label={labels.selectRow(rowLabel(row))}
            />
          </TableCell>
        ) : null}
        {visibleColumnDefs.map((column) => {
          const pin = pinned.get(column.key);
          const content = column.cell(row);
          const style = {
            width: column.width,
            ...pinStyle(pin),
          };
          if (column.rowHeader || column.key === rowHeaderKey) {
            return (
              <th
                key={column.key}
                scope="row"
                className={cn(
                  "ui-table__td",
                  "ui-datatable__row-header",
                  column.numeric && "ui-table__cell--numeric",
                  pinClassName(pin)
                )}
                style={style}
              >
                {content}
              </th>
            );
          }
          return (
            <TableCell
              key={column.key}
              numeric={column.numeric}
              className={pinClassName(pin)}
              style={style}
            >
              {content}
            </TableCell>
          );
        })}
      </TableRow>
    );
  };

  const totalColumns = Math.max(columnCount, 1);

  return (
    <Card
      ref={forwardedRef}
      padding="none"
      className={cn("ui-datatable", className)}
      data-density={density}
      data-virtual={isVirtual ? "true" : undefined}
      {...rest}
    >
      {toolbar || columnChooser ? (
        <div className="ui-datatable__toolbar">
          {toolbar}
          {columnChooser ? (
            <ColumnChooser
              columns={chooserColumns(columns)}
              visible={effectiveVisible}
              onChange={emitVisibleColumns}
              onReset={() =>
                emitVisibleColumns(resetVisibleKeys(columnsRef.current))
              }
              searchable={columnChooser.searchable}
              labels={columnChooser.labels}
            />
          ) : null}
        </div>
      ) : null}

      {allowSelectAllMatching &&
      !allMatching &&
      pageKeys.length > 0 &&
      selectedOnPage === pageKeys.length &&
      totalCount !== undefined &&
      totalCount > selectedOnPage ? (
        <div className="ui-datatable__selection-hint">
          <Button
            type="button"
            size="sm"
            variant="link"
            onClick={() => emitSelection("allMatching")}
          >
            {labels.selectAllMatching(totalCount)}
          </Button>
        </div>
      ) : null}

      {allMatching ? (
        <div className="ui-datatable__selection-hint">
          <Button
            type="button"
            size="sm"
            variant="link"
            onClick={() => {
              if (onClearSelection) onClearSelection();
              else emitSelection(new Set<string>());
            }}
          >
            {labels.clearSelection}
          </Button>
        </div>
      ) : null}

      <TableContainer
        ref={scrollRef}
        className="ui-datatable__scroll"
        aria-busy={loading ? true : undefined}
        style={
          maxHeight === undefined
            ? undefined
            : {
                maxHeight:
                  typeof maxHeight === "number" ? `${maxHeight}px` : maxHeight,
                overflowY: "auto",
              }
        }
        tabIndex={maxHeight === undefined ? undefined : 0}
      >
        {loading ? (
          <>
            <div className="ui-datatable__status" role="status">
              {labels.loading}
            </div>
            <Table aria-hidden="true" className="ui-datatable__skeleton">
              <TableBody>
                {Array.from({ length: 5 }, (_, rowIndex) => (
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
          </>
        ) : error !== undefined ? (
          <div className="ui-datatable__error" role="alert">
            <p className="ui-datatable__error-text">{labels.error}</p>
            {typeof error === "string" ? (
              <p className="ui-datatable__error-code">{error}</p>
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
          <Table
            stickyHeader={stickyHeader || isVirtual}
            className="ui-datatable__table"
            aria-rowcount={isVirtual ? rows.length + 1 : undefined}
          >
            <TableCaption visuallyHidden>{caption ?? labels.caption}</TableCaption>
            <TableHeader>
              <TableRow className="ui-datatable__head-row">
                {selectable ? (
                  <TableHead className="ui-datatable__select-cell">
                    <Checkbox
                      checked={headerChecked}
                      onCheckedChange={toggleAllOnPage}
                      aria-label={labels.selectAllPage}
                    />
                  </TableHead>
                ) : null}
                {visibleColumnDefs.map((column) => {
                  const direction = sortDirection(column.key);
                  const pin = pinned.get(column.key);
                  const name = columnName(column);
                  const actionLabel =
                    direction === "asc"
                      ? labels.sortDesc(name)
                      : direction === "desc"
                        ? labels.sortNone(name)
                        : labels.sortAsc(name);
                  return (
                    <TableHead
                      key={column.key}
                      numeric={column.numeric}
                      sort={direction === "asc" ? "asc" : direction === "desc" ? "desc" : undefined}
                      className={cn(
                        column.sortable && onSortChange
                          ? "ui-datatable__th--sortable"
                          : undefined,
                        pinClassName(pin)
                      )}
                      style={{
                        width: column.width,
                        ...pinStyle(pin),
                      }}
                    >
                      {column.sortable && onSortChange ? (
                        <button
                          type="button"
                          className="ui-datatable__sort"
                          aria-label={actionLabel}
                          onClick={() => changeSort(column.key)}
                        >
                          <span className="ui-datatable__sort-label">
                            {column.header}
                          </span>
                          <span
                            className="ui-datatable__sort-icon"
                            data-direction={direction ?? "none"}
                            aria-hidden="true"
                          >
                            <svg
                              width="12"
                              height="12"
                              viewBox="0 0 12 12"
                              fill="none"
                              focusable="false"
                            >
                              <path
                                className="ui-datatable__sort-up"
                                d="M6 1.5 9 5.5H3z"
                                fill="currentColor"
                              />
                              <path
                                className="ui-datatable__sort-down"
                                d="M6 10.5 3 6.5h6z"
                                fill="currentColor"
                              />
                            </svg>
                          </span>
                        </button>
                      ) : (
                        column.header
                      )}
                    </TableHead>
                  );
                })}
              </TableRow>
            </TableHeader>

            {rows.length === 0 ? (
              <TableBody>
                <TableRow>
                  <TableCell
                    colSpan={totalColumns}
                    className="ui-datatable__empty"
                  >
                    <p>
                      {emptyVariant === "emptyFiltered"
                        ? labels.emptyFiltered
                        : labels.empty}
                    </p>
                    {emptyVariant === "emptyFiltered" && onClearFilters ? (
                      <Button
                        type="button"
                        size="sm"
                        variant="ghost"
                        onClick={onClearFilters}
                      >
                        {labels.clearFilters}
                      </Button>
                    ) : (
                      emptyAction
                    )}
                  </TableCell>
                </TableRow>
              </TableBody>
            ) : isVirtual ? (
              <Suspense
                fallback={
                  <TableBody>
                    {Array.from(
                      { length: Math.min(rows.length, 100) },
                      (_, rowIndex) => renderRow(rowIndex)
                    )}
                  </TableBody>
                }
              >
                <DataTableVirtualBody
                  scrollRef={scrollRef}
                  count={tableRows.length}
                  estimateSize={rowHeight}
                  overscan={overscan}
                  colSpan={totalColumns}
                  renderRow={renderRow}
                />
              </Suspense>
            ) : isGrouped ? (
              groups.map((group) => {
                const collapsed = collapsedGroups.has(group.key);
                return (
                  <TableBody key={group.key} className="ui-datatable__group-body">
                    <tr className="ui-datatable__group">
                      <th
                        scope="rowgroup"
                        colSpan={totalColumns}
                        className={cn(
                          "ui-datatable__group-head",
                          stickyHeader && "ui-datatable__group-head--sticky"
                        )}
                      >
                        <button
                          type="button"
                          className="ui-datatable__group-toggle"
                          aria-expanded={!collapsed}
                          onClick={() => toggleGroup(group.key)}
                        >
                          <span
                            className="ui-datatable__group-chevron"
                            data-expanded={!collapsed}
                            aria-hidden="true"
                          >
                            <svg
                              width="12"
                              height="12"
                              viewBox="0 0 12 12"
                              fill="none"
                              focusable="false"
                            >
                              <path
                                d="M4 2.5 8 6l-4 3.5"
                                stroke="currentColor"
                                strokeWidth="1.5"
                                strokeLinecap="round"
                                strokeLinejoin="round"
                              />
                            </svg>
                          </span>
                          <span className="ui-datatable__group-label">
                            {group.label}
                          </span>
                          <span className="ui-datatable__group-count">
                            {labels.groupCount(group.indexes.length)}
                          </span>
                        </button>
                      </th>
                    </tr>
                    {collapsed
                      ? null
                      : group.indexes.map((rowIndex) => renderRow(rowIndex))}
                  </TableBody>
                );
              })
            ) : (
              <TableBody>
                {tableRows.map((_, rowIndex) => renderRow(rowIndex))}
              </TableBody>
            )}

            {showSummary ? (
              <TableFooter>
                <TableRow>
                  {selectable ? (
                    <TableCell className="ui-datatable__select-cell" />
                  ) : null}
                  {visibleColumnDefs.map((column, index) => {
                    const definition = column.summary ?? summary?.[column.key];
                    const pin = pinned.get(column.key);
                    const content =
                      index === 0
                        ? labels.totalRow
                        : definition
                          ? summaryValue(definition, column.key, rows)
                          : null;
                    return (
                      <TableCell
                        key={column.key}
                        numeric={column.numeric}
                        className={pinClassName(pin)}
                        style={{
                          width: column.width,
                          ...pinStyle(pin),
                        }}
                      >
                        {content}
                      </TableCell>
                    );
                  })}
                </TableRow>
              </TableFooter>
            ) : null}
          </Table>
        )}
      </TableContainer>

      {footer ? <div className="ui-datatable__footer">{footer}</div> : null}
    </Card>
  );
}
