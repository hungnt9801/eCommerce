"use client";

import {
  cloneElement,
  forwardRef,
  isValidElement,
  useId,
  type LabelHTMLAttributes,
  type ReactElement,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import "./Label.css";

export interface LabelProps extends LabelHTMLAttributes<HTMLLabelElement> {
  /** Shows a decorative `*` (aria-hidden); set `required` on the control too. */
  required?: boolean;
}

export const Label = forwardRef<HTMLLabelElement, LabelProps>(function Label(
  { className, required = false, children, ...rest },
  ref
) {
  return (
    <label ref={ref} className={cn("ui-label", className)} {...rest}>
      {children}
      {required ? (
        <span className="ui-label__required" aria-hidden="true">
          *
        </span>
      ) : null}
    </label>
  );
});

type ControlProps = Record<string, unknown>;

export interface FormFieldProps {
  /** Visible label text (required — a field without a label is incomplete). */
  label: ReactNode;
  /** Helper text shown below the control when there is no error. */
  hint?: ReactNode;
  /** Error text; when set it replaces the hint and marks the control invalid. */
  error?: ReactNode;
  /** Marks the label with `*` and forwards `required` to the control. */
  required?: boolean;
  /** Explicit field id; otherwise the child id or a generated id is used. */
  id?: string;
  /** Explicit `htmlFor`; otherwise the child id or generated id is used. */
  htmlFor?: string;
  className?: string;
  /** A single form control (Input/Textarea/Checkbox/Switch/RadioGroup). */
  children: ReactElement;
}

/**
 * Layout-only field wrapper: label -> control -> hint/error. It wires ids,
 * `aria-describedby`, `aria-invalid` and `role="alert"` but performs no
 * validation and does not depend on a form library.
 */
export const FormField = forwardRef<HTMLDivElement, FormFieldProps>(function FormField(
  { label, hint, error, required = false, id, htmlFor, className, children },
  ref
) {
  const reactId = useId();
  const childElement = isValidElement(children)
    ? (children as ReactElement<ControlProps>)
    : null;
  const childProps: ControlProps = childElement?.props ?? {};
  const childId = typeof childProps.id === "string" ? childProps.id : undefined;
  const controlId = htmlFor ?? childId ?? id ?? `ui-field-${reactId}`;
  const hintId = `${controlId}-hint`;
  const errorId = `${controlId}-error`;
  const childDescribedBy =
    typeof childProps["aria-describedby"] === "string"
      ? childProps["aria-describedby"]
      : undefined;
  const describedBy =
    [childDescribedBy, hint ? hintId : undefined, error ? errorId : undefined]
      .filter(Boolean)
      .join(" ") || undefined;

  const control = childElement
    ? cloneElement(childElement, {
        id: controlId,
        "aria-describedby": describedBy,
        "aria-invalid": error ? true : childProps["aria-invalid"],
        ...(required ? { required: true, "aria-required": true } : {}),
      })
    : children;

  return (
    <div ref={ref} className={cn("ui-form-field", className)}>
      <Label htmlFor={controlId} required={required}>
        {label}
      </Label>
      {control}
      {error ? (
        <p id={errorId} role="alert" className="ui-form-field__error">
          {error}
        </p>
      ) : hint ? (
        <p id={hintId} className="ui-form-field__hint">
          {hint}
        </p>
      ) : null}
    </div>
  );
});
