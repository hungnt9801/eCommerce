import type { HTMLAttributes } from "react";

import { cn } from "../../lib/cn";
import {
  Table,
  TableBody,
  TableCaption,
  TableCell,
  TableContainer,
  TableFooter,
  TableHead,
  TableHeader,
  TableRow,
} from "../../primitives/Table/Table";
import { chartValue, type ChartRow, type ChartSeries } from "./chart-types";
import "./Chart.css";

export interface ChartTableLabels {
  caption: string;
  columnLabel: string;
  columnTotal: string;
}

export interface ChartTableProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  data: ChartRow[];
  series: ChartSeries[];
  labels: ChartTableLabels;
  /** Runs on the server; only formatted strings cross into the client `Table`. */
  formatValue?: (value: number) => string;
  showTotal?: boolean;
}

/**
 * Accessible table alternative for a chart (A-17/BR-14). It is a server
 * component: `formatValue` is called here, and the client `Table` receives
 * plain strings only — no function crosses the RSC/client boundary.
 */
export function ChartTable({
  data,
  series,
  labels,
  formatValue = String,
  showTotal = true,
  className,
  ...rest
}: ChartTableProps) {
  const totals = series.map((entry) =>
    data.reduce((sum, row) => sum + chartValue(row.values, entry.key), 0)
  );
  const grandTotal = totals.reduce((sum, value) => sum + value, 0);

  return (
    <div className={cn("ui-chart__table", className)} {...rest}>
      <TableContainer>
        <Table density="compact">
          <TableCaption>{labels.caption}</TableCaption>
          <TableHeader>
            <TableRow>
              <TableHead>{labels.columnLabel}</TableHead>
              {series.map((entry) => (
                <TableHead key={entry.key} numeric>
                  {entry.name}
                </TableHead>
              ))}
              {showTotal ? (
                <TableHead numeric>{labels.columnTotal}</TableHead>
              ) : null}
            </TableRow>
          </TableHeader>
          <TableBody>
            {data.map((row, rowIndex) => {
              const rowTotal = series.reduce(
                (sum, entry) => sum + chartValue(row.values, entry.key),
                0
              );
              return (
                <TableRow key={`${row.label}-${rowIndex}`}>
                  <TableHead scope="row">{row.label}</TableHead>
                  {series.map((entry) => (
                    <TableCell key={entry.key} numeric>
                      {formatValue(chartValue(row.values, entry.key))}
                    </TableCell>
                  ))}
                  {showTotal ? (
                    <TableCell numeric>{formatValue(rowTotal)}</TableCell>
                  ) : null}
                </TableRow>
              );
            })}
          </TableBody>
          {showTotal && data.length > 0 ? (
            <TableFooter>
              <TableRow>
                <TableHead scope="row">{labels.columnTotal}</TableHead>
                {series.map((entry, index) => (
                  <TableCell key={entry.key} numeric>
                    {formatValue(totals[index])}
                  </TableCell>
                ))}
                <TableCell numeric>{formatValue(grandTotal)}</TableCell>
              </TableRow>
            </TableFooter>
          ) : null}
        </Table>
      </TableContainer>
    </div>
  );
}
