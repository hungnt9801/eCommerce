import type { HTMLAttributes } from "react";

import { cn } from "../../lib/cn";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import { ChartTable } from "./ChartTable";
import {
  DEFAULT_CHART_WIDTH,
  resolveChartId,
  type ChartLabels,
  type ChartRow,
  type ChartSeries,
  type ChartTone,
} from "./chart-types";
import "./Chart.css";

export interface RatioChartItem {
  label: string;
  value: number;
  tone: ChartTone;
}

export interface RatioChartProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  /** `bar` is the default: easier to read and to print than a donut. */
  variant?: "donut" | "bar";
  items: RatioChartItem[];
  /** Defaults to the sum of `items`. */
  total?: number;
  /** Donut centre caption (for example "Tổng"). */
  centerLabel?: string;
  summary: string;
  id?: string;
  labels: ChartLabels;
  formatValue?: (value: number) => string;
  loading?: boolean;
  "data-testid"?: string;
}

const DONUT_WIDTH = DEFAULT_CHART_WIDTH;
const DONUT_HEIGHT = 220;
const DONUT_RADIUS = 80;
const DONUT_STROKE = 28;
const BAR_ROW_HEIGHT = 28;
const BAR_TRACK_X = 200;
const BAR_TRACK_WIDTH = 432;

/**
 * Ratio view (`UI-49`, §6.2): a donut or proportion bars with a text legend.
 * More than five items always falls back to bars. Same A-17 contract as
 * `Chart`: described SVG image plus a `<details>` table alternative.
 */
export function RatioChart({
  variant = "bar",
  items,
  total,
  centerLabel,
  summary,
  id,
  labels,
  formatValue = String,
  loading = false,
  "data-testid": dataTestId,
  className,
  ...rest
}: RatioChartProps) {
  const summaryId = `${resolveChartId(id, dataTestId)}-summary`;
  const rootClassName = cn("ui-chart", className);

  if (loading) {
    return (
      <div
        className={cn(rootClassName, "ui-chart--loading")}
        aria-busy="true"
        data-testid={dataTestId}
        {...rest}
      >
        <p id={summaryId} className="ui-chart__summary-text">
          {summary}
        </p>
        <div className="ui-chart__frame" role="status" aria-busy="true">
          <Skeleton width="100%" height={DONUT_HEIGHT} radius="var(--radius)" />
          <span className="ui-chart__sr">{labels.loading}</span>
        </div>
      </div>
    );
  }

  if (items.length === 0) {
    return (
      <div
        className={cn(rootClassName, "ui-chart--empty")}
        data-testid={dataTestId}
        {...rest}
      >
        <p id={summaryId} className="ui-chart__summary-text">
          {summary}
        </p>
        <p className="ui-chart__empty">{labels.empty}</p>
      </div>
    );
  }

  const totalValue =
    total ?? items.reduce((sum, item) => sum + Math.max(0, item.value), 0);
  const denominator = totalValue > 0 ? totalValue : 1;
  const resolvedVariant = items.length > 5 ? "bar" : variant;

  const tableData: ChartRow[] = items.map((item) => ({
    label: item.label,
    values: { value: item.value },
  }));
  const tableSeries: ChartSeries[] = [
    { key: "value", name: labels.columnTotal, tone: "primary" },
  ];

  const chartHeight =
    resolvedVariant === "bar"
      ? Math.max(80, items.length * BAR_ROW_HEIGHT + 16)
      : DONUT_HEIGHT;

  let offset = 0;
  const circumference = 2 * Math.PI * DONUT_RADIUS;

  return (
    <div className={rootClassName} data-testid={dataTestId} {...rest}>
      <p id={summaryId} className="ui-chart__summary-text">
        {summary}
      </p>
      <svg
        className="ui-chart__svg"
        viewBox={`0 0 ${DONUT_WIDTH} ${chartHeight}`}
        role="img"
        aria-label={labels.imgAlt}
        aria-describedby={summaryId}
        focusable="false"
      >
        {resolvedVariant === "donut" ? (
          <g>
            {items.map((item, index) => {
                  const fraction =
                    Math.max(0, item.value) / denominator;
                  const length = fraction * circumference;
                  const segmentOffset = -offset;
                  offset += length;
                  return (
                    <circle
                      key={`${item.label}-${index}`}
                      cx={DONUT_WIDTH / 2}
                      cy={DONUT_HEIGHT / 2}
                      r={DONUT_RADIUS}
                      fill="none"
                      strokeWidth={DONUT_STROKE}
                      strokeDasharray={`${length} ${circumference - length}`}
                      strokeDashoffset={segmentOffset}
                      transform={`rotate(-90 ${DONUT_WIDTH / 2} ${DONUT_HEIGHT / 2})`}
                      className={cn(
                        "ui-chart__donut-segment",
                        `ui-chart__tone--${item.tone}`
                      )}
                    />
                  );
                })}
                {centerLabel ? (
                  <text
                    x={DONUT_WIDTH / 2}
                    y={DONUT_HEIGHT / 2 - 6}
                    textAnchor="middle"
                    className="ui-chart__center-label"
                  >
                    {centerLabel}
                  </text>
                ) : null}
            <text
              x={DONUT_WIDTH / 2}
              y={DONUT_HEIGHT / 2 + (centerLabel ? 22 : 8)}
              textAnchor="middle"
              className="ui-chart__center-value"
            >
              {formatValue(totalValue)}
            </text>
          </g>
        ) : (
          items.map((item, index) => {
              const top = 8 + index * BAR_ROW_HEIGHT;
              const centerY = top + BAR_ROW_HEIGHT / 2;
              const width =
                (Math.max(0, item.value) / denominator) * BAR_TRACK_WIDTH;
              return (
                <g key={`${item.label}-${index}`}>
                  <text
                    x={8}
                    y={centerY + 4}
                    className="ui-chart__axis-text"
                  >
                    {item.label}
                  </text>
                  <rect
                    x={BAR_TRACK_X}
                    y={centerY - 6}
                    width={BAR_TRACK_WIDTH}
                    height={12}
                    rx={6}
                    className="ui-chart__track"
                  />
                  {width > 0 ? (
                    <rect
                      x={BAR_TRACK_X}
                      y={centerY - 6}
                      width={width}
                      height={12}
                      rx={6}
                      className={cn(
                        "ui-chart__bar",
                        `ui-chart__tone--${item.tone}`
                      )}
                    />
                  ) : null}
                  <text
                    x={DONUT_WIDTH - 8}
                    y={centerY + 4}
                    textAnchor="end"
                    className="ui-chart__axis-text"
                  >
                    {formatValue(item.value)}
                  </text>
                </g>
              );
            })
        )}
      </svg>

      {resolvedVariant === "donut" ? (
        <ul className="ui-chart__legend">
          {items.map((item, index) => (
            <li key={`${item.label}-${index}`} className="ui-chart__legend-item">
              <span
                className={cn(
                  "ui-chart__swatch",
                  `ui-chart__tone--${item.tone}`
                )}
                aria-hidden="true"
              />
              {item.label}
            </li>
          ))}
        </ul>
      ) : null}

      <details className="ui-chart__details">
        <summary className="ui-chart__details-summary">
          {labels.showTable}
        </summary>
        <ChartTable
          data={tableData}
          series={tableSeries}
          labels={{
            caption: labels.tableCaption,
            columnLabel: labels.columnLabel,
            columnTotal: labels.columnTotal,
          }}
          formatValue={formatValue}
          showTotal={false}
        />
      </details>
    </div>
  );
}
