"use client";

import {
  forwardRef,
  useId,
  useState,
  type ForwardedRef,
  type HTMLAttributes,
  type ReactElement,
} from "react";

import { cn } from "../../lib/cn";
import { dateStamp } from "../../lib/format";
import { Button } from "../../primitives/Button/Button";
import { buildCsv, type CsvColumn } from "./csv";
import "./ExportButton.css";

/**
 * CSV export button (`UI-45`, BR-20/P-08). One action = one CSV file with a
 * BOM, `;` separator, CRLF line ends and every cell quoted, so Excel opens it
 * on a double click. `.xlsx` is deliberately unsupported (§6.15.4).
 *
 * Controlled by the caller: the pattern never knows the filters, the selection
 * or who may act (BR-32); authorization lives on the server and the caller
 * hides or disables actions. `rows` is the filtered set; pass `selectedRows`
 * when `scope="selection"`. When `total > rows.length` a hint says only the
 * loaded rows are exported — the pattern never silently exports less.
 *
 * The export runs behind a `loading`/`aria-busy` guard so a double click
 * cannot produce two files (F7). `onExport` lets the app download itself; when
 * absent the pattern creates a `Blob` and triggers a download.
 */

export interface ExportButtonColumn<Row> extends CsvColumn<Row> {
  key: string;
  label: string;
  csvValue: (row: Row) => string;
}

export interface ExportButtonLabels {
  export: string;
  exporting: string;
  empty: string;
  scopeHint: (count: number) => string;
  error: string;
}

export interface ExportPayload<Row = unknown> {
  blob: Blob;
  filename: string;
  csv: string;
  rows: Row[];
}

export interface ExportButtonProps<Row>
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  columns: ExportButtonColumn<Row>[];
  /** Rows for the default `filtered` scope. */
  rows: Row[];
  /** Rows for `scope="selection"`; empty means no selection. */
  selectedRows?: Row[];
  /** Defaults to `"filtered"` (§6.10). */
  scope?: "filtered" | "selection";
  /** Full result count; drives `labels.scopeHint` when it exceeds `rows`. */
  total?: number;
  /** Explicit file name; otherwise `<screenSlug>-YYYY-MM-DD.csv`. */
  filename?: string;
  /** Slug for the default file name (screen key, ASCII). */
  screenSlug?: string;
  /** App-owned download; the pattern's own Blob download is skipped. */
  onExport?: (payload: ExportPayload<Row>) => void;
  /** Disables the action even when rows exist (caller-owned, BR-32). */
  disabled?: boolean;
  labels: ExportButtonLabels;
}

function triggerDownload(blob: Blob, filename: string): void {
  if (
    typeof URL === "undefined" ||
    typeof URL.createObjectURL !== "function"
  ) {
    return;
  }
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = filename;
  anchor.rel = "noopener";
  anchor.style.display = "none";
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  if (typeof URL.revokeObjectURL === "function") {
    URL.revokeObjectURL(url);
  }
}

const ExportButtonInner = forwardRef<HTMLDivElement, ExportButtonProps<unknown>>(
  function ExportButtonInner(
  {
    columns,
    rows,
    selectedRows,
    scope = "filtered",
    total,
    filename,
    screenSlug = "export",
    onExport,
    labels,
    className,
    disabled,
    ...rest
  },
  ref: ForwardedRef<HTMLDivElement>
) {
  const emptyId = useId();
  const [busy, setBusy] = useState(false);

  const effectiveRows = scope === "selection" ? (selectedRows ?? []) : rows;
  const isEmpty = effectiveRows.length === 0;
  const isDisabled = Boolean(disabled) || isEmpty || busy;
  const shownFilename = filename ?? `${screenSlug}-${dateStamp()}.csv`;
  const showHint =
    scope === "filtered" &&
    total !== undefined &&
    total > rows.length &&
    !isEmpty;

  const handleClick = () => {
    if (isDisabled) return;
    setBusy(true);
    window.setTimeout(() => {
      try {
        const csv = buildCsv(columns, effectiveRows);
        const payload: ExportPayload<unknown> = {
          blob: new Blob([csv], { type: "text/csv;charset=utf-8" }),
          filename: shownFilename,
          csv,
          rows: effectiveRows,
        };
        if (onExport) onExport(payload);
        else triggerDownload(payload.blob, payload.filename);
      } finally {
        setBusy(false);
      }
    }, 0);
  };

  return (
    <div ref={ref} className={cn("ui-export", className)} {...rest}>
      <Button
        type="button"
        variant="secondary"
        size="sm"
        loading={busy}
        labels={{ loading: labels.exporting }}
        disabled={isDisabled}
        title={isEmpty && !disabled ? labels.empty : undefined}
        aria-describedby={isEmpty && !disabled ? emptyId : undefined}
        iconStart={<DownloadIcon />}
        onClick={handleClick}
      >
        {labels.export}
      </Button>
      {showHint ? (
        <span className="ui-export__hint">{labels.scopeHint(rows.length)}</span>
      ) : null}
      {isEmpty && !disabled ? (
        <span id={emptyId} className="ui-export__sr">
          {labels.empty}
        </span>
      ) : null}
    </div>
  );
  }
);

/**
 * Generic export button. `forwardRef` cannot express a row type parameter, so
 * the inner component is typed with `unknown` rows and re-exposed through this
 * cast; call sites keep `<ExportButton<Row> …>` inference for `columns`/`rows`.
 */
export const ExportButton = ExportButtonInner as unknown as <Row>(
  props: ExportButtonProps<Row> & { ref?: ForwardedRef<HTMLDivElement> }
) => ReactElement | null;

function DownloadIcon() {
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
        d="M8 2v7.5M4.5 6.5 8 10l3.5-3.5"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <path
        d="M2.5 12.5h11"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
      />
    </svg>
  );
}
