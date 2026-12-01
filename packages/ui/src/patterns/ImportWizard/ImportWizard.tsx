"use client";

import {
  forwardRef,
  useCallback,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type HTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import { Alert } from "../../primitives/Alert/Alert";
import { Badge } from "../../primitives/Badge/Badge";
import { Button } from "../../primitives/Button/Button";
import { Card } from "../../primitives/Card/Card";
import { Progress } from "../../primitives/Progress/Progress";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../../primitives/Select/Select";
import {
  Steps,
  type StepsLabels,
} from "../../primitives/Steps/Steps";
import {
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableHeader,
  TableRow,
} from "../../primitives/Table/Table";
import {
  FileUpload,
  type FileUploadLabels,
  type UploadFile,
} from "../FileUpload/FileUpload";
import type { WizardStepDef } from "../Wizard/Wizard";
import "./ImportWizard.css";

/** Cell value supplied by the caller; rendered as text. */
export type ImportCellValue = string | number | boolean | null | undefined;

/** One raw row keyed by the source column name. */
export type ImportRow = Record<string, ImportCellValue>;

/** Result of the caller's file parser (the package never reads the file). */
export interface ParsedFile {
  /** Source column names, in file order. */
  columns: string[];
  /** Raw rows keyed by column name. */
  rows: ImportRow[];
  /** Optional total when `rows` is capped by the caller. */
  totalRows?: number;
}

/** One field the caller wants to fill from the file. */
export interface ImportTargetField {
  key: string;
  label: string;
  required?: boolean;
  /** Free-form type hint shown to the app only (`string`, `money`, `date`…). */
  type?: string;
}

export interface ImportFieldError {
  /** Target field key or source column the message belongs to. */
  field: string;
  message: string;
}

/** Validation result of one row; `row` is the caller's 1-based number. */
export interface ImportRowResult {
  /** 1-based row number shown in the preview and error list (`rec-003`). */
  row: number;
  status: "valid" | "error";
  /** Display values keyed by target field key. */
  values?: Record<string, ImportCellValue>;
  errors?: ImportFieldError[];
}

/** One remaining error on the result step. */
export interface ImportErrorItem {
  row: number;
  field: string;
  message: string;
}

/** Batch-level failure shown as a danger `Alert` on the result step. */
export interface ImportFailure {
  code?: string;
  message: string;
}

/** Outcome of `onCommit`; success / skipped / failed are never merged. */
export interface ImportResult {
  ok: number;
  skipped: number;
  failed: number;
  errors?: ImportErrorItem[];
  failure?: ImportFailure;
}

export type ImportParseFile = (
  file: File,
  context: { signal: AbortSignal }
) => Promise<ParsedFile>;

export type ImportValidateRows = (
  rows: ImportRow[],
  mapping: Record<string, string>,
  context: { signal: AbortSignal }
) => Promise<ImportRowResult[]>;

export type ImportCommit = (
  rows: ImportRow[],
  mapping: Record<string, string>
) => Promise<ImportResult>;

/**
 * Display strings (`D-353`). The documented §5.1 keys are **required**; the
 * extra support strings are optional so the package still holds no wording
 * while the caller can render the richer states (Progress, row badges).
 */
export interface ImportWizardLabels {
  /** Five step titles; also the default `steps` definitions. */
  steps: string[];
  next: string;
  back: string;
  cancel: string;
  commit: string;
  downloadTemplate: string;
  autoMap: string;
  targetField: string;
  sourceColumn: string;
  requiredUnmapped: string;
  validSummary: (ok: number, err: number) => string;
  rowError: (row: number, field: string, message: string) => string;
  downloadErrors: string;
  allOrNothing: (count: number) => string;
  resultOk: (count: number) => string;
  resultSkipped: (count: number) => string;
  resultFailed: (count: number) => string;
  restart: string;
  close: string;
  /** Placeholder of a mapping select (`Chọn cột`). */
  selectColumn?: string;
  /** Accessible name of the step list; defaults to the titles joined. */
  stepsAriaLabel?: string;
  /** Screen-reader status text of the `Steps` primitive. */
  stepStatus?: StepsLabels;
  /** Progress accessible names; a bar renders only when its string is given. */
  parsing?: string;
  validating?: string;
  committing?: string;
  /** Row status badge text (valid/invalid). */
  rowStatus?: { valid: string; invalid: string };
  /** Table header for the caller-supplied row number. */
  rowColumn?: string;
  /** Table header for the status badge column. */
  statusColumn?: string;
  /** 1-based `Bước {i}/{n}` announcement; defaults to `i/n`. */
  stepOf?: (index: number, total: number) => string;
}

export interface ImportWizardProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  /** Step definitions (default: the five `labels.steps` titles). */
  steps?: WizardStepDef[];
  /** Controlled source file; the caller reads/persists it. */
  file?: File | null;
  onFileChange?: (file: File | null) => void;
  /** **Required** parser — the package never reads the file (BR-05). */
  parseFile: ImportParseFile;
  /** **Required** target fields; `required` ones must be mapped to continue. */
  targetFields: ImportTargetField[];
  /** Optional auto-mapper used by the `Tự động ghép` button. */
  suggestMapping?: (columns: string[]) => Record<string, string>;
  /** **Required** row validator — every row's errors are returned. */
  validateRows: ImportValidateRows;
  /** **Required** commit action; a returned promise drives `loading`. */
  onCommit: ImportCommit;
  downloadTemplate?: () => void;
  downloadErrors?: () => void;
  /** When true (default) any row error blocks the commit step. */
  allOrNothing?: boolean;
  /** `FileUpload` labels (its own §5.1 contract). */
  fileLabels: FileUploadLabels;
  /** `accept` forwarded to the file picker (e.g. `.csv,.xlsx`). */
  accept?: string;
  /** Per-file size limit forwarded to `FileUpload` (bytes). */
  maxSizeBytes?: number;
  /** Labels — **required** (BR-37/D-353). */
  labels: ImportWizardLabels;
  /** Close handler (ghost `Huỷ` and the result `Đóng`). */
  onClose?: () => void;
  /** Keep the parsed file/mapping/results when the wizard is cancelled. */
  canResume?: boolean;
}

type ParseStatus = "idle" | "parsing" | "ready" | "error";
type ValidateStatus = "idle" | "validating" | "ready" | "error";
type CommitStatus = "idle" | "committing" | "done";

const STEP_COUNT = 5;
const PREVIEW_ROWS = 50;
const FILE_ENTRY_ID = "ui-import-wizard-file";

const EMPTY_STEP_LABELS: StepsLabels = {
  statusComplete: "",
  statusCurrent: "",
  statusUpcoming: "",
  statusError: "",
};

function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : "";
}

function cellText(value: ImportCellValue): string {
  if (value === null || value === undefined) return "";
  return String(value);
}

/** Vertical step list on narrow screens (≤1024), horizontal otherwise. */
function useNarrowSteps(): boolean {
  const [narrow, setNarrow] = useState(false);

  useEffect(() => {
    if (
      typeof window === "undefined" ||
      typeof window.matchMedia !== "function"
    ) {
      return;
    }
    const query = window.matchMedia("(max-width: 1024px)");
    const update = () => setNarrow(query.matches);
    update();
    query.addEventListener?.("change", update);
    return () => query.removeEventListener?.("change", update);
  }, []);

  return narrow;
}

/**
 * Five-step import flow (06 §3.5.3/BR-27): pick file → map columns → preview
 * rows/errors → confirm → result. File parsing, row validation and the commit
 * are **caller-supplied**; the package performs no network request, reads no
 * file and generates no CSV. Going back keeps the file, mapping and results.
 */
export const ImportWizard = forwardRef<HTMLDivElement, ImportWizardProps>(
  function ImportWizard(
    {
      steps: stepsProp,
      file = null,
      onFileChange,
      parseFile,
      targetFields,
      suggestMapping,
      validateRows,
      onCommit,
      downloadTemplate,
      downloadErrors,
      allOrNothing = true,
      fileLabels,
      accept,
      maxSizeBytes,
      labels,
      onClose,
      canResume = false,
      className,
      "aria-label": ariaLabel,
      ...rest
    },
    ref
  ) {
    const steps = useMemo<WizardStepDef[]>(
      () =>
        stepsProp ??
        labels.steps.map((title, index) => ({
          id: `step-${index + 1}`,
          title,
        })),
      [stepsProp, labels.steps]
    );

    const [activeIndex, setActiveIndex] = useState(0);
    const [parseStatus, setParseStatus] = useState<ParseStatus>("idle");
    const [parseError, setParseError] = useState<string | null>(null);
    const [parsed, setParsed] = useState<ParsedFile | null>(null);
    const [mapping, setMapping] = useState<Record<string, string>>({});
    const [validateStatus, setValidateStatus] =
      useState<ValidateStatus>("idle");
    const [validateError, setValidateError] = useState<string | null>(null);
    const [results, setResults] = useState<ImportRowResult[] | null>(null);
    const [commitStatus, setCommitStatus] = useState<CommitStatus>("idle");
    const [commitError, setCommitError] = useState<string | null>(null);
    const [result, setResult] = useState<ImportResult | null>(null);

    const parseFileRef = useRef(parseFile);
    const validateRowsRef = useRef(validateRows);
    const parseSeq = useRef(0);
    const validateSeq = useRef(0);
    const commitInFlight = useRef(false);
    const titleRef = useRef<HTMLHeadingElement>(null);
    const previousIndex = useRef(activeIndex);
    const blockedHintId = useId();
    const narrow = useNarrowSteps();

    useEffect(() => {
      parseFileRef.current = parseFile;
    }, [parseFile]);

    useEffect(() => {
      validateRowsRef.current = validateRows;
    }, [validateRows]);

    // Parse whenever the controlled file changes; a superseded parse is
    // ignored (sequence + AbortSignal), matching the SelectAsync contract.
    useEffect(() => {
      if (!file) {
        parseSeq.current += 1;
        setParsed(null);
        setParseStatus("idle");
        setParseError(null);
        setMapping({});
        setResults(null);
        setResult(null);
        setCommitStatus("idle");
        setCommitError(null);
        return;
      }

      const controller = new AbortController();
      const seq = ++parseSeq.current;
      setParseStatus("parsing");
      setParseError(null);
      setParsed(null);
      setResults(null);
      setResult(null);
      setCommitStatus("idle");
      setCommitError(null);
      setMapping({});

      parseFileRef.current(file, { signal: controller.signal }).then(
        (next) => {
          if (seq !== parseSeq.current || controller.signal.aborted) return;
          setParsed(next);
          setParseStatus("ready");
        },
        (error: unknown) => {
          if (seq !== parseSeq.current || controller.signal.aborted) return;
          setParsed(null);
          setParseStatus("error");
          setParseError(errorMessage(error));
        }
      );

      return () => controller.abort();
    }, [file]);

    // Validate on entering the preview step; every row's errors come back.
    useEffect(() => {
      if (activeIndex !== 2 || !parsed) return;

      const controller = new AbortController();
      const seq = ++validateSeq.current;
      setValidateStatus("validating");
      setValidateError(null);

      validateRowsRef
        .current(parsed.rows, mapping, { signal: controller.signal })
        .then(
          (next) => {
            if (seq !== validateSeq.current || controller.signal.aborted) return;
            setResults(next);
            setValidateStatus("ready");
          },
          (error: unknown) => {
            if (seq !== validateSeq.current || controller.signal.aborted) return;
            setResults(null);
            setValidateStatus("error");
            setValidateError(errorMessage(error));
          }
        );

      return () => controller.abort();
    }, [activeIndex, parsed, mapping]);

    // Focus the step title on every step change (never on first mount).
    useEffect(() => {
      if (previousIndex.current === activeIndex) return;
      previousIndex.current = activeIndex;
      titleRef.current?.focus();
    }, [activeIndex]);

    const resetState = useCallback(() => {
      parseSeq.current += 1;
      validateSeq.current += 1;
      commitInFlight.current = false;
      setActiveIndex(0);
      setParsed(null);
      setParseStatus("idle");
      setParseError(null);
      setMapping({});
      setResults(null);
      setValidateStatus("idle");
      setValidateError(null);
      setResult(null);
      setCommitStatus("idle");
      setCommitError(null);
    }, []);

    const handleFileListChange = useCallback(
      (files: UploadFile[]) => {
        if (files.length === 0) onFileChange?.(null);
      },
      [onFileChange]
    );

    // The controlled `file` prop needs the raw `File`; `FileUpload` exposes it
    // only through `upload`, so this capture never sends anything — it stores
    // the picker result back to the caller (BR-05: no network).
    const handleUpload = useCallback(
      async (raw: File): Promise<UploadFile> => {
        onFileChange?.(raw);
        return {
          id: FILE_ENTRY_ID,
          name: raw.name,
          size: raw.size,
          type: raw.type,
          status: "done",
          progress: 100,
        };
      },
      [onFileChange]
    );

    const handleAutoMap = () => {
      if (!suggestMapping || !parsed) return;
      const suggestion = suggestMapping(parsed.columns);
      const next: Record<string, string> = {};
      for (const field of targetFields) {
        const column = suggestion[field.key];
        if (column && parsed.columns.includes(column)) next[field.key] = column;
      }
      setMapping(next);
    };

    const handleMap = (key: string, column: string) => {
      setMapping((previous) => ({ ...previous, [key]: column }));
    };

    const handleCommit = async () => {
      if (!parsed || commitInFlight.current) return;
      commitInFlight.current = true;
      setCommitStatus("committing");
      setCommitError(null);
      try {
        const next = await onCommit(parsed.rows, mapping);
        setResult(next);
        setCommitStatus("done");
        setActiveIndex(Math.min(STEP_COUNT - 1, steps.length - 1));
      } catch (error) {
        setCommitStatus("idle");
        setCommitError(errorMessage(error));
      } finally {
        commitInFlight.current = false;
      }
    };

    const handleBack = () => {
      setActiveIndex((index) => Math.max(0, index - 1));
    };

    const handleRestart = () => {
      resetState();
      onFileChange?.(null);
    };

    const handleCancel = () => {
      if (!canResume) resetState();
      onClose?.();
    };

    const unmappedRequired = targetFields.filter(
      (field) => field.required && !mapping[field.key]
    );
    const canMap = parsed !== null && unmappedRequired.length === 0;
    const errorRows = (results ?? []).filter((row) => row.status === "error");
    const validCount = (results ?? []).filter(
      (row) => row.status === "valid"
    ).length;
    const errorCount = errorRows.length;
    const blocked = allOrNothing && errorCount > 0;
    const errorItems = errorRows.flatMap((row) =>
      (row.errors ?? []).map((error) => ({
        row: row.row,
        field: error.field,
        message: error.message,
      }))
    );
    const previewRows = (results ?? []).slice(0, PREVIEW_ROWS);
    const nextDisabled =
      activeIndex === 0
        ? parseStatus !== "ready" || parsed === null
        : activeIndex === 1
          ? !canMap
          : validateStatus !== "ready" || blocked;

    const handleAdvance = () => {
      if (nextDisabled) return;
      setActiveIndex((index) => Math.min(index + 1, STEP_COUNT - 1));
    };

    const busyLabel =
      parseStatus === "parsing"
        ? labels.parsing
        : validateStatus === "validating"
          ? labels.validating
          : commitStatus === "committing"
            ? labels.committing
            : undefined;

    const stepTitle = steps[activeIndex]?.title;
    const stepNumber =
      labels.stepOf?.(activeIndex + 1, steps.length) ??
      `${activeIndex + 1}/${steps.length}`;
    const announcement = [stepNumber, typeof stepTitle === "string" ? stepTitle : labels.steps[activeIndex]]
      .filter(Boolean)
      .join(": ");

    const stepItems = steps.map((step, index) => ({
      title: step.title,
      description: step.description,
      status:
        index < activeIndex
          ? ("complete" as const)
          : index === activeIndex
            ? ("current" as const)
            : ("upcoming" as const),
    }));

    const fileValue: UploadFile[] = file
      ? [
          {
            id: FILE_ENTRY_ID,
            name: file.name,
            size: file.size,
            type: file.type,
            status: "done",
          },
        ]
      : [];

    const showRowColumn = Boolean(labels.rowColumn);
    const showStatus = Boolean(labels.rowStatus && labels.statusColumn);
    const isResultStep = activeIndex >= STEP_COUNT - 1;

    return (
      <div
        {...rest}
        ref={ref}
        className={cn("ui-import-wizard", className)}
        aria-label={ariaLabel}
        aria-busy={busyLabel ? true : undefined}
      >
        <Steps
          className="ui-import-wizard__steps"
          items={stepItems}
          orientation={narrow ? "vertical" : "horizontal"}
          aria-label={labels.stepsAriaLabel ?? labels.steps.join(", ")}
          labels={labels.stepStatus ?? EMPTY_STEP_LABELS}
        />

        {busyLabel ? (
          <Progress
            className="ui-import-wizard__progress"
            value={null}
            label={busyLabel}
          />
        ) : null}

        <Card className="ui-import-wizard__content">
          <div className="ui-import-wizard__heading">
            <h2
              ref={titleRef}
              className="ui-import-wizard__title"
              tabIndex={-1}
              data-testid="ui-import-wizard-title"
            >
              {stepTitle}
            </h2>
          </div>

          {activeIndex === 0 ? (
            <div className="ui-import-wizard__step" data-step="file">
              <FileUpload
                value={fileValue}
                onChange={handleFileListChange}
                upload={handleUpload}
                accept={accept}
                maxSizeBytes={maxSizeBytes}
                maxFiles={1}
                labels={fileLabels}
              />
              {downloadTemplate ? (
                <div className="ui-import-wizard__link">
                  <Button variant="link" onClick={downloadTemplate}>
                    {labels.downloadTemplate}
                  </Button>
                </div>
              ) : null}
              {parsed ? (
                <p className="ui-import-wizard__summary">
                  {parsed.rows.length} · {parsed.columns.join(", ")}
                </p>
              ) : null}
              {parseError ? <Alert tone="danger">{parseError}</Alert> : null}
            </div>
          ) : null}

          {activeIndex === 1 ? (
            <div className="ui-import-wizard__step" data-step="map">
              {suggestMapping ? (
                <div className="ui-import-wizard__map-actions">
                  <Button
                    variant="secondary"
                    size="sm"
                    onClick={handleAutoMap}
                  >
                    {labels.autoMap}
                  </Button>
                </div>
              ) : null}
              <TableContainer>
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead scope="col">{labels.targetField}</TableHead>
                      <TableHead scope="col">{labels.sourceColumn}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {targetFields.map((field) => (
                      <TableRow key={field.key}>
                        <TableCell>
                          <span>{field.label}</span>
                          {field.required ? (
                            <span
                              className="ui-import-wizard__required"
                              aria-hidden="true"
                            >
                              *
                            </span>
                          ) : null}
                        </TableCell>
                        <TableCell>
                          <Select
                            value={mapping[field.key] ?? ""}
                            onValueChange={(column) =>
                              handleMap(field.key, column)
                            }
                          >
                            <SelectTrigger
                              aria-label={field.label}
                              aria-required={field.required || undefined}
                            >
                              <SelectValue
                                placeholder={labels.selectColumn}
                              />
                            </SelectTrigger>
                            <SelectContent>
                              {(parsed?.columns ?? []).map((column) => (
                                <SelectItem key={column} value={column}>
                                  {column}
                                </SelectItem>
                              ))}
                            </SelectContent>
                          </Select>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            </div>
          ) : null}

          {activeIndex === 2 ? (
            <div className="ui-import-wizard__step" data-step="preview">
              {validateError ? (
                <Alert tone="danger">{validateError}</Alert>
              ) : null}
              <p className="ui-import-wizard__summary">
                {labels.validSummary(validCount, errorCount)}
              </p>

              {previewRows.length > 0 ? (
                <TableContainer>
                  <Table>
                    <TableHeader>
                      <TableRow>
                        {showRowColumn ? (
                          <TableHead scope="col" numeric>
                            {labels.rowColumn}
                          </TableHead>
                        ) : null}
                        {showStatus ? (
                          <TableHead scope="col">
                            {labels.statusColumn}
                          </TableHead>
                        ) : null}
                        {targetFields.map((field) => (
                          <TableHead key={field.key} scope="col">
                            {field.label}
                          </TableHead>
                        ))}
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {previewRows.map((row, index) => (
                        <TableRow key={`${row.row}-${index}`}>
                          {showRowColumn ? (
                            <TableCell numeric>{row.row}</TableCell>
                          ) : null}
                          {showStatus && labels.rowStatus ? (
                            <TableCell>
                              <Badge
                                tone={
                                  row.status === "valid" ? "success" : "danger"
                                }
                                size="sm"
                                dot
                              >
                                {row.status === "valid"
                                  ? labels.rowStatus.valid
                                  : labels.rowStatus.invalid}
                              </Badge>
                            </TableCell>
                          ) : null}
                          {targetFields.map((field) => (
                            <TableCell key={field.key}>
                              {cellText(
                                row.values?.[field.key] ??
                                  parsed?.rows[index]?.[mapping[field.key]]
                              )}
                            </TableCell>
                          ))}
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              ) : null}

              {errorItems.length > 0 ? (
                <div className="ui-import-wizard__error-block">
                  <ul className="ui-import-wizard__errors">
                    {errorItems.map((item, index) => (
                      <li key={`${item.row}-${item.field}-${index}`}>
                        {labels.rowError(item.row, item.field, item.message)}
                      </li>
                    ))}
                  </ul>
                  {downloadErrors ? (
                    <Button
                      variant="secondary"
                      size="sm"
                      onClick={downloadErrors}
                    >
                      {labels.downloadErrors}
                    </Button>
                  ) : null}
                </div>
              ) : null}
            </div>
          ) : null}

          {activeIndex === 3 ? (
            <div className="ui-import-wizard__step" data-step="confirm">
              <p className="ui-import-wizard__summary">
                {labels.validSummary(validCount, errorCount)}
              </p>
              {allOrNothing && errorCount > 0 ? (
                <p className="ui-import-wizard__hint">
                  {labels.allOrNothing(errorCount)}
                </p>
              ) : null}
              {commitError ? (
                <Alert tone="danger">{commitError}</Alert>
              ) : null}
            </div>
          ) : null}

          {isResultStep ? (
            <div className="ui-import-wizard__step" data-step="result">
              {result?.failure ? (
                <Alert tone="danger">
                  {result.failure.code
                    ? `${result.failure.code}: ${result.failure.message}`
                    : result.failure.message}
                </Alert>
              ) : null}
              <ul className="ui-import-wizard__result-blocks">
                <li>
                  <Badge tone="success">
                    {labels.resultOk(result?.ok ?? 0)}
                  </Badge>
                </li>
                <li>
                  <Badge tone="neutral">
                    {labels.resultSkipped(result?.skipped ?? 0)}
                  </Badge>
                </li>
                <li>
                  <Badge tone="danger">
                    {labels.resultFailed(result?.failed ?? 0)}
                  </Badge>
                </li>
              </ul>
              {result?.errors && result.errors.length > 0 ? (
                <>
                  <ul className="ui-import-wizard__errors">
                    {result.errors.map((item, index) => (
                      <li key={`${item.row}-${item.field}-${index}`}>
                        {labels.rowError(item.row, item.field, item.message)}
                      </li>
                    ))}
                  </ul>
                  {downloadErrors ? (
                    <Button
                      variant="secondary"
                      size="sm"
                      onClick={downloadErrors}
                    >
                      {labels.downloadErrors}
                    </Button>
                  ) : null}
                </>
              ) : null}
            </div>
          ) : null}
        </Card>

        {activeIndex === 1 && unmappedRequired.length > 0 ? (
          <p id={blockedHintId} className="ui-import-wizard__hint">
            {labels.requiredUnmapped}
          </p>
        ) : null}
        {activeIndex === 2 && blocked ? (
          <p id={blockedHintId} className="ui-import-wizard__hint">
            {labels.allOrNothing(errorCount)}
          </p>
        ) : null}

        <div className="ui-import-wizard__footer">
          <div className="ui-import-wizard__footer-start">
            {!isResultStep && onClose ? (
              <Button variant="ghost" onClick={handleCancel}>
                {labels.cancel}
              </Button>
            ) : null}
            {!isResultStep && activeIndex > 0 ? (
              <Button variant="secondary" onClick={handleBack}>
                {labels.back}
              </Button>
            ) : null}
          </div>
          <div className="ui-import-wizard__footer-end">
            {isResultStep ? (
              <>
                <Button variant="secondary" onClick={handleRestart}>
                  {labels.restart}
                </Button>
                <Button variant="primary" onClick={() => onClose?.()}>
                  {labels.close}
                </Button>
              </>
            ) : activeIndex === 3 ? (
              <Button
                variant="primary"
                loading={commitStatus === "committing"}
                onClick={() => {
                  void handleCommit();
                }}
              >
                {labels.commit}
              </Button>
            ) : (
              <Button
                variant="primary"
                disabled={nextDisabled}
                aria-describedby={
                  blocked ||
                  (activeIndex === 1 && unmappedRequired.length > 0)
                    ? blockedHintId
                    : undefined
                }
                onClick={handleAdvance}
              >
                {labels.next}
              </Button>
            )}
          </div>
        </div>

        <div
          className="ui-import-wizard__sr"
          role="status"
          aria-live="polite"
          data-testid="ui-import-wizard-announce"
        >
          {announcement}
        </div>
      </div>
    );
  }
);
