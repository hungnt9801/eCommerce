import type { CSSProperties, HTMLAttributes, ReactNode } from "react";

import { cn } from "../../lib/cn";
import "./PrintPreview.css";

/**
 * Paper frame for printable documents (`UI-49`, BR-16/BR-17, `D-378`).
 *
 * Server component: no client directive, no effects, no browser globals.
 * Printing is a `@media print` concern plus the caller's own print button. The toolbar lives
 * in `.ui-print-preview__toolbar`, which is hidden in print while staying in
 * the DOM.
 */

export type PrintPreviewWidth = "receipt" | "a4" | number;

export interface PrintPreviewLabels {
  /** Accessible name for the toolbar region (`aria-label`). */
  toolbar: string;
}

export interface PrintPreviewProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  children: ReactNode;
  /** Toolbar controls (print/close); hidden by the print stylesheet. */
  actions?: ReactNode;
  /** `receipt` = 380px, `a4` = 210×297mm, or an explicit pixel width. */
  width?: PrintPreviewWidth;
  labels: PrintPreviewLabels;
}

function widthData(width: PrintPreviewWidth | undefined): string | undefined {
  if (width === undefined) return undefined;
  return typeof width === "number" ? "custom" : width;
}

export function PrintPreview({
  children,
  actions,
  width,
  labels,
  className,
  ...rest
}: PrintPreviewProps) {
  const paperStyle: CSSProperties | undefined =
    typeof width === "number" ? { width } : undefined;

  return (
    <div
      className={cn("ui-print-preview", className)}
      data-width={widthData(width)}
      {...rest}
    >
      {actions !== undefined && actions !== null ? (
        <div
          className="ui-print-preview__toolbar"
          role="toolbar"
          aria-label={labels.toolbar}
        >
          {actions}
        </div>
      ) : null}
      <div className="ui-print-preview__paper" style={paperStyle}>
        {children}
      </div>
    </div>
  );
}
