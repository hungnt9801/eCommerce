"use client";

import {
  forwardRef,
  useRef,
  useState,
  type FormHTMLAttributes,
  type ReactElement,
  type ReactNode,
  type RefAttributes,
} from "react";
import {
  FormProvider,
  useForm,
  type DefaultValues,
  type FieldErrors,
  type FieldValues,
  type Resolver,
  type UseFormReturn,
} from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import type { ZodType, input as ZodInput, output as ZodOutput } from "zod";

import { cn } from "../../lib/cn";
import {
  FormErrorSummary,
  type FormErrorSummaryItem,
} from "../FormErrorSummary/FormErrorSummary";
import { FormDisabledContext } from "./FormDisabledContext";
import "./Form.css";

export interface FormLabels {
  /** Heading of the error summary; when provided the summary renders. */
  summaryTitle: string;
  /** Sentence for the hidden remainder count. */
  summaryMore?: (remaining: number) => string;
  /** Screen-reader message while a submit is in flight. */
  submitting?: string;
}

interface FormBaseProps
  extends Omit<FormHTMLAttributes<HTMLFormElement>, "onSubmit" | "onInvalid" | "children"> {
  labels?: FormLabels;
  /** Disables every control rendered through `FormItem`. */
  disabled?: boolean;
  children?: ReactNode;
  className?: string;
}

/** Branch (a): the app owns `useForm` (and its resolver). */
export interface FormWithFormProps<TFieldValues extends FieldValues = FieldValues>
  extends FormBaseProps {
  form: UseFormReturn<TFieldValues>;
  schema?: never;
  defaultValues?: never;
  onValid: (values: TFieldValues) => void | Promise<void>;
  onInvalid?: (errors: FieldErrors<TFieldValues>) => void;
}

/** Branch (b): `Form` creates `useForm` from a Zod schema. */
export interface FormWithSchemaProps<
  TSchema extends ZodType<FieldValues, FieldValues> = ZodType<FieldValues, FieldValues>,
> extends FormBaseProps {
  form?: never;
  schema: TSchema;
  defaultValues: DefaultValues<ZodInput<TSchema>>;
  onValid: (values: ZodOutput<TSchema>) => void | Promise<void>;
  onInvalid?: (errors: FieldErrors<ZodInput<TSchema>>) => void;
}

/** Discriminated union: `form` XOR (`schema` + `defaultValues`) (06 BR-06/BR-37). */
export type FormProps<
  TFieldValues extends FieldValues = FieldValues,
  TSchema extends ZodType<FieldValues, FieldValues> = ZodType<FieldValues, FieldValues>,
> = FormWithFormProps<TFieldValues> | FormWithSchemaProps<TSchema>;

interface FormShellProps<TFieldValues extends FieldValues, TTransformed extends FieldValues>
  extends FormBaseProps {
  form: UseFormReturn<TFieldValues, unknown, TTransformed>;
  onValid: (values: TTransformed) => void | Promise<void>;
  onInvalid?: (errors: FieldErrors<TFieldValues>) => void;
  forwardedRef: React.ForwardedRef<HTMLFormElement>;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

/** Flattens RHF field errors to `{ name, message }` leaves, skipping `root`. */
function flattenFieldErrors(
  errors: unknown,
  prefix = ""
): FormErrorSummaryItem[] {
  if (!isRecord(errors)) return [];
  if (typeof errors.message === "string" && "type" in errors) {
    return prefix ? [{ name: prefix, message: errors.message }] : [];
  }

  const items: FormErrorSummaryItem[] = [];
  for (const [key, value] of Object.entries(errors)) {
    if (key === "root" || key === "message" || key === "type" || key === "ref" || key === "types") {
      continue;
    }
    const childPrefix = prefix ? `${prefix}.${key}` : key;
    if (Array.isArray(value)) {
      value.forEach((child, index) => {
        items.push(...flattenFieldErrors(child, `${childPrefix}.${index}`));
      });
    } else {
      items.push(...flattenFieldErrors(value, childPrefix));
    }
  }
  return items;
}

function FormShell<TFieldValues extends FieldValues, TTransformed extends FieldValues>({
  form,
  onValid,
  onInvalid,
  labels,
  disabled = false,
  children,
  className,
  forwardedRef,
  ...rest
}: FormShellProps<TFieldValues, TTransformed>) {
  const inFlight = useRef(false);
  const [pending, setPending] = useState(false);
  const { isSubmitting } = form.formState;
  const busy = isSubmitting || pending;
  const summaryItems = flattenFieldErrors(form.formState.errors);

  const submit = form.handleSubmit(
    async (values) => {
      // Single-flight: RHF does not dedupe concurrent submit events, so the
      // guard keeps `onValid` to one call per in-flight round (BR-10).
      if (inFlight.current) return;
      inFlight.current = true;
      setPending(true);
      try {
        await onValid(values);
      } finally {
        inFlight.current = false;
        setPending(false);
      }
    },
    (errors) => {
      onInvalid?.(errors);
    }
  );

  return (
    <FormProvider {...form}>
      <form
        {...rest}
        ref={forwardedRef}
        noValidate
        className={cn("ui-form", className)}
        aria-busy={busy || undefined}
        data-disabled={disabled || undefined}
        onSubmit={(event) => {
          if (disabled) {
            event.preventDefault();
            return;
          }
          void submit(event);
        }}
      >
        {labels?.summaryTitle ? (
          <FormErrorSummary
            errors={summaryItems}
            labels={{
              summaryTitle: labels.summaryTitle,
              summaryMore: labels.summaryMore,
            }}
          />
        ) : null}
        {busy && labels?.submitting ? (
          <span className="ui-form__sr" role="status">
            {labels.submitting}
          </span>
        ) : null}
        <FormDisabledContext.Provider value={disabled}>
          {children}
        </FormDisabledContext.Provider>
      </form>
    </FormProvider>
  );
}

function InstanceForm<TFieldValues extends FieldValues>({
  form,
  forwardedRef,
  ...props
}: FormWithFormProps<TFieldValues> & { forwardedRef: React.ForwardedRef<HTMLFormElement> }) {
  return (
    <FormShell
      {...props}
      form={form}
      forwardedRef={forwardedRef}
    />
  );
}

function SchemaForm<
  TSchema extends ZodType<FieldValues, FieldValues>,
>({
  schema,
  defaultValues,
  forwardedRef,
  ...props
}: FormWithSchemaProps<TSchema> & { forwardedRef: React.ForwardedRef<HTMLFormElement> }) {
  const form = useForm<
    ZodInput<TSchema>,
    unknown,
    ZodOutput<TSchema>
  >({
    resolver: zodResolver(schema) as Resolver<
      ZodInput<TSchema>,
      unknown,
      ZodOutput<TSchema>
    >,
    defaultValues: defaultValues as DefaultValues<ZodInput<TSchema>>,
    mode: "onSubmit",
    reValidateMode: "onChange",
    // Keep values of hidden wizard steps (06 BR-28).
    shouldUnregister: false,
  });

  return (
    <FormShell
      {...props}
      form={form}
      forwardedRef={forwardedRef}
    />
  );
}

function FormImpl(
  props: FormProps,
  ref: React.ForwardedRef<HTMLFormElement>
) {
  if (props.form) {
    return <InstanceForm {...props} forwardedRef={ref} />;
  }
  return (
    <SchemaForm
      {...(props as FormWithSchemaProps)}
      forwardedRef={ref}
    />
  );
}

/**
 * Form kit root: wraps `FormProvider` and a `<form noValidate>` (06 §3.2.1).
 * Either accept an app-owned `form` or a `schema` + `defaultValues` to create
 * one. Submits are single-flight; field errors are summarised and announced.
 */
export const Form = forwardRef<HTMLFormElement, FormProps>(FormImpl) as {
  <TFieldValues extends FieldValues = FieldValues>(
    props: FormWithFormProps<TFieldValues> & RefAttributes<HTMLFormElement>
  ): ReactElement;
  <TSchema extends ZodType<FieldValues, FieldValues>>(
    props: FormWithSchemaProps<TSchema> & RefAttributes<HTMLFormElement>
  ): ReactElement;
};

export { FormProvider } from "react-hook-form";
