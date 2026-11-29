"use client";

import type { KeyboardEvent, ReactNode } from "react";
import { RadioGroup as RadixRadioGroup } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Rating.css";

/** Star box: `sm` = 16px, `md` = 20px (BR-40/§3). */
export type RatingSize = "sm" | "md";

const STAR_VALUES = [1, 2, 3, 4, 5] as const;

const STAR_PATH =
  "M10 1.75L12.47 7.09L18.35 7.64L13.86 11.53L15.24 17.32L10 14.2L4.76 17.32L6.14 11.53L1.65 7.64L7.53 7.09Z";

export interface RatingLabels {
  /**
   * Accessible text for the value `n` — **required** at the type level
   * (BR-40/§5), so the star meaning is never colour-only.
   */
  value: (n: number) => string;
}

export interface RatingProps {
  /** Current value 0–5. Whole steps when selectable; 0.5 steps read-only. */
  value: number;
  /** Present ⇒ select mode (Radix `RadioGroup`, arrows change the value). */
  onValueChange?: (value: number) => void;
  /** Read-only display (≠ disabled): `<span role="img">` with `labels.value`. */
  readOnly?: boolean;
  /** Star size (16px `sm` / 20px `md`). */
  size?: RatingSize;
  labels: RatingLabels;
  className?: string;
}

function clampValue(value: number): number {
  if (Number.isNaN(value)) return 0;
  return Math.min(5, Math.max(0, value));
}

type StarFill = "full" | "half" | "empty";

function fillFor(value: number, star: number): StarFill {
  if (value >= star) return "full";
  if (value >= star - 0.5) return "half";
  return "empty";
}

function Star({ fill }: { fill: StarFill }) {
  return (
    <span className="ui-rating__star" data-fill={fill} aria-hidden="true">
      <svg
        className="ui-rating__star-svg"
        viewBox="0 0 20 20"
        focusable="false"
        aria-hidden="true"
      >
        <path className="ui-rating__star-empty" d={STAR_PATH} />
        <path className="ui-rating__star-filled" d={STAR_PATH} />
      </svg>
    </span>
  );
}

function Stars({ value }: { value: number }): ReactNode {
  return STAR_VALUES.map((star) => (
    <Star key={star} fill={fillFor(value, star)} />
  ));
}

/**
 * Rating (BR-40). With `onValueChange` it is a Radix `RadioGroup` of five star
 * radio items — each star is a value indicator, not decoration — so arrow keys
 * change the value. Without it (or with `readOnly`) it renders a single
 * `<span role="img">` whose `aria-label` is `labels.value(value)`; read-only
 * mode accepts half stars. Filled stars read `--warning-on-soft`, empty stars
 * `--border-strong` (≥3:1 both themes, §3.2).
 */
export function Rating({
  value,
  onValueChange,
  readOnly = false,
  size = "md",
  labels,
  className,
}: RatingProps) {
  const interactive = Boolean(onValueChange) && !readOnly;
  const clamped = clampValue(value);

  if (interactive) {
    const selected = Math.round(clamped);

    const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
      let next: number | null = null;

      switch (event.key) {
        case "ArrowRight":
        case "ArrowUp":
          next = Math.min(5, selected + 1);
          break;
        case "ArrowLeft":
        case "ArrowDown":
          next = Math.max(1, selected - 1);
          break;
        case "Home":
          next = 1;
          break;
        case "End":
          next = 5;
          break;
        default:
          return;
      }

      event.preventDefault();
      if (next !== selected) onValueChange?.(next);
    };

    return (
      <RadixRadioGroup.Root
        className={cn("ui-rating", "ui-rating--interactive", `ui-rating--${size}`, className)}
        orientation="horizontal"
        value={String(selected)}
        onValueChange={(next) => onValueChange?.(Number(next))}
        onKeyDown={handleKeyDown}
      >
        {STAR_VALUES.map((star) => (
          <RadixRadioGroup.Item
            key={star}
            value={String(star)}
            aria-label={labels.value(star)}
            className="ui-rating__item"
          >
            <Star fill={fillFor(selected, star)} />
          </RadixRadioGroup.Item>
        ))}
      </RadixRadioGroup.Root>
    );
  }

  return (
    <span
      role="img"
      aria-label={labels.value(clamped)}
      className={cn("ui-rating", "ui-rating--readonly", `ui-rating--${size}`, className)}
    >
      <Stars value={clamped} />
    </span>
  );
}
