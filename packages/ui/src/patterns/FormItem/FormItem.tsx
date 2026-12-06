"use client";

import {
  cloneElement,
  forwardRef,
  isValidElement,
  type ReactElement,
  type ReactNode,
  type RefAttributes,
} from "react";
import {
  useController,
  type Control,
  type ControllerRenderProps,
  type FieldPath,
  type FieldValues,
} from "react-hook-form";

import { cn } from "../../lib/cn";
import { FormField } from "../../primitives/Label/Label";
import { useFormDisabled } from "../Form/FormDisabledContext";
import "./FormItem.css";

/**
 * Deterministic DOM id for a form item, derived from its React Hook Form name.
 * Server errors and `FormErrorSummary` links rely on this being stable (06
 * §3.2.2) rather than on a generated `useId`.
 */
export function getFormFieldId(name: string): string {
  const slug = name
    .replace(/[.[\]]+/g, "-")
    .replace(/^-+|-+$/g, "")
    .replace(/\s+/g, "-");
  return `ui-form-item-${slug}`;
}

/** Render-prop value: the RHF controller field plus stable id/ARIA wiring. */
export type FormItemField<
  TFieldValues extends FieldValues = FieldValues,
  TName extends FieldPath<TFieldValues> = FieldPath<TFieldValues>,
> = ControllerRenderProps<TFieldValues, TName> & {
  id: string;
  "aria-describedby"?: string;
  "aria-invalid"?: boolean;
};

export interface FormItemProps<
  TFieldValues extends FieldValues = FieldValues,
  TName extends FieldPath<TFieldValues> = FieldPath<TFieldValues>,
> {
  /** RHF path, e.g. `unitPrice` or `lines.0.quantity` (required). */
  name: TName;
  /** Visible label (required). */
  label: ReactNode;
  /** Controller from `useForm` (required). */
  control: Control<TFieldValues>;
  /** Helper text shown below the control while there is no error. */
  hint?: ReactNode;
  /** Explicit error; otherwise the field state error is used. */
  error?: ReactNode;
  /** Marks the label with `*` and forwards `required`/`aria-required`. */
  required?: boolean;
  /** Render prop receiving the field; map it explicitly onto the control. */
  children: (field: FormItemField<TFieldValues, TName>) => ReactElement;
  className?: string;
  /** Extra props are spread onto the wrapper root (data-testid, aria-*, ...). */
  [key: `data-${string}`]: unknown;
}

function FormItemImpl(
  {
    name,
    label,
    control,
    hint,
    error,
    required = false,
    children,
    className,
    ...rest
  }: FormItemProps,
  ref: React.ForwardedRef<HTMLDivElement>
) {
  const disabled = useFormDisabled();
  const { field, fieldState } = useController({ control, name });
  const message = error ?? fieldState.error?.message;
  const id = getFormFieldId(name);

  const controlField: FormItemField = {
    ...field,
    id,
    "aria-invalid": message ? true : undefined,
  };

  let controlElement = children(controlField);
  if (disabled && isValidElement(controlElement)) {
    controlElement = cloneElement(
      controlElement as ReactElement<{ disabled?: boolean }>,
      { disabled: true }
    );
  }

  return (
    <div
      ref={ref}
      className={cn("ui-form-item", className)}
      data-disabled={disabled || undefined}
      {...rest}
    >
      <FormField
        label={label}
        hint={message ? undefined : hint}
        error={message}
        required={required}
        id={id}
        htmlFor={id}
      >
        {controlElement}
      </FormField>
    </div>
  );
}

/**
 * RHF-aware field wrapper around the generic `FormField` primitive. It wires
 * label, `aria-describedby` (hint + error), `aria-invalid`, `required` and the
 * error `role="alert"` without validating anything itself (06 BR-21).
 */
export const FormItem = forwardRef<HTMLDivElement, FormItemProps>(FormItemImpl) as <
  TFieldValues extends FieldValues = FieldValues,
  TName extends FieldPath<TFieldValues> = FieldPath<TFieldValues>,
>(
  props: FormItemProps<TFieldValues, TName> & RefAttributes<HTMLDivElement>
) => ReactElement;
