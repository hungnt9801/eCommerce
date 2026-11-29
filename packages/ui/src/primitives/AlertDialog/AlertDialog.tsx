"use client";

import {
  forwardRef,
  type ComponentPropsWithoutRef,
  type ReactNode,
} from "react";
import { AlertDialog as RadixAlertDialog } from "radix-ui";

import { cn } from "../../lib/cn";
import { Button } from "../Button/Button";
import "./AlertDialog.css";

export type AlertDialogTone = "danger" | "default";

export interface AlertDialogProps
  extends Omit<
    ComponentPropsWithoutRef<typeof RadixAlertDialog.Content>,
    "children" | "title"
  > {
  /** Controlled open state (Radix). */
  open?: boolean;
  /** Uncontrolled initial open state (Radix). */
  defaultOpen?: boolean;
  /** Open state change callback (Radix). */
  onOpenChange?: (open: boolean) => void;
  /** Optional trigger element rendered with `asChild`. */
  trigger?: ReactNode;
  /** Heading — **required** (BR-24). */
  title: ReactNode;
  /** Body text — **required** (BR-24). */
  description: ReactNode;
  /** Confirm/cancel labels — **required** (BR-24/D-353). */
  labels: { confirm: ReactNode; cancel: ReactNode };
  /** Confirm handler; the primitive never calls APIs itself. */
  onConfirm?: () => void;
  /** Confirm button tone (default "danger"). */
  tone?: AlertDialogTone;
  /** Extra body content. */
  children?: ReactNode;
}

/**
 * AlertDialog on Radix for destructive / irreversible actions. Radix supplies
 * `role="alertdialog"`, focus trap, scroll lock and focus return; overlay
 * clicks never dismiss it. Focus moves to **Cancel** on open (safe choice) and
 * `Esc` closes without confirming. `title`, `description` and both labels are
 * required at the type level (BR-24; §3.3.5/BR-09).
 */
export const AlertDialog = forwardRef<HTMLDivElement, AlertDialogProps>(
  function AlertDialog(
    {
      open,
      defaultOpen,
      onOpenChange,
      trigger,
      title,
      description,
      labels,
      onConfirm,
      tone = "danger",
      children,
      className,
      ...rest
    },
    ref
  ) {
    return (
      <RadixAlertDialog.Root
        open={open}
        defaultOpen={defaultOpen}
        onOpenChange={onOpenChange}
      >
        {trigger ? (
          <RadixAlertDialog.Trigger asChild>{trigger}</RadixAlertDialog.Trigger>
        ) : null}
        <RadixAlertDialog.Portal>
          <RadixAlertDialog.Overlay className="ui-alert-dialog__overlay" />
          <RadixAlertDialog.Content
            ref={ref}
            className={cn("ui-alert-dialog", className)}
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
            {children != null ? (
              <div className="ui-alert-dialog__body">{children}</div>
            ) : null}
            <div className="ui-alert-dialog__footer">
              <RadixAlertDialog.Cancel asChild>
                <Button variant="secondary">{labels.cancel}</Button>
              </RadixAlertDialog.Cancel>
              <RadixAlertDialog.Action asChild>
                <Button
                  variant={tone === "danger" ? "danger" : "primary"}
                  onClick={onConfirm}
                >
                  {labels.confirm}
                </Button>
              </RadixAlertDialog.Action>
            </div>
          </RadixAlertDialog.Content>
        </RadixAlertDialog.Portal>
      </RadixAlertDialog.Root>
    );
  }
);
