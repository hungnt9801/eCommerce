"use client";

import {
  createContext,
  forwardRef,
  useContext,
  useEffect,
  useRef,
  useState,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { Alert } from "../../primitives/Alert/Alert";
import { Button } from "../../primitives/Button/Button";
import { Card } from "../../primitives/Card/Card";
import {
  Steps,
  type StepItem,
  type StepsLabels,
} from "../../primitives/Steps/Steps";
import "./Wizard.css";

/** One step in the indicator; `id` is the value exchanged with `current`. */
export interface WizardStepDef {
  id: string;
  title: ReactNode;
  description?: ReactNode;
}

/**
 * Display strings (`D-353`). The six documented keys are **required**; the two
 * accessibility-only slots stay optional and are passed straight to `Steps`
 * (BR-38). The package never holds wording of its own.
 */
export interface WizardLabels {
  next: string;
  back: string;
  submit: string;
  cancel: string;
  /** 1-based `Bước {i}/{n}` announcement. */
  stepOf: (index: number, total: number) => string;
  /** `Alert` heading shown when `stepErrors[current]` is set. */
  stepError: ReactNode;
  /** Accessible name of the step list; defaults to `stepOf(1, total)`. */
  stepsAriaLabel?: string;
  /** Screen-reader status text of the `Steps` primitive. */
  stepStatus?: StepsLabels;
}

export interface WizardProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onSubmit" | "onCancel"> {
  /** Step definitions — **required** (BR-28/BR-37). */
  steps: WizardStepDef[];
  /** Controlled active step id. */
  current: string;
  /** Emitted when the user moves to another step (never changes the URL). */
  onStepChange?: (id: string) => void;
  /** Sync/async gate for `Tiếp`; a rejected promise keeps the step. */
  canGoNext?: (id: string) => boolean | Promise<boolean>;
  /** Last-step action; a returned promise keeps `Hoàn tất` in `loading`. */
  onSubmit?: () => void | Promise<void>;
  /** Called by the ghost `Huỷ` action. */
  onCancel?: () => void;
  /** Per-step error message; renders a danger `Alert` at the top of the step. */
  stepErrors?: Record<string, string>;
  /** Labels — **required** (BR-37/D-353). */
  labels: WizardLabels;
  /** Allows clicking non-upcoming steps in the indicator (default `false`). */
  allowStepClick?: boolean;
}

interface WizardContextValue {
  current: string;
}

const WizardContext = createContext<WizardContextValue | null>(null);

/** Status text fallback: the step title itself stays the visible/source text. */
const EMPTY_STEP_LABELS: StepsLabels = {
  statusComplete: "",
  statusCurrent: "",
  statusUpcoming: "",
  statusError: "",
};

export interface WizardStepProps extends HTMLAttributes<HTMLDivElement> {
  /** Step id; the step is shown while `Wizard.current` equals it. */
  id: string;
}

/**
 * A step body. It is **always rendered** (just `hidden` when inactive) so the
 * caller's `useForm` fields keep their DOM and values while another step is
 * visible — the component owns no form state (BR-28).
 */
export const WizardStep = forwardRef<HTMLDivElement, WizardStepProps>(
  function WizardStep({ id, className, children, ...rest }, ref) {
    const context = useContext(WizardContext);
    const active = context === null || context.current === id;

    return (
      <div
        {...rest}
        ref={ref}
        className={cn("ui-wizard__step", className)}
        data-step={id}
        hidden={!active}
      >
        {children}
      </div>
    );
  }
);

/**
 * Multi-step shell (06 §3.5.4/BR-28): step indicator + one `Card` body +
 * footer. The wizard is **controlled** — `current`/`onStepChange` decide which
 * step is visible and the app keeps one `useForm` outside the steps
 * (`shouldUnregister: false`). It never validates, submits an API or touches
 * the URL; `canGoNext` and `onSubmit` are single-flight so a double click
 * cannot advance twice.
 */
export const Wizard = forwardRef<HTMLDivElement, WizardProps>(function Wizard(
  {
    steps,
    current,
    onStepChange,
    canGoNext,
    onSubmit,
    onCancel,
    stepErrors,
    labels,
    allowStepClick = false,
    className,
    children,
    "aria-label": ariaLabel,
    ...rest
  },
  ref
) {
  const activeIndex = Math.max(
    0,
    steps.findIndex((step) => step.id === current)
  );
  const activeStep: WizardStepDef | undefined = steps[activeIndex];
  const total = steps.length;
  const isLast = activeIndex >= total - 1;

  const [nextPending, setNextPending] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const nextInFlight = useRef(false);
  const submitInFlight = useRef(false);
  const titleRef = useRef<HTMLHeadingElement>(null);
  const previousCurrent = useRef(current);

  // Focus the step title on every step change (never on first mount, so
  // loading a page does not jump).
  useEffect(() => {
    if (previousCurrent.current === current) return;
    previousCurrent.current = current;
    titleRef.current?.focus();
  }, [current]);

  const handleBack = () => {
    const previous = steps[activeIndex - 1];
    if (previous) onStepChange?.(previous.id);
  };

  const handleNext = async () => {
    if (nextInFlight.current || isLast) return;
    const next = steps[activeIndex + 1];
    if (!next) return;

    const gate = canGoNext;
    if (!gate) {
      onStepChange?.(next.id);
      return;
    }

    nextInFlight.current = true;
    setNextPending(true);
    try {
      const allowed = await gate(current);
      if (allowed) onStepChange?.(next.id);
    } catch {
      // A rejected gate keeps the user on the current step.
    } finally {
      nextInFlight.current = false;
      setNextPending(false);
    }
  };

  const handleSubmit = async () => {
    if (submitInFlight.current) return;
    const submit = onSubmit;
    if (!submit) return;

    submitInFlight.current = true;
    setSubmitting(true);
    try {
      await submit();
    } catch {
      // The caller reports failures through `stepErrors`.
    } finally {
      submitInFlight.current = false;
      setSubmitting(false);
    }
  };

  const handleStepClick = allowStepClick
    ? (index: number) => {
        const target = steps[index];
        if (target && target.id !== current) onStepChange?.(target.id);
      }
    : undefined;

  const items: StepItem[] = steps.map((step, index) => ({
    title: step.title,
    description: step.description,
    status: stepErrors?.[step.id]
      ? "error"
      : index < activeIndex
        ? "complete"
        : index === activeIndex
          ? "current"
          : "upcoming",
  }));

  const currentError = stepErrors?.[current];
  const busy = nextPending || submitting;

  return (
    <WizardContext.Provider value={{ current }}>
      <div
        {...rest}
        ref={ref}
        className={cn("ui-wizard", className)}
        data-current={current}
        aria-label={ariaLabel}
        aria-busy={busy || undefined}
      >
        <Steps
          className="ui-wizard__steps"
          items={items}
          orientation="horizontal"
          aria-label={
            labels.stepsAriaLabel ?? labels.stepOf(1, Math.max(1, total))
          }
          labels={labels.stepStatus ?? EMPTY_STEP_LABELS}
          onStepClick={handleStepClick}
        />

        <Card className="ui-wizard__content">
          <div className="ui-wizard__heading">
            <h2
              ref={titleRef}
              className="ui-wizard__title"
              tabIndex={-1}
              data-testid="ui-wizard-title"
            >
              {activeStep?.title}
            </h2>
            {activeStep?.description ? (
              <p className="ui-wizard__description">
                {activeStep.description}
              </p>
            ) : null}
          </div>

          {currentError ? (
            <Alert tone="danger" title={labels.stepError}>
              {currentError}
            </Alert>
          ) : null}

          <div className="ui-wizard__body">{children}</div>
        </Card>

        <div className="ui-wizard__footer">
          <div className="ui-wizard__footer-start">
            {onCancel ? (
              <Button variant="ghost" onClick={onCancel}>
                {labels.cancel}
              </Button>
            ) : null}
            {activeIndex > 0 ? (
              <Button variant="secondary" onClick={handleBack}>
                {labels.back}
              </Button>
            ) : null}
          </div>
          <div className="ui-wizard__footer-end">
            {isLast ? (
              <Button
                variant="primary"
                loading={submitting}
                onClick={() => {
                  void handleSubmit();
                }}
              >
                {labels.submit}
              </Button>
            ) : (
              <Button
                variant="primary"
                loading={nextPending}
                onClick={() => {
                  void handleNext();
                }}
              >
                {labels.next}
              </Button>
            )}
          </div>
        </div>

        <div
          className="ui-wizard__sr"
          role="status"
          aria-live="polite"
          data-testid="ui-wizard-announce"
        >
          {labels.stepOf(activeIndex + 1, Math.max(1, total))}
        </div>
      </div>
    </WizardContext.Provider>
  );
});
