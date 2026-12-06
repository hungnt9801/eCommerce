"use client";

import {
  forwardRef,
  useId,
  useState,
  type HTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import { DatePicker, type DatePickerRange, type DatePickerValue } from "../../primitives/DatePicker/DatePicker";
import { IconButton } from "../../primitives/IconButton/IconButton";
import "./DateRange.css";

/** A start/end pair; either side may be `null` (open range or empty). */
export interface DateRangeValue {
  from: Date | null;
  to: Date | null;
}

/** Optional shortcut button; `days` is the number of calendar days ending today. */
export interface DateRangePreset {
  label: string;
  days: number;
}

export interface DateRangeLabels {
  /** Trigger placeholder when both ends are empty. */
  placeholder: string;
  /** Accessible name of the clear button. */
  clear: string;
  /** Shown when `to` is before `from`. */
  invalidRange: string;
  /** Accessible-name prefix for the start of the range. */
  from: string;
  /** Accessible-name prefix for the end of the range. */
  to: string;
  /** Accessible name of the trigger (also the calendar's label). */
  ariaLabel: string;
  /** Accessible name of the previous-month button (passed to `DatePicker`). */
  prevMonth: string;
  /** Accessible name of the next-month button (passed to `DatePicker`). */
  nextMonth: string;
}

export interface DateRangeProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange" | "defaultValue"> {
  /** Controlled pair; both `null` means empty. */
  value: DateRangeValue;
  /** Emits the **whole pair** on a complete selection or on clear. */
  onChange: (value: DateRangeValue) => void;
  /** Optional shortcuts. Default: none (labels come from the app). */
  presets?: DateRangePreset[];
  /** Reusable labels — all required (`D-353`). */
  labels: DateRangeLabels;
  /** External invalid state (Zod/server error). */
  invalid?: boolean;
  /** Disable the trigger, clear button and presets. */
  disabled?: boolean;
  /** BCP-47 locale forwarded to `DatePicker` (default `vi`). */
  locale?: string;
}

function pad2(value: number): string {
  return value < 10 ? `0${value}` : String(value);
}

/**
 * `dd/MM/YYYY` from local calendar fields — both locales, no timezone shift
 * and no business-date maths (`06` BR-15 / `D-347` AQ4).
 */
function formatDMY(date: Date): string {
  return `${pad2(date.getDate())}/${pad2(date.getMonth() + 1)}/${date.getFullYear()}`;
}

/** `days` calendar days ending today, computed on calendar fields (no TZ). */
function presetRange(days: number): DateRangeValue {
  const now = new Date();
  const to = new Date(now.getFullYear(), now.getMonth(), now.getDate());
  const span = Math.max(1, Math.floor(days));
  const from = new Date(to.getFullYear(), to.getMonth(), to.getDate() - (span - 1));
  return { from, to };
}

function isEmpty(value: DateRangeValue): boolean {
  return value.from === null && value.to === null;
}

function CrossIcon() {
  return (
    <svg
      width="14"
      height="14"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M4 4L12 12M12 4L4 12"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

/**
 * Date-range field (06 BR-15) built on the `DatePicker` primitive in range
 * mode, so keyboard navigation, focus handling and the calendar come from
 * there. It shows `dd/MM/YYYY` in both locales, emits the whole
 * `{from,to}` pair (or the cleared pair), and never swaps an inverted range —
 * `to < from` marks the field invalid and shows `labels.invalidRange` so the
 * caller's schema can reject it. No time, timezone or business-date logic.
 */
export const DateRange = forwardRef<HTMLDivElement, DateRangeProps>(
  function DateRange(
    {
      value,
      onChange,
      presets = [],
      labels,
      invalid = false,
      disabled = false,
      locale = "vi",
      className,
      "aria-describedby": ariaDescribedBy,
      "aria-invalid": ariaInvalid,
      ...rest
    },
    ref
  ) {
    const errorId = useId();
    const [draft, setDraft] = useState<DatePickerRange | null>(null);

    const inverted =
      value.from !== null &&
      value.to !== null &&
      value.to.getTime() < value.from.getTime();
    const isInvalid = invalid || inverted;
    const describedBy =
      [ariaDescribedBy, inverted ? errorId : undefined].filter(Boolean).join(" ") ||
      undefined;

    const displayValue: DatePickerRange =
      draft ?? {
        from: value.from ?? undefined,
        to: value.to ?? undefined,
      };

    const triggerLabel = [
      labels.ariaLabel,
      value.from ? `${labels.from} ${formatDMY(value.from)}` : null,
      value.to ? `${labels.to} ${formatDMY(value.to)}` : null,
    ]
      .filter(Boolean)
      .join(", ");

    const handleChange = (next: DatePickerValue) => {
      if (next === null) {
        setDraft(null);
        onChange({ from: null, to: null });
        return;
      }
      if (next instanceof Date) return;
      const from = next.from ?? null;
      const to = next.to ?? null;
      if (from !== null && to !== null) {
        setDraft(null);
        onChange({ from, to });
        return;
      }
      // One end selected: keep the half range local, emit only complete pairs.
      setDraft({ from: next.from, to: next.to });
    };

    const clear = () => {
      setDraft(null);
      onChange({ from: null, to: null });
    };

    return (
      <div
        ref={ref}
        className={cn("ui-date-range", className)}
        aria-invalid={isInvalid ? true : ariaInvalid}
        aria-describedby={describedBy}
        {...rest}
      >
        <div className="ui-date-range__field">
          <DatePicker
            mode="range"
            locale={locale}
            value={displayValue}
            onChange={handleChange}
            placeholder={labels.placeholder}
            labels={{
              ariaLabel: triggerLabel,
              prevMonth: labels.prevMonth,
              nextMonth: labels.nextMonth,
            }}
            className="ui-date-range__picker"
            inert={disabled ? true : undefined}
          />
          {!isEmpty(value) ? (
            <IconButton
              type="button"
              variant="ghost"
              size="sm"
              aria-label={labels.clear}
              onClick={clear}
              disabled={disabled}
            >
              <CrossIcon />
            </IconButton>
          ) : null}
        </div>
        {presets.length > 0 ? (
          <div className="ui-date-range__presets">
            {presets.map((preset) => (
              <button
                key={`${preset.label}-${preset.days}`}
                type="button"
                className="ui-date-range__preset"
                disabled={disabled}
                onClick={() => {
                  setDraft(null);
                  onChange(presetRange(preset.days));
                }}
              >
                {preset.label}
              </button>
            ))}
          </div>
        ) : null}
        {inverted ? (
          <p id={errorId} role="alert" className="ui-date-range__error">
            {labels.invalidRange}
          </p>
        ) : null}
      </div>
    );
  }
);
