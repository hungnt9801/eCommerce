import type { HTMLAttributes, ReactNode } from "react";

import { cn } from "../../lib/cn";
import "./PrintTemplate.css";

/**
 * Document body for printable pages (`UI-49`, BR-16/BR-17, `D-378`).
 *
 * Server component: no client hooks, no canvas. The document is plain semantic
 * HTML (headings, `dl`, `table`, `footer`) so it prints without JavaScript.
 * `barcodeSlot` / `qrSlot` are empty by default — `U49-3` does not ship a
 * barcode/QR generator (`D-376`).
 */

export type PrintTemplateWidth = "receipt" | "a4" | number;

export interface PrintTemplateProps
  extends Omit<HTMLAttributes<HTMLElement>, "children"> {
  children: ReactNode;
  /** `a4` adds `break-after: page` to the document. */
  width?: PrintTemplateWidth;
  /** Reserved slot for a future barcode; renders nothing when omitted. */
  barcodeSlot?: ReactNode;
  /** Reserved slot for a future QR code; renders nothing when omitted. */
  qrSlot?: ReactNode;
}

export interface PrintHeaderProps {
  title: ReactNode;
  subtitle?: ReactNode;
  /** Bill variant: 16px/600 title (`§3.7`). */
  compact?: boolean;
}

export interface PrintMetaItem {
  label: ReactNode;
  value: ReactNode;
}

export interface PrintMetaProps {
  items: PrintMetaItem[];
  columns?: 2 | 3;
}

export type PrintLineAlign = "left" | "center" | "right";

export interface PrintLineColumn {
  key: string;
  label: ReactNode;
  /** Numeric columns are right-aligned and tabular by default. */
  align?: PrintLineAlign;
}

export type PrintLineRow = Record<string, ReactNode>;

export interface PrintLinesLabels {
  caption?: ReactNode;
  empty?: ReactNode;
}

export interface PrintLinesProps {
  columns: PrintLineColumn[];
  rows: PrintLineRow[];
  /** Total rows rendered in `<tfoot>`. */
  footerRows?: PrintLineRow[];
  labels: PrintLinesLabels;
}

export interface PrintTotalRow {
  label: ReactNode;
  value: ReactNode;
  /** `strong` = the amount due row (13px/600). */
  strong?: boolean;
}

export interface PrintTotalsProps {
  rows: PrintTotalRow[];
}

export interface PrintSignaturesProps {
  roles: string[];
}

export interface PrintNoteProps {
  children: ReactNode;
}

export interface PrintFooterProps {
  children: ReactNode;
}

export function PrintHeader({
  title,
  subtitle,
  compact = false,
}: PrintHeaderProps) {
  return (
    <header
      className={cn(
        "ui-print-template__header",
        compact && "ui-print-template__header--compact"
      )}
    >
      <h1 className="ui-print-template__title">{title}</h1>
      {subtitle !== undefined && subtitle !== null ? (
        <p className="ui-print-template__subtitle">{subtitle}</p>
      ) : null}
    </header>
  );
}

export function PrintMeta({ items, columns = 2 }: PrintMetaProps) {
  return (
    <dl className="ui-print-template__meta" data-columns={columns}>
      {items.map((item, index) => (
        <div className="ui-print-template__meta-row" key={index}>
          <dt className="ui-print-template__meta-label">{item.label}</dt>
          <dd className="ui-print-template__meta-value">{item.value}</dd>
        </div>
      ))}
    </dl>
  );
}

export function PrintLines({
  columns,
  rows,
  footerRows,
  labels,
}: PrintLinesProps) {
  return (
    <div className="ui-print-template__lines">
      <table className="ui-print-template__table">
        {labels.caption ? (
          <caption className="ui-print-template__caption">
            {labels.caption}
          </caption>
        ) : null}
        <thead>
          <tr>
            {columns.map((column) => (
              <th
                key={column.key}
                scope="col"
                data-align={column.align ?? "left"}
              >
                {column.label}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.length === 0 && labels.empty ? (
            <tr>
              <td className="ui-print-template__empty" colSpan={columns.length}>
                {labels.empty}
              </td>
            </tr>
          ) : (
            rows.map((row, rowIndex) => (
              <tr key={rowIndex}>
                {columns.map((column) => (
                  <td key={column.key} data-align={column.align ?? "left"}>
                    {row[column.key]}
                  </td>
                ))}
              </tr>
            ))
          )}
        </tbody>
        {footerRows && footerRows.length > 0 ? (
          <tfoot>
            {footerRows.map((row, rowIndex) => (
              <tr key={rowIndex}>
                {columns.map((column) => (
                  <td key={column.key} data-align={column.align ?? "left"}>
                    {row[column.key]}
                  </td>
                ))}
              </tr>
            ))}
          </tfoot>
        ) : null}
      </table>
    </div>
  );
}

export function PrintTotals({ rows }: PrintTotalsProps) {
  return (
    <dl className="ui-print-template__totals">
      {rows.map((row, index) => (
        <div
          key={index}
          className={cn(
            "ui-print-template__total",
            row.strong && "ui-print-template__total--strong"
          )}
        >
          <dt className="ui-print-template__total-label">{row.label}</dt>
          <dd className="ui-print-template__total-value">{row.value}</dd>
        </div>
      ))}
    </dl>
  );
}

export function PrintSignatures({ roles }: PrintSignaturesProps) {
  return (
    <ul className="ui-print-template__signatures">
      {roles.map((role) => (
        <li className="ui-print-template__signature" key={role}>
          <span
            className="ui-print-template__signature-space"
            aria-hidden="true"
          />
          <span className="ui-print-template__signature-role">{role}</span>
        </li>
      ))}
    </ul>
  );
}

export function PrintNote({ children }: PrintNoteProps) {
  return <div className="ui-print-template__note">{children}</div>;
}

export function PrintFooter({ children }: PrintFooterProps) {
  return <footer className="ui-print-template__footer">{children}</footer>;
}

function PrintTemplateRoot({
  children,
  width,
  barcodeSlot,
  qrSlot,
  className,
  ...rest
}: PrintTemplateProps) {
  const hasCodes = barcodeSlot !== undefined || qrSlot !== undefined;

  return (
    <section
      className={cn("ui-print-template", className)}
      data-width={typeof width === "number" ? "custom" : width}
      {...rest}
    >
      {children}
      {hasCodes ? (
        <div className="ui-print-template__codes">
          {barcodeSlot}
          {qrSlot}
        </div>
      ) : null}
    </section>
  );
}

/**
 * `PrintTemplate` with its document blocks as static members, so callers read
 * `<PrintTemplate.Header />`, `<PrintTemplate.Lines />`, … (`§6.6`).
 */
export const PrintTemplate = Object.assign(PrintTemplateRoot, {
  Header: PrintHeader,
  Meta: PrintMeta,
  Lines: PrintLines,
  Totals: PrintTotals,
  Signatures: PrintSignatures,
  Note: PrintNote,
  Footer: PrintFooter,
});
