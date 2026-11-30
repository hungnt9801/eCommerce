"use client";

import {
  forwardRef,
  type ForwardedRef,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { amount } from "../../lib/format";
import { Card } from "../../primitives/Card/Card";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import "./StatCard.css";

/**
 * KPI card (`UI-45`, BR-19, P-11). A comparison chip always carries an arrow,
 * a sign and a word so meaning never depends on colour alone. With `href` the
 * whole card becomes one link (no nested controls) and keeps a visible focus
 * ring; without it the card stays a plain surface.
 */

export type StatCardDeltaDirection = "up" | "down" | "flat";

export interface StatCardDelta {
  value: number;
  direction: StatCardDeltaDirection;
  /** Overrides the compare text (for example a month label). */
  label?: string;
}

export interface StatCardSparkline {
  points: number[];
  /** Overrides `labels.sparklineAlt(points.length)`. */
  alt?: string;
}

export interface StatCardLabels {
  comparePeriod: string;
  up: string;
  down: string;
  flat: string;
  sparklineAlt: (days: number) => string;
  error: string;
}

export interface StatCardProps
  extends Omit<HTMLAttributes<HTMLElement>, "children"> {
  label: ReactNode;
  value: ReactNode;
  unit?: ReactNode;
  /** `md` = 24px value, `lg` = 26px value. */
  size?: "md" | "lg";
  delta?: StatCardDelta;
  /** Makes the whole card a link. */
  href?: string;
  sparkline?: StatCardSparkline;
  loading?: boolean;
  error?: boolean;
  /** Accessible name override for the link form. */
  ariaLabel?: string;
  labels: StatCardLabels;
}

const DASH = "—";

function textOf(node: ReactNode): string | null {
  if (typeof node === "string") return node;
  if (typeof node === "number") return String(node);
  return null;
}

function SparklineMark({
  points,
  alt,
}: {
  points: number[];
  alt: string;
}) {
  const width = 100;
  const height = 32;
  const min = Math.min(...points);
  const max = Math.max(...points);
  const span = max - min;
  const step = points.length > 1 ? width / (points.length - 1) : width;
  const coordinates = points
    .map((point, index) => {
      const x = index * step;
      const y =
        span === 0 ? height / 2 : height - ((point - min) / span) * height;
      return `${x.toFixed(2)},${y.toFixed(2)}`;
    })
    .join(" ");

  return (
    <>
      <svg
        className="ui-stat-card__sparkline"
        viewBox={`0 0 ${width} ${height}`}
        preserveAspectRatio="none"
        aria-hidden="true"
        focusable="false"
      >
        <polyline
          points={coordinates}
          fill="none"
          stroke="currentColor"
          strokeWidth="1.5"
          strokeLinecap="round"
          strokeLinejoin="round"
          vectorEffect="non-scaling-stroke"
        />
      </svg>
      <span className="ui-stat-card__sr">{alt}</span>
      <div className="ui-stat-card__sr">
        <table>
          <tbody>
            {points.map((point, index) => (
              <tr key={index}>
                <td>{index + 1}</td>
                <td>{point}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}

function DeltaIcon({ direction }: { direction: StatCardDeltaDirection }) {
  if (direction === "flat") {
    return (
      <svg
        width="12"
        height="12"
        viewBox="0 0 12 12"
        fill="none"
        aria-hidden="true"
        focusable="false"
      >
        <path
          d="M2.5 6h7"
          stroke="currentColor"
          strokeWidth="1.5"
          strokeLinecap="round"
        />
      </svg>
    );
  }
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 12 12"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d={
          direction === "up"
            ? "M6 2.5v7M2.5 6L6 2.5 9.5 6"
            : "M6 9.5v-7M2.5 6L6 9.5 9.5 6"
        }
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export const StatCard = forwardRef<HTMLElement, StatCardProps>(
  function StatCard(
    {
      label,
      value,
      unit,
      size = "md",
      delta,
      href,
      sparkline,
      loading = false,
      error = false,
      ariaLabel,
      labels,
      className,
      ...rest
    },
    ref
  ) {
    const valueText = textOf(value);
    const labelText = textOf(label);
    const accessibleName =
      ariaLabel ??
      (href && labelText !== null && valueText !== null
        ? `${labelText} ${valueText}`
        : undefined);

    const direction = delta?.direction ?? "flat";
    const tone =
      direction === "up" ? "success" : direction === "down" ? "danger" : "flat";
    const sign = direction === "up" ? "+" : direction === "down" ? "−" : "";
    const word =
      direction === "up"
        ? labels.up
        : direction === "down"
          ? labels.down
          : labels.flat;
    const compareText = delta?.label ?? labels.comparePeriod;

    const body = (
      <div className="ui-stat-card__body">
        <span className="ui-stat-card__label">{label}</span>
        <span className="ui-stat-card__value-row">
          {loading ? (
            <Skeleton
              className="ui-stat-card__value-skeleton"
              height={size === "lg" ? 26 : 24}
              width="60%"
            />
          ) : (
            <span className="ui-stat-card__value">
              {error ? DASH : value}
            </span>
          )}
          {unit !== undefined ? (
            <span className="ui-stat-card__unit">{unit}</span>
          ) : null}
        </span>
        {error ? (
          <span className="ui-stat-card__error">{labels.error}</span>
        ) : null}
        {delta ? (
          <span className="ui-stat-card__delta-row">
            <span
              className={cn(
                "ui-stat-card__delta",
                `ui-stat-card__delta--${tone}`
              )}
            >
              <DeltaIcon direction={direction} />
              <span className="ui-stat-card__delta-value">
                {sign}
                {amount(Math.abs(delta.value))}%
              </span>
              <span className="ui-stat-card__delta-word">{word}</span>
            </span>
            <span className="ui-stat-card__compare">{compareText}</span>
          </span>
        ) : null}
        {sparkline && sparkline.points.length > 0 ? (
          <SparklineMark
            points={sparkline.points}
            alt={sparkline.alt ?? labels.sparklineAlt(sparkline.points.length)}
          />
        ) : null}
      </div>
    );

    const shared = {
      "aria-busy": loading ? true : undefined,
      "data-size": size,
    } as const;

    if (href) {
      return (
        <a
          ref={ref as ForwardedRef<HTMLAnchorElement>}
          href={href}
          className={cn(
            "ui-card ui-stat-card ui-stat-card--link",
            className
          )}
          aria-label={accessibleName}
          {...shared}
          {...rest}
        >
          {body}
        </a>
      );
    }

    return (
      <Card
        ref={ref}
        className={cn("ui-stat-card", className)}
        {...shared}
        {...rest}
      >
        {body}
      </Card>
    );
  }
);
