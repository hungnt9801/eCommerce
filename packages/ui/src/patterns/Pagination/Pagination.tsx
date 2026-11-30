"use client";

import {
  forwardRef,
  useId,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { Button } from "../../primitives/Button/Button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../../primitives/Select/Select";
import "./Pagination.css";

/**
 * Pagination pattern (`UI-45`, BR-10, `D-359` ⑤). Controlled: the app owns
 * `page`/`pageSize` (URL via `nuqs` in the app). The pattern never navigates
 * itself — it only emits `onPageChange`/`onPageSizeChange`.
 *
 * Page size is fixed to 20/50/100 with 20 as the default (`D-359` ⑤); there is
 * no 1…n page-number strip in v1 (Nhanh has prev/next + totals only, BR-10).
 */

export const DEFAULT_PAGE_SIZE_OPTIONS = [20, 50, 100] as const;
export const DEFAULT_PAGE_SIZE = 20;

export interface PaginationLabels {
  /** `"1–20 / 158"`. */
  range: (from: number, to: number, total: number) => string;
  /** `"Trang 2/8"`. */
  pageOf: (page: number, pageCount: number) => string;
  /** Visible page-size label. */
  pageSize: string;
  /** Previous-page button label. */
  prev: string;
  /** Next-page button label. */
  next: string;
}

export interface PaginationProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange"> {
  /** 1-based current page. */
  page: number;
  total: number;
  pageSize?: number;
  pageSizeOptions?: readonly number[];
  onPageChange?: (page: number) => void;
  onPageSizeChange?: (pageSize: number) => void;
  labels: PaginationLabels;
  /** Locks the whole bar while data loads. */
  disabled?: boolean;
}

function ChevronLeftIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M10 4L6 8L10 12"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function ChevronRightIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M6 4L10 8L6 12"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export interface PaginationRange {
  from: number;
  to: number;
  page: number;
  pageCount: number;
}

/** Pure range math kept exported for tests and for the app's URL state. */
export function paginationRange(
  page: number,
  pageSize: number,
  total: number
): PaginationRange {
  const size = pageSize > 0 ? pageSize : DEFAULT_PAGE_SIZE;
  const safeTotal = Number.isFinite(total) && total > 0 ? Math.floor(total) : 0;
  const pageCount = Math.max(1, Math.ceil(safeTotal / size));
  const current = Math.min(Math.max(1, Math.floor(page) || 1), pageCount);

  if (safeTotal === 0) {
    return { from: 0, to: 0, page: 1, pageCount: 1 };
  }

  return {
    from: (current - 1) * size + 1,
    to: Math.min(safeTotal, current * size),
    page: current,
    pageCount,
  };
}

export const Pagination = forwardRef<HTMLDivElement, PaginationProps>(
  function Pagination(
    {
      page,
      total,
      pageSize = DEFAULT_PAGE_SIZE,
      pageSizeOptions = DEFAULT_PAGE_SIZE_OPTIONS,
      onPageChange,
      onPageSizeChange,
      labels,
      disabled = false,
      className,
      ...rest
    },
    ref
  ) {
    const sizeLabelId = useId();
    const range = paginationRange(page, pageSize, total);
    const isEmpty = total <= 0;
    const prevDisabled = disabled || isEmpty || range.page <= 1;
    const nextDisabled = disabled || isEmpty || range.page >= range.pageCount;

    const options: ReactNode = pageSizeOptions.map((size) => (
      <SelectItem key={size} value={String(size)}>
        {String(size)}
      </SelectItem>
    ));

    return (
      <div
        {...rest}
        ref={ref}
        className={cn("ui-pagination", className)}
        data-disabled={disabled || undefined}
      >
        <p className="ui-pagination__summary" aria-live="polite">
          {labels.range(range.from, range.to, total)}
        </p>

        <div className="ui-pagination__controls">
          <Button
            variant="secondary"
            size="sm"
            iconStart={<ChevronLeftIcon />}
            disabled={prevDisabled}
            onClick={() => onPageChange?.(range.page - 1)}
          >
            {labels.prev}
          </Button>
          <Button
            variant="secondary"
            size="sm"
            iconEnd={<ChevronRightIcon />}
            disabled={nextDisabled}
            onClick={() => onPageChange?.(range.page + 1)}
          >
            {labels.next}
          </Button>
        </div>

        {isEmpty ? null : (
          <p className="ui-pagination__page">
            {labels.pageOf(range.page, range.pageCount)}
          </p>
        )}

        <div className="ui-pagination__size">
          <span id={sizeLabelId} className="ui-pagination__size-label">
            {labels.pageSize}
          </span>
          <Select
            value={String(pageSize)}
            onValueChange={(value) => onPageSizeChange?.(Number(value))}
            disabled={disabled}
          >
            <SelectTrigger
              aria-labelledby={sizeLabelId}
              className="ui-pagination__select"
            >
              <SelectValue />
            </SelectTrigger>
            <SelectContent>{options}</SelectContent>
          </Select>
        </div>
      </div>
    );
  }
);
