"use client";

import {
  forwardRef,
  useId,
  type HTMLAttributes,
} from "react";
import { Progress as RadixProgress } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Progress.css";

export type ProgressTone = "primary" | "success" | "danger";
export type ProgressSize = "sm" | "md";

export interface ProgressProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  /** 0–`max`, or `null` for the indeterminate running bar. */
  value: number | null;
  /** Upper bound (Radix default 100). */
  max?: number;
  /** Accessible name — **required** at the type level, wired via `aria-labelledby`. */
  label: string;
  /** Shows `n%` next to the bar in tabular figures. */
  showValue?: boolean;
  /** Fill colour (BR-34). */
  tone?: ProgressTone;
  /** Track height: `md` 6px / `sm` 4px. */
  size?: ProgressSize;
}

function clampPercent(value: number, max: number): number {
  if (max <= 0) {
    return 0;
  }
  return Math.max(0, Math.min(100, (value / max) * 100));
}

/**
 * Linear progress on Radix. The fill width comes from a `translateX` transform
 * so the track stays cheap to animate; `prefers-reduced-motion` is honoured in
 * CSS. `value={null}` renders the indeterminate bar and never auto-completes.
 */
export const Progress = forwardRef<HTMLDivElement, ProgressProps>(
  function Progress(
    {
      className,
      value,
      max = 100,
      label,
      showValue = false,
      tone = "primary",
      size = "md",
      ...rest
    },
    ref
  ) {
    const labelId = useId();
    const percent = value === null ? 0 : clampPercent(value, max);

    return (
      <div
        {...rest}
        ref={ref}
        className={cn(
          "ui-progress",
          `ui-progress--${size}`,
          `ui-progress--${tone}`,
          className
        )}
      >
        <RadixProgress.Root
          className="ui-progress__track"
          value={value}
          max={max}
          aria-labelledby={labelId}
        >
          <RadixProgress.Indicator
            className="ui-progress__indicator"
            style={
              value === null
                ? undefined
                : { transform: `translateX(-${100 - percent}%)` }
            }
          />
        </RadixProgress.Root>
        <span id={labelId} className="ui-progress__label">
          {label}
        </span>
        {showValue && value !== null ? (
          <span className="ui-progress__value">{Math.round(value)}%</span>
        ) : null}
      </div>
    );
  }
);

export interface ProgressCircleProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  /** 0–`max`, or `null` for a spinning ring. */
  value: number | null;
  /** Upper bound (Radix default 100). */
  max?: number;
  /** Accessible name — **required** at the type level, wired via `aria-labelledby`. */
  label: string;
  /** Ring colour (BR-34). */
  tone?: ProgressTone;
  /** Ring diameter: 16 or 20 (for use inside buttons/table cells). */
  size?: 16 | 20;
}

/**
 * Small progress ring on Radix for inline places. Stroke uses the same tone
 * tokens as the bar; the SVG is decorative and the `progressbar` role lives on
 * the Radix root so it is announced once.
 */
export const ProgressCircle = forwardRef<HTMLDivElement, ProgressCircleProps>(
  function ProgressCircle(
    {
      className,
      value,
      max = 100,
      label,
      tone = "primary",
      size = 16,
      ...rest
    },
    ref
  ) {
    const labelId = useId();
    const stroke = 2;
    const radius = (size - stroke) / 2;
    const circumference = 2 * Math.PI * radius;
    const percent = value === null ? 0 : clampPercent(value, max);
    const dashOffset = circumference * (1 - percent / 100);

    return (
      <RadixProgress.Root
        {...rest}
        ref={ref}
        className={cn(
          "ui-progress-circle",
          `ui-progress-circle--${tone}`,
          className
        )}
        value={value}
        max={max}
        aria-labelledby={labelId}
      >
        <svg
          width={size}
          height={size}
          viewBox={`0 0 ${size} ${size}`}
          fill="none"
          aria-hidden="true"
          focusable="false"
        >
          <circle
            cx={size / 2}
            cy={size / 2}
            r={radius}
            stroke="var(--surface-alt)"
            strokeWidth={stroke}
          />
          <circle
            className="ui-progress-circle__indicator"
            cx={size / 2}
            cy={size / 2}
            r={radius}
            strokeWidth={stroke}
            strokeDasharray={circumference}
            strokeDashoffset={value === null ? circumference * 0.6 : dashOffset}
            strokeLinecap="round"
            transform={`rotate(-90 ${size / 2} ${size / 2})`}
          />
        </svg>
        <span id={labelId} className="ui-progress-circle__label">
          {label}
        </span>
      </RadixProgress.Root>
    );
  }
);
