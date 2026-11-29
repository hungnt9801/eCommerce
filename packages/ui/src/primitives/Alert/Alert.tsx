"use client";

import { forwardRef, type HTMLAttributes, type ReactNode } from "react";

import { cn } from "../../lib/cn";
import { IconButton } from "../IconButton/IconButton";
import "./Alert.css";

export type AlertTone = "info" | "success" | "warning" | "danger";

interface AlertBaseProps extends Omit<HTMLAttributes<HTMLDivElement>, "title"> {
  /** Semantic tone; picks the soft/on-soft pair and border (BR-32). */
  tone?: AlertTone;
  /** Short heading shown above the body. */
  title?: ReactNode;
  /** Leading icon, 20px box (size supplied by the caller, BR-32). */
  icon?: ReactNode;
  /** Trailing action slot. */
  actions?: ReactNode;
  children?: ReactNode;
}

/**
 * `labels.dismiss` is required at the type level whenever `onDismiss` is set
 * (BR-15/BR-32), so the close button can never ship unlabeled.
 */
export type AlertProps = AlertBaseProps &
  (
    | { onDismiss: () => void; labels: { dismiss: string } }
    | { onDismiss?: undefined; labels?: undefined }
  );

function CloseIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M4 4L12 12M12 4L4 12"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

/**
 * Inline banner. `danger`/`warning` announce as `role="alert"`; `info`/`success`
 * as `role="status"` (A-10). It never auto-dismisses — that is `Toast`'s job.
 */
export const Alert = forwardRef<HTMLDivElement, AlertProps>(function Alert(
  props,
  ref
) {
  const {
    className,
    tone = "info",
    title,
    icon,
    actions,
    children,
    onDismiss,
    labels,
    ...rest
  } = props;

  const role = tone === "danger" || tone === "warning" ? "alert" : "status";
  const dismissLabel = labels?.dismiss;

  return (
    <div
      {...rest}
      ref={ref}
      role={role}
      className={cn("ui-alert", `ui-alert--${tone}`, className)}
    >
      {icon ? (
        <span className="ui-alert__icon" aria-hidden="true">
          {icon}
        </span>
      ) : null}
      <div className="ui-alert__body">
        {title ? <div className="ui-alert__title">{title}</div> : null}
        {children ? <div className="ui-alert__content">{children}</div> : null}
      </div>
      {actions ? <div className="ui-alert__actions">{actions}</div> : null}
      {onDismiss && dismissLabel ? (
        <IconButton
          className="ui-alert__dismiss"
          size="sm"
          variant="ghost"
          aria-label={dismissLabel}
          onClick={onDismiss}
        >
          <CloseIcon />
        </IconButton>
      ) : null}
    </div>
  );
});
