"use client";

import {
  forwardRef,
  useEffect,
  useId,
  useRef,
  useState,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { AlertDialog as RadixAlertDialog } from "radix-ui";

import { cn } from "../../lib/cn";
import { Alert } from "../../primitives/Alert/Alert";
import { Button } from "../../primitives/Button/Button";
import { Input } from "../../primitives/Input/Input";
import { Label } from "../../primitives/Label/Label";
import "../../primitives/AlertDialog/AlertDialog.css";
import "./ConfirmDialog.css";

export type ConfirmDialogTone = "danger" | "default";

export interface ConfirmDialogLabels {
  /** Confirm button text — **required** (BR-37). */
  confirm: ReactNode;
  /** Cancel button text — **required** (BR-37). */
  cancel: ReactNode;
  /**
   * Label for the typed-text field, receives the exact string to type.
   * Required at the type level whenever `requireTypedText` is set (BR-19/BR-37).
   */
  typeToConfirm?: (text: string) => ReactNode;
  /** Shown under the field while the typed text does not match. */
  confirmMismatch?: ReactNode;
}

interface ConfirmDialogBaseProps
  extends Omit<
    ComponentPropsWithoutRef<typeof RadixAlertDialog.Content>,
    "children" | "title"
  > {
  /** Controlled open state (Radix). */
  open?: boolean;
  /** Open state change callback; also fires on Escape and Cancel (Radix). */
  onOpenChange?: (open: boolean) => void;
  /** Heading — **required** (BR-37). */
  title: ReactNode;
  /** Body text — **required** (BR-37). */
  description: ReactNode;
  /** Confirm/cancel labels — **required** (BR-37/D-353). */
  labels: ConfirmDialogLabels;
  /** Confirm button tone (default `"danger"`). */
  tone?: ConfirmDialogTone;
  /**
   * When set, a labeled field is rendered and the confirm button stays
   * **disabled** until the typed text matches exactly (case sensitive).
   */
  requireTypedText?: string;
  /**
   * Confirm handler. A returned promise turns the confirm button into
   * `loading` + `aria-busy` and blocks double activation; a rejection keeps the
   * dialog open so the caller can pass `error`.
   */
  onConfirm?: () => void | Promise<void>;
  /** Called once when the user cancels via the button or Escape. */
  onCancel?: () => void;
  /** External pending state (e.g. the caller owns the request). */
  pending?: boolean;
  /** Confirmation failure shown inside the dialog as a danger `Alert`. */
  error?: ReactNode;
}

/**
 * A typed-text requirement is only meaningful with its translated label, so the
 * label is required at the type level together with `requireTypedText` (BR-37).
 */
export type ConfirmDialogProps = ConfirmDialogBaseProps &
  (
    | {
        requireTypedText: string;
        labels: ConfirmDialogLabels & {
          typeToConfirm: (text: string) => ReactNode;
        };
      }
    | { requireTypedText?: undefined; labels: ConfirmDialogLabels }
  );

function isPromise(value: unknown): value is Promise<void> {
  return (
    typeof value === "object" &&
    value !== null &&
    typeof (value as Promise<void>).then === "function"
  );
}

/**
 * Destructive confirmation built on the `AlertDialog` primitive contract
 * (06 BR-19/BR-23): it reuses the same Radix `AlertDialog` parts and the
 * `ui-alert-dialog*` shell styles, so focus lands on **Cancel**, Escape cancels,
 * overlay clicks never dismiss it and focus returns to the element that opened
 * it. The primitive's fixed footer cannot express `disabled`/`loading` on the
 * confirm action, so the footer is rendered here instead of extending the
 * already-shipped primitive (BR-35).
 */
export const ConfirmDialog = forwardRef<HTMLDivElement, ConfirmDialogProps>(
  function ConfirmDialog(props, ref) {
    const {
      open,
      onOpenChange,
      title,
      description,
      labels,
      tone = "danger",
      requireTypedText,
      onConfirm,
      onCancel,
      pending = false,
      error,
      className,
      onOpenAutoFocus,
      onCloseAutoFocus,
      onEscapeKeyDown,
      ...rest
    } = props;

    const [typed, setTyped] = useState("");
    const [submitting, setSubmitting] = useState(false);
    const previousFocusRef = useRef<HTMLElement | null>(null);
    const inputId = useId();
    const mismatchId = useId();

    const busy = pending || submitting;
    const typedMismatch =
      requireTypedText !== undefined && typed !== requireTypedText;
    const mismatch =
      requireTypedText !== undefined &&
      typed.length > 0 &&
      typed !== requireTypedText;
    const confirmDisabled = busy || typedMismatch;

    // Clear the typed value and the internal pending flag between openings.
    useEffect(() => {
      if (!open) {
        setTyped("");
        setSubmitting(false);
      }
    }, [open]);

    const requestClose = () => {
      setTyped("");
      setSubmitting(false);
      onOpenChange?.(false);
    };

    const handleConfirm = () => {
      if (confirmDisabled) return;

      let result: void | Promise<void>;
      try {
        result = onConfirm?.();
      } catch {
        // Stay open; the caller reports the failure through `error`.
        return;
      }

      if (isPromise(result)) {
        setSubmitting(true);
        result.then(
          () => {
            setSubmitting(false);
            requestClose();
          },
          () => {
            // Stay open (`error` prop) and re-enable the confirm action.
            setSubmitting(false);
          }
        );
        return;
      }

      requestClose();
    };

    const handleCancel = () => {
      onCancel?.();
    };

    const handleEscape: NonNullable<
      ComponentPropsWithoutRef<typeof RadixAlertDialog.Content>["onEscapeKeyDown"]
    > = (event) => {
      onEscapeKeyDown?.(event);
      if (!event.defaultPrevented) onCancel?.();
    };

    // Radix focuses `Cancel` on open; record what had focus so it can be
    // restored on close even though this dialog has no Trigger part (BR-23).
    const handleOpenAutoFocus: NonNullable<
      ComponentPropsWithoutRef<typeof RadixAlertDialog.Content>["onOpenAutoFocus"]
    > = (event) => {
      previousFocusRef.current =
        document.activeElement instanceof HTMLElement
          ? document.activeElement
          : null;
      onOpenAutoFocus?.(event);
    };

    const handleCloseAutoFocus: NonNullable<
      ComponentPropsWithoutRef<typeof RadixAlertDialog.Content>["onCloseAutoFocus"]
    > = (event) => {
      event.preventDefault();
      previousFocusRef.current?.focus();
      previousFocusRef.current = null;
      onCloseAutoFocus?.(event);
    };

    return (
      <RadixAlertDialog.Root open={open} onOpenChange={onOpenChange}>
        <RadixAlertDialog.Portal>
          <RadixAlertDialog.Overlay className="ui-alert-dialog__overlay" />
          <RadixAlertDialog.Content
            ref={ref}
            className={cn("ui-alert-dialog", "ui-confirm-dialog", className)}
            onOpenAutoFocus={handleOpenAutoFocus}
            onCloseAutoFocus={handleCloseAutoFocus}
            onEscapeKeyDown={handleEscape}
            {...rest}
          >
            <div className="ui-alert-dialog__heading">
              <RadixAlertDialog.Title className="ui-alert-dialog__title">
                {title}
              </RadixAlertDialog.Title>
              <RadixAlertDialog.Description className="ui-alert-dialog__description">
                {description}
              </RadixAlertDialog.Description>
            </div>

            {requireTypedText !== undefined || error != null ? (
              <div className="ui-alert-dialog__body ui-confirm-dialog__body">
                {requireTypedText !== undefined ? (
                  <div className="ui-confirm-dialog__field">
                    <Label htmlFor={inputId}>
                      {labels.typeToConfirm?.(requireTypedText) ??
                        requireTypedText}
                    </Label>
                    <Input
                      id={inputId}
                      value={typed}
                      onChange={(event) => setTyped(event.target.value)}
                      invalid={mismatch}
                      aria-describedby={mismatch ? mismatchId : undefined}
                      autoComplete="off"
                      spellCheck={false}
                    />
                    {mismatch && labels.confirmMismatch != null ? (
                      <p
                        id={mismatchId}
                        role="alert"
                        className="ui-confirm-dialog__mismatch"
                      >
                        {labels.confirmMismatch}
                      </p>
                    ) : null}
                  </div>
                ) : null}
                {error != null ? <Alert tone="danger">{error}</Alert> : null}
              </div>
            ) : null}

            <div className="ui-alert-dialog__footer">
              <RadixAlertDialog.Cancel asChild>
                <Button variant="secondary" onClick={handleCancel}>
                  {labels.cancel}
                </Button>
              </RadixAlertDialog.Cancel>
              <Button
                variant={tone === "danger" ? "danger" : "primary"}
                loading={busy}
                disabled={confirmDisabled}
                onClick={handleConfirm}
              >
                {labels.confirm}
              </Button>
            </div>
          </RadixAlertDialog.Content>
        </RadixAlertDialog.Portal>
      </RadixAlertDialog.Root>
    );
  }
);
