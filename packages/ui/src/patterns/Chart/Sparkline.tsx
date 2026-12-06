import { cn } from "../../lib/cn";
import type { ChartTone } from "./chart-types";
import "./Chart.css";

export interface SparklineLabels {
  /** Required accessible name for the trend image. */
  alt: string;
}

export interface SparklineProps {
  /** At least two points. */
  points: number[];
  labels: SparklineLabels;
  tone?: ChartTone;
  width?: number;
  height?: number;
  className?: string;
  "data-testid"?: string;
}

/**
 * Standalone sparkline (`UI-49`, §6.3): one SVG image, no axes, no interactive
 * dots and no `tabIndex` (BR-25). Purely server-renderable, no animation.
 */
export function Sparkline({
  points,
  labels,
  tone = "primary",
  width = 100,
  height = 32,
  className,
  ...rest
}: SparklineProps) {
  const safePoints = points.filter((point) => Number.isFinite(point));
  const min = safePoints.length > 0 ? Math.min(...safePoints) : 0;
  const max = safePoints.length > 0 ? Math.max(...safePoints) : 0;
  const span = max - min;
  const step =
    safePoints.length > 1 ? width / (safePoints.length - 1) : width;
  const coordinates = safePoints
    .map((point, index) => {
      const x = index * step;
      const y =
        span === 0 ? height / 2 : height - ((point - min) / span) * height;
      return `${x.toFixed(2)},${y.toFixed(2)}`;
    })
    .join(" ");

  return (
    <svg
      viewBox={`0 0 ${width} ${height}`}
      width={width}
      height={height}
      preserveAspectRatio="none"
      role="img"
      aria-label={labels.alt}
      focusable="false"
      className={cn(
        "ui-chart__sparkline",
        `ui-chart__tone--${tone}`,
        className
      )}
      {...rest}
    >
      <polyline
        points={coordinates}
        className="ui-chart__sparkline-line"
        vectorEffect="non-scaling-stroke"
      />
    </svg>
  );
}
