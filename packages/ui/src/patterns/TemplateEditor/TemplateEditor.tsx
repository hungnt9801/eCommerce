"use client";

import {
  forwardRef,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { Alert } from "../../primitives/Alert/Alert";
import { Badge } from "../../primitives/Badge/Badge";
import { Button } from "../../primitives/Button/Button";
import {
  Card,
  CardContent,
  CardHeader,
  CardTitle,
} from "../../primitives/Card/Card";
import { Input } from "../../primitives/Input/Input";
import { Label } from "../../primitives/Label/Label";
import { Textarea } from "../../primitives/Textarea/Textarea";
import { Tooltip } from "../../primitives/Tooltip/Tooltip";
import "./TemplateEditor.css";

/** One editable text field of the template (always a plain `Textarea`). */
export interface TemplateField {
  key: string;
  label: string;
  /**
   * Accepted for forward compatibility; the component never renders rich text.
   * Every field is a `Textarea` (BR-30).
   */
  multiline?: boolean;
  maxLength?: number;
  /** Visible row count (default 8). */
  rows?: number;
}

/** One variable the caller allows in `{{name}}` placeholders (whitelist). */
export interface TemplateVariable {
  name: string;
  label: string;
  /** Optional grouping of the insert bar. */
  group?: string;
  /** Shows a decorative `*` next to the insert button. */
  required?: boolean;
  /** Fallback sample value used by the local preview. */
  sample?: string;
}

/** Required display strings (`D-353`); the package holds no wording. */
export interface TemplateEditorLabels {
  /** Accessible name of one insert button, e.g. "Insert {label}". */
  insert: (label: string) => string;
  variables: string;
  preview: string;
  previewEmpty: string;
  sampleData: string;
  /** Receives the comma-separated list of unknown variable names. */
  unknown: (names: string) => string;
  unclosed: string;
  readOnly: string;
}

/** Content validity emitted to the caller (`blockUnknown` controls `valid`). */
export interface TemplateValidity {
  valid: boolean;
  unknown: boolean;
  unclosed: boolean;
}

/** Optional preview renderer; the caller owns sanitising any returned HTML. */
export type TemplatePreviewRenderer = (
  value: Record<string, string>,
  sampleData: Record<string, string>
) => ReactNode | Promise<ReactNode>;

export interface TemplateEditorProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange"> {
  /** **Required** field list (BR-37); runtime fallback = one `body` field. */
  fields: TemplateField[];
  /** Controlled field values keyed by `fields[].key`. */
  value: Record<string, string>;
  onChange: (value: Record<string, string>) => void;
  /** **Required** whitelist of insertable variables (BR-37). */
  variables: TemplateVariable[];
  /** Controlled sample data used by the preview; falls back to local state. */
  sampleData?: Record<string, string>;
  onSampleDataChange?: (sampleData: Record<string, string>) => void;
  /** When provided, replaces the local text preview (app sanitises HTML). */
  renderPreview?: TemplatePreviewRenderer;
  /** Treat unknown variables as invalid (default `true`). */
  blockUnknown?: boolean;
  /** Emits the computed validity whenever it changes. */
  onValidityChange?: (validity: TemplateValidity) => void;
  /** Required labels (BR-37/D-353). */
  labels: TemplateEditorLabels;
  /** Hides the insert bar and makes the fields read-only. */
  readOnly?: boolean;
}

type Segment =
  | { kind: "text"; text: string }
  | { kind: "token"; raw: string; name: string; known: boolean }
  | { kind: "unclosed"; text: string };

interface ScanResult {
  segments: Segment[];
  unknown: string[];
  unclosed: boolean;
}

const DEFAULT_FIELDS: TemplateField[] = [{ key: "body", label: "body" }];

function scanContent(content: string, whitelist: Set<string>): ScanResult {
  const segments: Segment[] = [];
  const unknown: string[] = [];
  let unclosed = false;
  let index = 0;

  while (index < content.length) {
    const open = content.indexOf("{{", index);
    if (open < 0) {
      segments.push({ kind: "text", text: content.slice(index) });
      break;
    }
    if (open > index) {
      segments.push({ kind: "text", text: content.slice(index, open) });
    }
    const close = content.indexOf("}}", open + 2);
    if (close < 0) {
      unclosed = true;
      segments.push({ kind: "unclosed", text: content.slice(open) });
      break;
    }
    const name = content.slice(open + 2, close).trim();
    const known = whitelist.has(name);
    if (!known && !unknown.includes(name)) unknown.push(name);
    segments.push({
      kind: "token",
      raw: content.slice(open, close + 2),
      name,
      known,
    });
    index = close + 2;
  }

  return { segments, unknown, unclosed };
}

function isPromise(value: unknown): value is Promise<ReactNode> {
  return (
    typeof value === "object" &&
    value !== null &&
    "then" in value &&
    typeof (value as { then?: unknown }).then === "function"
  );
}

/**
 * Template editor (06 section 3.5.6/6.4, BR-30). A no-library plain-text editor:
 * every field is a `Textarea`, variables are an explicit whitelist supplied by
 * the caller, and `{{name}}` tokens are validated and previewed locally. The
 * component never fetches, never edits the user's content and never injects
 * raw HTML.
 */
export const TemplateEditor = forwardRef<HTMLDivElement, TemplateEditorProps>(
  function TemplateEditor(
    {
      fields,
      value,
      onChange,
      variables,
      sampleData,
      onSampleDataChange,
      renderPreview,
      blockUnknown = true,
      onValidityChange,
      labels,
      readOnly = false,
      className,
      ...rest
    },
    ref
  ) {
    const baseId = useId();
    const fieldDefs = fields && fields.length > 0 ? fields : DEFAULT_FIELDS;
    const whitelist = useMemo(
      () => new Set(variables.map((variable) => variable.name)),
      [variables]
    );
    const variableByName = useMemo(() => {
      const map = new Map<string, TemplateVariable>();
      for (const variable of variables) map.set(variable.name, variable);
      return map;
    }, [variables]);

    const [internalSample, setInternalSample] = useState<
      Record<string, string>
    >({});
    const [caretRequest, setCaretRequest] = useState<{
      key: string;
      position: number;
    } | null>(null);
    const [asyncPreview, setAsyncPreview] = useState<ReactNode>(null);

    const textareaRefs = useRef<Record<string, HTMLTextAreaElement | null>>({});
    const lastFieldRef = useRef<string | null>(null);

    const effectiveSample = sampleData ?? internalSample;

    const combined = useMemo(
      () =>
        fieldDefs
          .map((field) => value[field.key] ?? "")
          .filter((part) => part !== "")
          .join("\n\n"),
      [fieldDefs, value]
    );

    const scan = useMemo(
      () => scanContent(combined, whitelist),
      [combined, whitelist]
    );

    const validity = useMemo<TemplateValidity>(
      () => ({
        valid: !scan.unclosed && (!blockUnknown || scan.unknown.length === 0),
        unknown: scan.unknown.length > 0,
        unclosed: scan.unclosed,
      }),
      [scan, blockUnknown]
    );

    const validitySignature = `${validity.valid}|${validity.unknown}|${validity.unclosed}`;
    const lastValidityRef = useRef<string | null>(null);
    useEffect(() => {
      if (!onValidityChange) return;
      if (lastValidityRef.current === validitySignature) return;
      lastValidityRef.current = validitySignature;
      onValidityChange(validity);
    }, [onValidityChange, validity, validitySignature]);

    useEffect(() => {
      if (!renderPreview) return;
      let cancelled = false;
      let result: ReactNode | Promise<ReactNode>;
      try {
        result = renderPreview(value, effectiveSample);
      } catch {
        setAsyncPreview(null);
        return;
      }
      if (isPromise(result)) {
        result.then(
          (node) => {
            if (!cancelled) setAsyncPreview(node);
          },
          () => {
            if (!cancelled) setAsyncPreview(null);
          }
        );
      } else {
        setAsyncPreview(result);
      }
      return () => {
        cancelled = true;
      };
    }, [renderPreview, value, effectiveSample]);

    useEffect(() => {
      if (!caretRequest) return;
      const textarea = textareaRefs.current[caretRequest.key];
      if (textarea) {
        textarea.focus();
        const position = Math.min(caretRequest.position, textarea.value.length);
        textarea.setSelectionRange(position, position);
      }
      setCaretRequest(null);
    }, [caretRequest]);

    const usedVariables = useMemo(() => {
      const used = new Set<string>();
      for (const segment of scan.segments) {
        if (segment.kind === "token" && segment.known) used.add(segment.name);
      }
      return variables.filter((variable) => used.has(variable.name));
    }, [scan, variables]);

    const groupedVariables = useMemo(() => {
      const groups: { group?: string; items: TemplateVariable[] }[] = [];
      for (const variable of variables) {
        let bucket = groups.find((entry) => entry.group === variable.group);
        if (!bucket) {
          bucket = { group: variable.group, items: [] };
          groups.push(bucket);
        }
        bucket.items.push(variable);
      }
      return groups;
    }, [variables]);

    const insertVariable = (name: string) => {
      if (readOnly) return;
      const remembered = lastFieldRef.current;
      const targetKey =
        remembered && fieldDefs.some((field) => field.key === remembered)
          ? remembered
          : (fieldDefs[0]?.key ?? "body");
      const textarea = textareaRefs.current[targetKey];
      const current = value[targetKey] ?? "";
      const start =
        textarea && textarea.selectionStart !== null
          ? textarea.selectionStart
          : current.length;
      const end =
        textarea && textarea.selectionEnd !== null
          ? textarea.selectionEnd
          : start;
      const insertion = `{{${name}}}`;
      const next = current.slice(0, start) + insertion + current.slice(end);
      onChange({ ...value, [targetKey]: next });
      setCaretRequest({ key: targetKey, position: start + insertion.length });
    };

    const updateSample = (name: string, next: string) => {
      const updated = { ...effectiveSample, [name]: next };
      if (sampleData === undefined) setInternalSample(updated);
      onSampleDataChange?.(updated);
    };

    const unknownLabel = scan.unknown.join(", ");
    const hasContent = combined.trim() !== "";

    return (
      <div
        ref={ref}
        className={cn("ui-template-editor", className)}
        data-readonly={readOnly || undefined}
        {...rest}
      >
        <div className="ui-template-editor__grid">
          <div className="ui-template-editor__main">
            <div className="ui-template-editor__fields">
              {fieldDefs.map((field) => {
                const fieldId = `${baseId}-field-${field.key}`;
                return (
                  <div className="ui-template-editor__field" key={field.key}>
                    <Label
                      className="ui-template-editor__field-label"
                      htmlFor={fieldId}
                    >
                      {field.label}
                    </Label>
                    <Textarea
                      id={fieldId}
                      ref={(element) => {
                        textareaRefs.current[field.key] = element;
                      }}
                      className="ui-template-editor__textarea"
                      rows={field.rows ?? 8}
                      maxLength={field.maxLength}
                      readOnly={readOnly}
                      value={value[field.key] ?? ""}
                      onChange={(event) =>
                        onChange({ ...value, [field.key]: event.target.value })
                      }
                      onFocus={() => {
                        lastFieldRef.current = field.key;
                      }}
                    />
                  </div>
                );
              })}
            </div>

            {scan.unknown.length > 0 ? (
              <div className="ui-template-editor__alerts">
                <Alert tone="warning">{labels.unknown(unknownLabel)}</Alert>
              </div>
            ) : null}
            {scan.unclosed ? (
              <div className="ui-template-editor__alerts">
                <Alert tone="danger">{labels.unclosed}</Alert>
              </div>
            ) : null}

            <section
              className="ui-template-editor__vars"
              aria-label={labels.variables}
            >
              <div className="ui-template-editor__vars-head">
                <span className="ui-template-editor__vars-title">
                  {labels.variables}
                </span>
                {readOnly ? (
                  <Badge tone="neutral" size="sm">
                    {labels.readOnly}
                  </Badge>
                ) : null}
              </div>
              {readOnly ? null : (
                <div className="ui-template-editor__groups">
                  {groupedVariables.map((block) => (
                    <div
                      className="ui-template-editor__group"
                      key={block.group ?? "__ungrouped"}
                      role="group"
                      aria-label={block.group ?? labels.variables}
                    >
                      {block.group ? (
                        <div className="ui-template-editor__group-title">
                          {block.group}
                        </div>
                      ) : null}
                      <div className="ui-template-editor__buttons">
                        {block.items.map((variable) => (
                          <Tooltip
                            key={variable.name}
                            content={`{{${variable.name}}}`}
                          >
                            <Button
                              type="button"
                              variant="secondary"
                              size="sm"
                              className="ui-template-editor__var-btn"
                              aria-label={labels.insert(variable.label)}
                              onMouseDown={(event) => event.preventDefault()}
                              onClick={() => insertVariable(variable.name)}
                            >
                              <code className="ui-template-editor__token">
                                {`{{${variable.name}}}`}
                              </code>
                              <span className="ui-template-editor__var-label">
                                {variable.label}
                              </span>
                              {variable.required ? (
                                <span
                                  className="ui-template-editor__required"
                                  aria-hidden="true"
                                >
                                  *
                                </span>
                              ) : null}
                            </Button>
                          </Tooltip>
                        ))}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </section>
          </div>

          <div className="ui-template-editor__side">
            <Card>
              <CardHeader>
                <CardTitle as="h4">{labels.preview}</CardTitle>
              </CardHeader>
              <CardContent>
                {renderPreview ? (
                  <div className="ui-template-editor__preview-custom">
                    {asyncPreview}
                  </div>
                ) : hasContent ? (
                  <div className="ui-template-editor__preview-text">
                    {scan.segments.map((segment, index) => {
                      if (segment.kind === "text") {
                        return (
                          <span key={index}>{segment.text}</span>
                        );
                      }
                      if (segment.kind === "unclosed") {
                        return (
                          <span
                            key={index}
                            className="ui-template-editor__preview-warn"
                          >
                            {segment.text}
                          </span>
                        );
                      }
                      if (!segment.known) {
                        return (
                          <span
                            key={index}
                            className="ui-template-editor__preview-warn"
                          >
                            {segment.raw}
                          </span>
                        );
                      }
                      const sample =
                        effectiveSample[segment.name] ??
                        variableByName.get(segment.name)?.sample ??
                        "";
                      return <span key={index}>{sample}</span>;
                    })}
                  </div>
                ) : (
                  <p className="ui-template-editor__preview-empty">
                    {labels.previewEmpty}
                  </p>
                )}
              </CardContent>
            </Card>

            {usedVariables.length > 0 ? (
              <div className="ui-template-editor__sample">
                <div className="ui-template-editor__sample-title">
                  {labels.sampleData}
                </div>
                {usedVariables.map((variable) => {
                  const sampleId = `${baseId}-sample-${variable.name}`;
                  return (
                    <div
                      className="ui-template-editor__sample-field"
                      key={variable.name}
                    >
                      <Label
                        className="ui-template-editor__sample-label"
                        htmlFor={sampleId}
                      >
                        {`{{${variable.name}}}`}
                      </Label>
                      <Input
                        id={sampleId}
                        value={
                          effectiveSample[variable.name] ??
                          variable.sample ??
                          ""
                        }
                        onChange={(event) =>
                          updateSample(variable.name, event.target.value)
                        }
                      />
                    </div>
                  );
                })}
              </div>
            ) : null}
          </div>
        </div>
      </div>
    );
  }
);
