"use client";

import {
  forwardRef,
  useState,
  type ButtonHTMLAttributes,
  type HTMLAttributes,
} from "react";
import { DayPicker, type DateRange, type Matcher } from "react-day-picker";
import { enUS, vi } from "react-day-picker/locale";
import "react-day-picker/style.css";

import { cn } from "../../lib/cn";
import { IconButton } from "../IconButton/IconButton";
import { Popover } from "../Popover/Popover";
import "./DatePicker.css";

export interface DatePickerRange {
  from?: Date;
  to?: Date;
}

export type DatePickerValue = Date | DatePickerRange | null;

export interface DatePickerLabels {
  /** Accessible name of the trigger — **required** (BR-24). */
  ariaLabel: string;
  /** Accessible name of the previous-month button — **required** (BR-24). */
  prevMonth: string;
  /** Accessible name of the next-month button — **required** (BR-24). */
  nextMonth: string;
}

export interface DatePickerProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange" | "defaultValue"> {
  /** Controlled value: a `Date` (single) or `{from,to}` (range). */
  value?: DatePickerValue;
  /** Change callback. Never computes business dates. */
  onChange?: (value: DatePickerValue) => void;
  /** Selection mode (default `single`). */
  mode?: "single" | "range";
  /** Earliest selectable date. */
  min?: Date;
  /** Latest selectable date. */
  max?: Date;
  /** Predicate for per-day disabling. */
  disabled?: (date: Date) => boolean;
  /** BCP-47 locale for formatting and calendar labels (default `vi`). */
  locale?: string;
  /** Content placeholder when no date is selected. */
  placeholder?: string;
  /** Reusable labels — all three are required (BR-24/D-353). */
  labels: DatePickerLabels;
}

/** `dd/MM/YYYY` for both `vi` and `en` (03 §5.3 / D-347 AQ4), via `Intl`. */
function formatDayMonthYear(date: Date, locale: string): string {
  const parts = new Intl.DateTimeFormat(locale, {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  }).formatToParts(date);
  const get = (type: Intl.DateTimeFormatPartTypes) =>
    parts.find((part) => part.type === type)?.value ?? "";
  return `${get("day")}/${get("month")}/${get("year")}`;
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

function CalendarIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <rect
        x="2.5"
        y="3.5"
        width="11"
        height="10"
        rx="1.5"
        stroke="currentColor"
        strokeWidth="1.3"
      />
      <path d="M2.5 6.5H13.5" stroke="currentColor" strokeWidth="1.3" />
      <path
        d="M5.5 2.5V5M10.5 2.5V5"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
      />
    </svg>
  );
}

function rangeHasEnds(range: DatePickerRange | null): range is { from: Date; to: Date } {
  return range != null && range.from != null && range.to != null;
}

/**
 * DatePicker — `react-day-picker` inside the modal `Popover` (focus trap +
 * `Esc` + focus return, BR-09). Displays `dd/MM/YYYY` for both locales via
 * `Intl`; month/weekday labels come from `react-day-picker/locale`. It never
 * picks a time nor performs any business-date calculation (§6.3).
 */
export const DatePicker = forwardRef<HTMLDivElement, DatePickerProps>(
  function DatePicker(
    {
      value,
      onChange,
      mode = "single",
      min,
      max,
      disabled,
      locale = "vi",
      placeholder,
      labels,
      className,
      ...rest
    },
    ref
  ) {
    const [open, setOpen] = useState(false);

    const rdpLocale = locale.startsWith("en") ? enUS : vi;

    const matchers: Matcher[] = [];
    if (min != null) {
      matchers.push({ before: min });
    }
    if (max != null) {
      matchers.push({ after: max });
    }
    if (disabled != null) {
      matchers.push(disabled);
    }

    const singleValue = value instanceof Date ? value : undefined;
    const rangeValue =
      value != null && !(value instanceof Date) ? value : undefined;

    const displayText =
      mode === "range"
        ? rangeHasEnds(value as DatePickerRange | null)
          ? `${formatDayMonthYear(
              (value as DatePickerRange).from as Date,
              locale
            )} – ${formatDayMonthYear(
              (value as DatePickerRange).to as Date,
              locale
            )}`
          : rangeValue?.from != null
            ? formatDayMonthYear(rangeValue.from, locale)
            : undefined
        : singleValue != null
          ? formatDayMonthYear(singleValue, locale)
          : undefined;

    // WCAG 2.5.3: the trigger's accessible name must contain its visible text
    // (`dd/MM/YYYY`, a range, or the placeholder). Keep the caller's label when
    // it already contains that text, otherwise append it after the label.
    const visibleTriggerText = displayText ?? placeholder;
    const normalizeName = (text: string) =>
      text.replace(/\s+/g, " ").trim().toLowerCase();
    const triggerName =
      visibleTriggerText == null ||
      visibleTriggerText === "" ||
      normalizeName(labels.ariaLabel).includes(
        normalizeName(visibleTriggerText)
      )
        ? labels.ariaLabel
        : `${labels.ariaLabel}: ${visibleTriggerText}`;

    const navComponents = {
      PreviousMonthButton: ({
        className: buttonClassName,
        ...buttonProps
      }: ButtonHTMLAttributes<HTMLButtonElement>) => (
        <IconButton
          {...buttonProps}
          aria-label={labels.prevMonth}
          variant="ghost"
          size="sm"
          className={cn("ui-datepicker__nav", buttonClassName)}
        >
          <ChevronLeftIcon />
        </IconButton>
      ),
      NextMonthButton: ({
        className: buttonClassName,
        ...buttonProps
      }: ButtonHTMLAttributes<HTMLButtonElement>) => (
        <IconButton
          {...buttonProps}
          aria-label={labels.nextMonth}
          variant="ghost"
          size="sm"
          className={cn("ui-datepicker__nav", buttonClassName)}
        >
          <ChevronRightIcon />
        </IconButton>
      ),
    };

    return (
      <div ref={ref} className={cn("ui-datepicker", className)} {...rest}>
        <Popover
          modal
          className="ui-datepicker__popup"
          aria-label={labels.ariaLabel}
          open={open}
          onOpenChange={setOpen}
          trigger={
            <button
              type="button"
              className="ui-datepicker__trigger"
              aria-label={triggerName}
            >
              <span
                className={cn(
                  "ui-datepicker__value",
                  displayText == null && "ui-datepicker__value--placeholder"
                )}
              >
                {displayText ?? placeholder}
              </span>
              <CalendarIcon />
            </button>
          }
        >
          {mode === "single" ? (
            <DayPicker
              mode="single"
              selected={singleValue}
              onSelect={(next) => {
                onChange?.(next instanceof Date ? next : null);
                if (next instanceof Date) {
                  setOpen(false);
                }
              }}
              locale={rdpLocale}
              disabled={matchers.length > 0 ? matchers : undefined}
              showOutsideDays
              className="ui-datepicker__calendar"
              components={navComponents}
            />
          ) : (
            <DayPicker
              mode="range"
              selected={rangeValue as DateRange | undefined}
              onSelect={(next) => {
                onChange?.(next ?? null);
                if (next != null && next.from != null && next.to != null) {
                  setOpen(false);
                }
              }}
              locale={rdpLocale}
              disabled={matchers.length > 0 ? matchers : undefined}
              showOutsideDays
              className="ui-datepicker__calendar"
              components={navComponents}
            />
          )}
        </Popover>
      </div>
    );
  }
);
