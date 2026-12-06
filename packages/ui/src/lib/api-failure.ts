import type { FieldPath, FieldValues, UseFormReturn } from "react-hook-form";

/**
 * Normalised API failure shared by the form kit (06 BR-09, 01 §14.4).
 *
 * `fieldErrors` maps a normalised field path (point/camel, e.g.
 * `lines.0.quantity`) to a single message; several messages for the same field
 * are joined with `" · "`. `formErrors` holds messages that could not be
 * attached to a field and must never be dropped silently.
 */
export interface UiApiFailure {
  status: number;
  code: string | null;
  message: string;
  fieldErrors: Record<string, string>;
  formErrors: string[];
}

/** Options for {@link applyFieldErrors}; `fieldMap` maps a server key to a form name. */
export interface ApplyFieldErrorsOptions {
  /**
   * Extra aliases supplied by the app, e.g. `{ Code: "code" }`. Keys are
   * compared after normalisation and case-insensitively; values are form names.
   */
  fieldMap?: Record<string, string>;
}

const MESSAGES_JOINER = " · ";

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function asMessage(value: unknown): string | null {
  if (typeof value !== "string") return null;
  const trimmed = value.trim();
  return trimmed.length > 0 ? value : null;
}

function toCamelSegment(segment: string): string {
  if (segment.length === 0) return segment;
  return segment.charAt(0).toLowerCase() + segment.slice(1);
}

/**
 * Normalises a server field key to a form path: `Lines[0].Quantity` becomes
 * `lines.0.quantity`; brackets become dots, empty segments collapse and each
 * PascalCase segment is lower-cased on its first character.
 */
export function normalizeFieldKey(key: string): string {
  const trimmed = key.trim().replace(/^\$\./, "");
  const dotted = trimmed.replace(/\[([^\]]*)\]/g, ".$1").replace(/[[\]]/g, ".");
  return dotted
    .split(".")
    .filter((segment) => segment.length > 0)
    .map(toCamelSegment)
    .join(".");
}

function mergeFieldError(
  target: Record<string, string>,
  rawKey: string,
  message: string
): void {
  const key = normalizeFieldKey(rawKey);
  if (key.length === 0) return;
  const existing = target[key];
  target[key] = existing ? `${existing}${MESSAGES_JOINER}${message}` : message;
}

/**
 * Pure normaliser for the three envelopes seen in the wild: the project
 * `details[]` extension, ABP `error.validationErrors[].members` and ASP.NET
 * `errors` (06 BR-09). It never touches HTTP, storage or app code.
 *
 * Priority (first match wins per source, sources are combined in this order):
 * 1. `body.details` array of `{ field, message }`
 * 2. `body.error.validationErrors[]` with `{ message, members[] }`
 * 3. `body.errors` object of `Record<string, string[]>`
 * 4. `body.error.message` / `body.message` / `body.title` / `body.error.details`
 * 5. anything left over becomes `formErrors`
 */
export function normalizeApiFailure(body: unknown, status: number): UiApiFailure {
  const fieldErrors: Record<string, string> = {};
  const orphanMessages: string[] = [];

  if (isRecord(body)) {
    const error = isRecord(body.error) ? body.error : {};

    if (Array.isArray(body.details)) {
      for (const entry of body.details) {
        if (!isRecord(entry)) continue;
        const field = asMessage(entry.field);
        const message = asMessage(entry.message);
        if (!message) continue;
        if (field) mergeFieldError(fieldErrors, field, message);
        else orphanMessages.push(message);
      }
    }

    if (Array.isArray(error.validationErrors)) {
      for (const entry of error.validationErrors) {
        if (!isRecord(entry)) continue;
        const message = asMessage(entry.message);
        if (!message) continue;
        const members = Array.isArray(entry.members) ? entry.members : [];
        let attached = false;
        for (const member of members) {
          const memberKey = asMessage(member);
          if (!memberKey) continue;
          mergeFieldError(fieldErrors, memberKey, message);
          attached = true;
        }
        if (!attached) orphanMessages.push(message);
      }
    }

    if (isRecord(body.errors)) {
      for (const [rawKey, rawMessages] of Object.entries(body.errors)) {
        const messages = (Array.isArray(rawMessages) ? rawMessages : [rawMessages])
          .map(asMessage)
          .filter((value): value is string => value !== null);
        if (messages.length === 0) continue;
        mergeFieldError(fieldErrors, rawKey, messages.join(MESSAGES_JOINER));
      }
    }
  }

  const errorRecord = isRecord(body) && isRecord(body.error) ? body.error : {};
  const bodyRecord = isRecord(body) ? body : {};
  const message =
    asMessage(errorRecord.message) ??
    asMessage(bodyRecord.message) ??
    asMessage(bodyRecord.title) ??
    asMessage(errorRecord.details) ??
    (typeof body === "string" ? asMessage(body) : null) ??
    "";
  const code = asMessage(errorRecord.code) ?? asMessage(bodyRecord.code);

  const formErrors: string[] = [];
  const hasFieldErrors = Object.keys(fieldErrors).length > 0;
  if (!hasFieldErrors && message.length > 0) formErrors.push(message);
  for (const orphan of orphanMessages) {
    if (!formErrors.includes(orphan)) formErrors.push(orphan);
  }

  return { status, code, message, fieldErrors, formErrors };
}

function collectFieldPaths(
  value: unknown,
  prefix: string,
  out: Set<string>
): void {
  if (Array.isArray(value)) {
    value.forEach((item, index) =>
      collectFieldPaths(item, prefix ? `${prefix}.${index}` : String(index), out)
    );
    return;
  }
  if (isRecord(value)) {
    const keys = Object.keys(value);
    if (keys.length === 0) {
      if (prefix) out.add(prefix);
      return;
    }
    for (const key of keys) {
      collectFieldPaths(value[key], prefix ? `${prefix}.${key}` : key, out);
    }
    return;
  }
  if (prefix) out.add(prefix);
}

function resolveFieldName(
  key: string,
  knownNames: Set<string>,
  fieldMap: Record<string, string> | undefined
): string | null {
  if (knownNames.has(key)) return key;

  const lowerKey = key.toLowerCase();
  for (const name of knownNames) {
    if (name.toLowerCase() === lowerKey) return name;
  }

  if (fieldMap) {
    for (const [rawAlias, target] of Object.entries(fieldMap)) {
      const alias = normalizeFieldKey(rawAlias);
      if (alias === key || alias.toLowerCase() === lowerKey) return target;
    }
  }

  return null;
}

/**
 * Attaches a normalised failure to a React Hook Form instance (06 BR-09).
 * Known field keys become `setError(name, { type: "server" })`; everything else
 * (form errors plus unknown keys, so nothing is lost) goes to `setError("root")`.
 * The first matched field is focused afterwards.
 */
export function applyFieldErrors<TFieldValues extends FieldValues>(
  form: UseFormReturn<TFieldValues>,
  failure: UiApiFailure,
  options?: ApplyFieldErrorsOptions
): void {
  const knownNames = new Set<string>();
  collectFieldPaths(form.getValues(), "", knownNames);

  const unmatched: string[] = [];
  let firstMatched: string | null = null;

  for (const [key, message] of Object.entries(failure.fieldErrors)) {
    const target = resolveFieldName(key, knownNames, options?.fieldMap);
    if (target === null) {
      unmatched.push(message);
      continue;
    }
    form.setError(target as FieldPath<TFieldValues>, {
      type: "server",
      message,
    });
    if (firstMatched === null) firstMatched = target;
  }

  const rootMessages = [...failure.formErrors, ...unmatched];
  if (rootMessages.length > 0) {
    form.setError("root" as FieldPath<TFieldValues>, {
      type: "server",
      message: rootMessages.join(MESSAGES_JOINER),
    });
  }

  if (firstMatched !== null) {
    form.setFocus(firstMatched as FieldPath<TFieldValues>);
  }
}
