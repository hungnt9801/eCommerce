import type { HTMLAttributes } from "react";

import { cn } from "../../lib/cn";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import { ChartTable } from "./ChartTable";
import {
  DEFAULT_CHART_HEIGHT,
  DEFAULT_CHART_WIDTH,
  chartLabelIndexes,
  chartValue,
  resolveChartId,
  type ChartLabels,
  type ChartRow,
  type ChartSeries,
} from "./chart-types";
import "./Chart.css";

export interface ChartProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  kind: "bar" | "line";
  data: ChartRow[];
  series: ChartSeries[];
  /** Required total description for A-17; the app builds it from the data. */
  summary: string;
  /** Base for `{id}-summary` (D-382); unique when a block renders >1 chart. */
  id?: string;
  labels: ChartLabels;
  /** Defaults to `String`; the app passes money/int formatters. */
  formatValue?: (value: number) => string;
  height?: number;
  width?: number;
  /** Y axis starts at zero unless explicitly disabled (BR-13). */
  yFromZero?: boolean;
  loading?: boolean;
  /** Point at an existing equivalent table instead of duplicating one. */
  alternativeTableId?: string;
  "data-testid"?: string;
}

/**
 * Server-rendered SVG chart (`UI-49`, D-377): stacked bar or line, no chart
 * library, no animation, no client hooks. The SVG is an accessible image whose
 * summary lives in a `<p id="{id}-summary">`, and the numbers are also exposed
 * through a `<details>` table alternative (BR-14/A-17).
 */
export function Chart({
  kind,
  data,
  series,
  summary,
  id,
  labels,
  formatValue = String,
  height = DEFAULT_CHART_HEIGHT,
  width = DEFAULT_CHART_WIDTH,
  yFromZero = true,
  loading = false,
  alternativeTableId,
  "data-testid": dataTestId,
  className,
  ...rest
}: ChartProps) {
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
          <Skeleton width="100%" height={height} radius="var(--radius)" />
          <span className="ui-chart__sr">{labels.loading}</span>
        </div>
      </div>
    );
  }

  if (data.length === 0) {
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

  const rowTotals = data.map((row) =>
    series.reduce((sum, entry) => sum + chartValue(row.values, entry.key), 0)
  );
  const allValues = data.flatMap((row) =>
    series.map((entry) => chartValue(row.values, entry.key))
  );
  const stacked =
    kind === "bar" && series.every((entry) => entry.stack !== false);
  const minValue =
    stacked || yFromZero
      ? 0
      : allValues.length > 0
        ? Math.min(...allValues)
        : 0;
  const rawMax = Math.max(
    0,
    ...(stacked ? rowTotals : allValues.length > 0 ? allValues : [0])
  );
  const range = rawMax - minValue > 0 ? rawMax - minValue : 1;

  const left = 8;
  const right = 8;
  const top = 10;
  const bottom = 26;
  const plotWidth = Math.max(1, width - left - right);
  const plotHeight = Math.max(1, height - top - bottom);
  const slot = plotWidth / data.length;
  const barWidth = Math.max(2, Math.min(28, slot * 0.62));
  const baselineY = top + plotHeight;
  const yFor = (value: number) =>
    top + plotHeight - ((value - minValue) / range) * plotHeight;
  const labelIndexes = chartLabelIndexes(data.length);

  return (
    <div className={rootClassName} data-testid={dataTestId} {...rest}>
      <p id={summaryId} className="ui-chart__summary-text">
        {summary}
      </p>
      <svg
        className="ui-chart__svg"
        viewBox={`0 0 ${width} ${height}`}
        role="img"
        aria-label={labels.imgAlt}
        aria-describedby={summaryId}
        focusable="false"
      >
        {[0, 0.5, 1].map((tick) => {
          const y = top + plotHeight * (1 - tick);
          return (
            <line
              key={`grid-${tick}`}
              x1={left}
              x2={width - right}
              y1={y}
              y2={y}
              className="ui-chart__grid"
            />
          );
        })}

        {kind === "bar"
          ? data.map((row, index) => {
              const groupX = left + index * slot;
              const total = rowTotals[index];
              const title = [
                row.label,
                ...series.map(
                  (entry) =>
                    `${entry.name}: ${formatValue(
                      chartValue(row.values, entry.key)
                    )}`
                ),
                `${labels.columnTotal}: ${formatValue(total)}`,
              ].join("\n");

              if (stacked) {
                const x = groupX + (slot - barWidth) / 2;
                let cumulative = 0;
                return (
                  <g key={`${row.label}-${index}`}>
                    <title>{title}</title>
                    {series.map((entry) => {
                      const value = chartValue(row.values, entry.key);
                      if (value <= 0) return null;
                      const barHeight = (value / range) * plotHeight;
                      const y = baselineY - (cumulative + value) / range * plotHeight;
                      cumulative += value;
                      return (
                        <rect
                          key={entry.key}
                          x={x}
                          y={y}
                          width={barWidth}
                          height={barHeight}
                          rx={1}
                          className={cn(
                            "ui-chart__bar",
                            `ui-chart__tone--${entry.tone}`
                          )}
                        />
                      );
                    })}
                  </g>
                );
              }

              const groupWidth = slot * 0.7;
              const groupStart = groupX + (slot - groupWidth) / 2;
              const eachWidth = groupWidth / Math.max(1, series.length);
              const eachBar = Math.max(1, eachWidth * 0.84);

              return (
                <g key={`${row.label}-${index}`}>
                  <title>{title}</title>
                  {series.map((entry, seriesIndex) => {
                    const value = Math.max(
                      minValue,
                      chartValue(row.values, entry.key)
                    );
                    const y = yFor(value);
                    const barHeight = Math.max(0, baselineY - y);
                    const x =
                      groupStart + seriesIndex * eachWidth + (eachWidth - eachBar) / 2;
                    return (
                      <rect
                        key={entry.key}
                        x={x}
                        y={baselineY - barHeight}
                        width={eachBar}
                        height={barHeight}
                        rx={1}
                        className={cn(
                          "ui-chart__bar",
                          `ui-chart__tone--${entry.tone}`
                        )}
                      />
                    );
                  })}
                </g>
              );
            })
          : series.map((entry) => (
              <polyline
                key={entry.key}
                points={data
                  .map((row, index) => {
                    const x = left + index * slot + slot / 2;
                    const y = yFor(chartValue(row.values, entry.key));
                    return `${x.toFixed(2)},${y.toFixed(2)}`;
                  })
                  .join(" ")}
                className={cn(
                  "ui-chart__line",
                  `ui-chart__tone--${entry.tone}`
                )}
              />
            ))}

        {data.map((row, index) =>
          labelIndexes.has(index) ? (
            <text
              key={`label-${index}`}
              x={left + index * slot + slot / 2}
              y={height - 8}
              textAnchor="middle"
              className="ui-chart__axis-text"
            >
              {row.label}
            </text>
          ) : null
        )}
      </svg>

      <ul className="ui-chart__legend">
        {series.map((entry) => (
          <li key={entry.key} className="ui-chart__legend-item">
            <span
              className={cn(
                "ui-chart__swatch",
                `ui-chart__tone--${entry.tone}`
              )}
              aria-hidden="true"
            />
            {entry.name}
          </li>
        ))}
      </ul>

      <details className="ui-chart__details">
        <summary className="ui-chart__details-summary">
          {labels.showTable}
        </summary>
        {alternativeTableId ? (
          <p className="ui-chart__alt">
            <a href={`#${alternativeTableId}`} className="ui-chart__alt-link">
              {labels.tableCaption}
            </a>
          </p>
        ) : (
          <ChartTable
            data={data}
            series={series}
            labels={{
              caption: labels.tableCaption,
              columnLabel: labels.columnLabel,
              columnTotal: labels.columnTotal,
            }}
            formatValue={formatValue}
          />
        )}
      </details>
    </div>
  );
}
