/**
 * Pure CSV helpers for `ExportButton` (`UI-45`, BR-20). No React, no DOM:
 * the serialiser is unit-tested on its own and reused by the component.
 *
 * Format is fixed v1 (BR-20/§3.12): UTF-8 BOM, `;` separator, CRLF line ends,
 * every cell wrapped in double quotes with inner quotes doubled. This is the
 * "Excel opens it directly" profile; `.xlsx` is out of scope (§6.15.4).
 */

/** UTF-8 byte-order mark Excel needs to read Vietnamese diacritics correctly. */
export const CSV_BOM = "﻿";

/** Column definition used by the serialiser; `csvValue` returns a raw value. */
export interface CsvColumn<Row> {
  key: string;
  label: string;
  /** Raw value (no currency symbol, `dd/MM/YYYY`, 3 qty decimals — §5.3). */
  csvValue: (row: Row) => string;
}

/** Quotes every cell and doubles embedded quotes (BR-20). */
export function escapeCsvCell(value: string): string {
  return `"${String(value).replace(/"/g, '""')}"`;
}

/** Joins already-shaped cells into a `;`/CRLF document (no BOM). */
export function serializeCsv(rows: string[][]): string {
  return rows.map((row) => row.map(escapeCsvCell).join(";")).join("\r\n");
}

/**
 * Builds the full file: BOM + header + body + trailing CRLF.
 * Values are escaped verbatim — the pattern never formats business data.
 */
export function buildCsv<Row>(columns: CsvColumn<Row>[], rows: Row[]): string {
  const lines: string[][] = [
    columns.map((column) => column.label),
    ...rows.map((row) => columns.map((column) => column.csvValue(row) ?? "")),
  ];
  return `${CSV_BOM}${serializeCsv(lines)}\r\n`;
}
