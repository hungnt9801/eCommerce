import { forwardRef, type HTMLAttributes, type ReactNode } from "react";

import { cn } from "../../lib/cn";
import "./Steps.css";

export type StepStatus = "complete" | "current" | "upcoming" | "error";

export interface StepItem {
  title: ReactNode;
  description?: ReactNode;
  status: StepStatus;
}

/** Screen-reader text per status — required (BR-38/§5). */
export interface StepsLabels {
  statusComplete: string;
  statusCurrent: string;
  statusUpcoming: string;
  statusError: string;
}

export interface StepsProps
  extends Omit<HTMLAttributes<HTMLOListElement>, "children" | "aria-label"> {
  /** Accessible name of the step list — required (BR-38/§5). */
  "aria-label": string;
  items: StepItem[];
  orientation?: "horizontal" | "vertical";
  labels: StepsLabels;
  /** Makes non-upcoming steps clickable; receives the step index and item. */
  onStepClick?: (index: number, item: StepItem) => void;
}

const STATUS_LABEL_KEY: Record<StepStatus, keyof StepsLabels> = {
  complete: "statusComplete",
  current: "statusCurrent",
  upcoming: "statusUpcoming",
  error: "statusError",
};

function CheckIcon() {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 12 12"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M2.5 6.5L5 9L9.5 3.5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function CrossIcon() {
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 12 12"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M3 3L9 9M9 3L3 9"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

/**
 * Step indicator only — it never holds form state (that is `Wizard`, WP-46).
 * Status is conveyed by icon + screen-reader text, never colour alone; the
 * current step carries `aria-current="step"` (BR-38).
 */
export const Steps = forwardRef<HTMLOListElement, StepsProps>(function Steps(
  { className, items, orientation = "horizontal", labels, onStepClick, ...rest },
  ref
) {
  return (
    <ol
      ref={ref}
      className={cn("ui-steps", `ui-steps--${orientation}`, className)}
      {...rest}
    >
      {items.map((item, index) => {
        const isCurrent = item.status === "current";
        const isUpcoming = item.status === "upcoming";

        return (
          <li
            key={index}
            className="ui-steps__item"
            data-status={item.status}
            aria-current={isCurrent ? "step" : undefined}
          >
            <span className="ui-steps__marker" aria-hidden="true">
              {item.status === "complete" ? (
                <CheckIcon />
              ) : item.status === "error" ? (
                <CrossIcon />
              ) : (
                <span className="ui-steps__number">{index + 1}</span>
              )}
            </span>
            <span className="ui-steps__body">
              {onStepClick ? (
                <button
                  type="button"
                  className="ui-steps__button"
                  disabled={isUpcoming}
                  onClick={() => onStepClick(index, item)}
                >
                  <span className="ui-steps__title">{item.title}</span>
                </button>
              ) : (
                <span className="ui-steps__title">{item.title}</span>
              )}
              {item.description ? (
                <span className="ui-steps__description">{item.description}</span>
              ) : null}
              <span className="ui-steps__status-sr">
                {" "}
                {labels[STATUS_LABEL_KEY[item.status]]}
              </span>
            </span>
          </li>
        );
      })}
    </ol>
  );
});
