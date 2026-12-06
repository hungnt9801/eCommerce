"use client";

import {
  forwardRef,
  type HTMLAttributes,
  type MouseEvent,
} from "react";

import { cn } from "../../lib/cn";
import { Alert } from "../../primitives/Alert/Alert";
import { getFormFieldId } from "../FormItem/FormItem";
import "./FormErrorSummary.css";

export interface FormErrorSummaryItem {
  /** RHF field path; resolves to the control id through `getFormFieldId`. */
  name: string;
  message: string;
}

export interface FormErrorSummaryLabels {
  /** Heading announced with `role="alert"`; required. */
  summaryTitle: string;
  /** Optional sentence for the hidden remainder count. */
  summaryMore?: (remaining: number) => string;
}

export interface FormErrorSummaryProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "title" | "children"> {
  errors: FormErrorSummaryItem[];
  labels: FormErrorSummaryLabels;
  /** Visible rows before the "and N more" line (default 5). */
  maxVisible?: number;
}

function focusField(name: string): void {
  if (typeof document === "undefined") return;
  const byId = document.getElementById(getFormFieldId(name));
  if (byId instanceof HTMLElement) {
    byId.focus();
    return;
  }
  const byName = document.getElementsByName(name)[0];
  if (byName instanceof HTMLElement) byName.focus();
}

/**
 * Summary of form errors placed at the top of a form (06 BR-08/§3.2.3). It
 * announces as `role="alert"` and each item is a button that moves focus to the
 * offending control. It is not a page-level error state.
 */
export const FormErrorSummary = forwardRef<HTMLDivElement, FormErrorSummaryProps>(
  function FormErrorSummary(
    { errors, labels, maxVisible = 5, className, ...rest },
    ref
  ) {
    if (errors.length === 0) return null;

    const visible = errors.slice(0, Math.max(1, maxVisible));
    const remaining = errors.length - visible.length;

    const handleFocus = (event: MouseEvent<HTMLButtonElement>, name: string) => {
      event.preventDefault();
      focusField(name);
    };

    return (
      <div ref={ref} className={cn("ui-form-error-summary", className)} {...rest}>
        <Alert tone="danger" title={labels.summaryTitle}>
          <ul className="ui-form-error-summary__list">
            {visible.map((error) => (
              <li key={`${error.name}:${error.message}`} className="ui-form-error-summary__item">
                <button
                  type="button"
                  className="ui-form-error-summary__link"
                  onClick={(event) => handleFocus(event, error.name)}
                >
                  {error.message}
                </button>
              </li>
            ))}
          </ul>
          {remaining > 0 && labels.summaryMore ? (
            <p className="ui-form-error-summary__more">
              {labels.summaryMore(remaining)}
            </p>
          ) : null}
        </Alert>
      </div>
    );
  }
);
