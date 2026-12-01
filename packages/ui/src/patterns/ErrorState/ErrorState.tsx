"use client";

import {
  forwardRef,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { Button } from "../../primitives/Button/Button";
import "./ErrorState.css";

interface ErrorStateBaseProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "title" | "children"> {
  /** Required heading; the app supplies the error wording. */
  title: ReactNode;
  /** Supporting sentence (optional). */
  description?: ReactNode;
  /** Short server code (`eCommerce:…`) shown at 11px below the message. */
  code?: string;
  /** Extra points (never stack traces or internal URLs). */
  details?: string[];
  /** While true the retry button is disabled and marked busy. */
  retrying?: boolean;
  /** Label shown while `retrying`; falls back to `retryLabel`. */
  retryingLabel?: string;
}

/**
 * A retry button is only rendered when `onRetry` is set, and the type
 * requires its visible label at the same time (BR-37) so the package never
 * ships an unlabeled control.
 */
export type ErrorStateProps = ErrorStateBaseProps &
  (
    | { onRetry: () => void; retryLabel: string }
    | { onRetry?: undefined; retryLabel?: undefined }
  );

/**
 * Block-level error state (06 BR-17/BR-20/BR-37). The root announces as
 * `role="alert"` (which carries an implicit assertive `aria-live` region) so
 * the message is not confused with an empty state. Always distinct from
 * `EmptyState` and `PageSkeleton`.
 */
export const ErrorState = forwardRef<HTMLDivElement, ErrorStateProps>(
  function ErrorState(props, ref) {
    const {
      className,
      title,
      description,
      code,
      details,
      retrying = false,
      retryingLabel,
      onRetry,
      retryLabel,
      ...rest
    } = props;

    return (
      <div
        {...rest}
        ref={ref}
        role="alert"
        aria-busy={retrying || undefined}
        className={cn("ui-error-state", className)}
      >
        <div className="ui-error-state__title">{title}</div>
        {description ? (
          <p className="ui-error-state__description">{description}</p>
        ) : null}
        {code ? <p className="ui-error-state__code">{code}</p> : null}
        {details && details.length > 0 ? (
          <ul className="ui-error-state__details">
            {details.map((detail) => (
              <li key={detail} className="ui-error-state__detail">
                {detail}
              </li>
            ))}
          </ul>
        ) : null}
        {onRetry ? (
          <div className="ui-error-state__action">
            <Button
              type="button"
              variant="secondary"
              loading={retrying}
              labels={retryingLabel ? { loading: retryingLabel } : undefined}
              onClick={onRetry}
            >
              {retryLabel}
            </Button>
          </div>
        ) : null}
      </div>
    );
  }
);
