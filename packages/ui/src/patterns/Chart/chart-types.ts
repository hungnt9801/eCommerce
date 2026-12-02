/**
 * Shared types for the server-rendered SVG charts (`UI-49`, BR-13/BR-14/BR-15).
 * No React imports: these are safe for both server and client consumers.
 */

export type ChartTone =
  | "primary"
  | "secondary"
  | "tertiary"
  | "success"
  | "warning"
  | "danger"
  | "info";

export interface ChartRow {
  label: string;
  values: Record<string, number>;
}

export interface ChartSeries {
  key: string;
  name: string;
  tone: ChartTone;
  /** `false` opts the series out of the stack (grouped bars). Default stacked. */
  stack?: boolean;
}

export interface ChartLabels {
  imgAlt: string;
  showTable: string;
  tableCaption: string;
  columnLabel: string;
  columnTotal: string;
  empty: string;
  loading: string;
}

export const DEFAULT_CHART_WIDTH = 720;
export const DEFAULT_CHART_HEIGHT = 220;

/**
 * `D-382`: resolve the `{id}-summary` base without `useId` (server component).
 * Order: explicit `id` -> non-empty `data-testid` -> the constant `"chart"`.
 */
export function resolveChartId(id?: string, dataTestId?: string): string {
  if (id !== undefined && id.length > 0) return id;
  if (dataTestId !== undefined && dataTestId.length > 0) return dataTestId;
  return "chart";
}

/** Coerce a possibly missing series value to a finite number. */
export function chartValue(
  values: Record<string, number>,
  key: string
): number {
  const value = values[key];
  return typeof value === "number" && Number.isFinite(value) ? value : 0;
}

/** Evenly thinned label indexes, never dropping a column (max ~8 labels). */
export function chartLabelIndexes(length: number, max = 8): Set<number> {
  if (length <= max) {
    return new Set(Array.from({ length }, (_, index) => index));
  }
  const indexes = new Set<number>();
  for (let step = 0; step < max; step += 1) {
    indexes.add(Math.round((step * (length - 1)) / (max - 1)));
  }
  return indexes;
}
