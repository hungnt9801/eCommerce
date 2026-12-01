"use client";

import { useCallback, useRef } from "react";

import type { UiApiFailure } from "../../lib/api-failure";
import { useToast } from "../../primitives/Toast/Toast";
import "./useApiErrorToast.css";

/** Optional app-owned wording; the package hardcodes nothing. */
export interface ApiErrorToastLabels {
  /** Accessible name for the toast close button. */
  close?: string;
  /** Optional heading above the message. */
  errorTitle?: string;
}

export interface ApiErrorToastOptions {
  /**
   * Groups repeated occurrences of the same failure within one turn: showing
   * again with the same id replaces the previous toast instead of stacking a
   * second one. Off by default.
   */
  toastId?: string | number;
}

export interface ApiErrorToastShow {
  (failure: UiApiFailure, options?: ApiErrorToastOptions): void;
}

function pickMessage(failure: UiApiFailure): string | null {
  const formSummary = failure.formErrors.join(" · ");
  // Field errors already live next to their inputs (FormItem), so the toast
  // never repeats them — it carries the form-level summary only (BR-20).
  if (Object.keys(failure.fieldErrors).length > 0) {
    return formSummary.length > 0 ? formSummary : null;
  }
  if (formSummary.length > 0) return formSummary;
  return failure.message.length > 0 ? failure.message : null;
}

/**
 * Turns a normalised API failure into an `error` toast (06 BR-20). Only
 * non-field problems are toasted: when the failure carries nothing but field
 * errors the hook is a no-op, because `FormItem` already renders them. The
 * optional `code` is shown on its own 11px line; stack traces and internal
 * URLs are never rendered.
 */
export function useApiErrorToast(
  labels?: ApiErrorToastLabels
): ApiErrorToastShow {
  const { show, dismiss } = useToast();
  const activeRef = useRef(new Map<string | number, string | number>());

  const closeLabel = labels?.close;
  const errorTitle = labels?.errorTitle;

  return useCallback<ApiErrorToastShow>(
    (failure, options) => {
      const text = pickMessage(failure);
      if (text === null) return;

      const toastId = options?.toastId;

      const content = (
        <span className="ui-api-error-toast">
          {errorTitle ? (
            <span className="ui-api-error-toast__title">{errorTitle}</span>
          ) : null}
          <span className="ui-api-error-toast__message">{text}</span>
          {failure.code ? (
            <span className="ui-api-error-toast__code">{failure.code}</span>
          ) : null}
        </span>
      );

      let id: string | number = 0;
      id = show("error", content, {
        labels: closeLabel ? { close: closeLabel } : undefined,
        onClose: () => {
          if (toastId !== undefined && activeRef.current.get(toastId) === id) {
            activeRef.current.delete(toastId);
          }
        },
      });

      if (toastId !== undefined) {
        const previous = activeRef.current.get(toastId);
        if (previous !== undefined && previous !== id) {
          dismiss(previous);
        }
        activeRef.current.set(toastId, id);
      }
    },
    [closeLabel, dismiss, errorTitle, show]
  );
}
