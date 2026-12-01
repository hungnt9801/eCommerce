"use client";

import {
  forwardRef,
  useCallback,
  useId,
  useRef,
  useState,
  type ChangeEvent,
  type DragEvent,
  type HTMLAttributes,
  type KeyboardEvent,
} from "react";

import { cn } from "../../lib/cn";
import { Badge } from "../../primitives/Badge/Badge";
import { Button } from "../../primitives/Button/Button";
import { IconButton } from "../../primitives/IconButton/IconButton";
import { Progress } from "../../primitives/Progress/Progress";
import "./FileUpload.css";

/** Lifecycle of one uploaded/selected file entry. */
export type UploadFileStatus = "idle" | "uploading" | "done" | "error";

/** One file in the controlled list; the caller owns persistence. */
export interface UploadFile {
  id: string;
  name: string;
  /** Size in bytes. */
  size: number;
  /** MIME type (`file.type`) or an empty string. */
  type: string;
  status: UploadFileStatus;
  /** 0–100 while `status === "uploading"`. */
  progress?: number;
  /** Preview/remote URL; the package never fetches it. */
  url?: string;
  /** Caller-provided failure reason shown next to `labels.failed`. */
  error?: string;
}

/** Second argument of `upload`: cancellation + progress reporting. */
export interface FileUploadContext {
  signal: AbortSignal;
  onProgress: (percent: number) => void;
}

/** Required display strings (`D-353`); the package holds no wording. */
export interface FileUploadLabels {
  dropzone: string;
  browse: string;
  /** Receives the formatted maximum size, e.g. `"5 MB"`. */
  hint: (max: string) => string;
  remove: (name: string) => string;
  retry: (name: string) => string;
  wrongType: (name: string) => string;
  tooLarge: (name: string, max: string) => string;
  tooMany: (max: number) => string;
  uploading: string;
  failed: string;
  /** Optional badge text for a chosen but not yet sent file. */
  selected?: string;
  /** Optional badge text for a finished file. */
  done?: string;
  /** Accessible text for the remove icon (falls back to `remove`). */
  removeLabel?: (name: string) => string;
}

export interface FileUploadProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange"> {
  /** Controlled list of files. */
  value: UploadFile[];
  onChange: (files: UploadFile[]) => void;
  /**
   * Optional uploader. Without it the component only selects files and never
   * sends anything (BR-05); with it, the package still performs no `fetch`.
   */
  upload?: (file: File, context: FileUploadContext) => Promise<UploadFile>;
  /** Comma-separated accept list (mime types and/or `.ext`). */
  accept?: string;
  /** Per-file size limit in bytes (default 5 MB). */
  maxSizeBytes?: number;
  /** Maximum number of non-rejected entries (default 1). */
  maxFiles?: number;
  /** Allow selecting more than one file at a time (default false). */
  multiple?: boolean;
  /** Required labels (`D-353`). */
  labels: FileUploadLabels;
  disabled?: boolean;
  readOnly?: boolean;
}

const DEFAULT_MAX_SIZE = 5 * 1024 * 1024;

let idCounter = 0;

function nextId(): string {
  idCounter += 1;
  return `ui-file-${Date.now()}-${idCounter}`;
}

function formatBytes(bytes: number): string {
  if (bytes >= 1024 * 1024) {
    const mb = new Intl.NumberFormat("vi-VN", {
      maximumFractionDigits: 1,
    }).format(bytes / (1024 * 1024));
    return `${mb} MB`;
  }
  if (bytes >= 1024) {
    const kb = new Intl.NumberFormat("vi-VN", {
      maximumFractionDigits: 1,
    }).format(bytes / 1024);
    return `${kb} KB`;
  }
  return `${bytes} B`;
}

function matchesAccept(file: File, accept: string | undefined): boolean {
  if (!accept) return true;
  const rules = accept
    .split(",")
    .map((rule) => rule.trim().toLowerCase())
    .filter(Boolean);
  if (rules.length === 0) return true;
  const name = file.name.toLowerCase();
  const type = file.type.toLowerCase();
  return rules.some((rule) => {
    if (rule.startsWith(".")) return name.endsWith(rule);
    if (rule.endsWith("/*")) return type.startsWith(rule.slice(0, -1));
    return type === rule;
  });
}

function isImage(file: UploadFile): boolean {
  return file.type.startsWith("image/");
}

function preview(file: File): string | undefined {
  if (typeof URL === "undefined" || typeof URL.createObjectURL !== "function") {
    return undefined;
  }
  return URL.createObjectURL(file);
}

function revoke(url: string | undefined): void {
  if (
    url &&
    url.startsWith("blob:") &&
    typeof URL !== "undefined" &&
    typeof URL.revokeObjectURL === "function"
  ) {
    URL.revokeObjectURL(url);
  }
}

function TrashIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M3 4.5H13M6.5 2.5H9.5M5 4.5L5.5 13H10.5L11 4.5M6.75 6.5V11M9.25 6.5V11"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function RetryIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M13 8A5 5 0 1 1 11.1 4.2M13 2.5V5.5H10"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

function FileIcon() {
  return (
    <svg viewBox="0 0 24 24" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M14 3H7A2 2 0 0 0 5 5V19A2 2 0 0 0 7 21H17A2 2 0 0 0 19 19V8L14 3Z"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinejoin="round"
      />
      <path d="M14 3V8H19" stroke="currentColor" strokeWidth="1.4" />
    </svg>
  );
}

function UploadIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M12 16V4M12 4L7 9M12 4L17 9M4 16V19A1 1 0 0 0 5 20H19A1 1 0 0 0 20 19V16"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

/**
 * Dropzone file picker (06 §3.5.1/§6.4). It is a **controlled** list: every
 * change (select, progress, retry, remove) is emitted through `onChange`; the
 * component performs **no** network request. A hidden `input[type=file]` is
 * linked to the dropzone by `Label`/`htmlFor` so pointer and keyboard share one
 * control. Invalid files are rejected **per file** with their own reason and do
 * not drop the valid ones.
 */
export const FileUpload = forwardRef<HTMLDivElement, FileUploadProps>(
  function FileUpload(
    {
      value,
      onChange,
      upload,
      accept,
      maxSizeBytes = DEFAULT_MAX_SIZE,
      maxFiles = 1,
      multiple = false,
      labels,
      disabled = false,
      readOnly = false,
      className,
      onDragEnter,
      onDragOver,
      onDragLeave,
      onDrop,
      ...rest
    },
    ref
  ) {
    const inputId = useId();
    const inputRef = useRef<HTMLInputElement>(null);
    const valueRef = useRef(value);
    const rawRef = useRef<Map<string, File>>(new Map());
    const controllersRef = useRef<Map<string, AbortController>>(new Map());
    const dragDepthRef = useRef(0);
    const [dragging, setDragging] = useState(false);
    const [announce, setAnnounce] = useState("");

    valueRef.current = value;

    const locked = disabled || readOnly;
    const maxLabel = formatBytes(maxSizeBytes);

    const patch = useCallback(
      (id: string, partial: Partial<UploadFile>) => {
        const next = valueRef.current.map((entry) =>
          entry.id === id ? { ...entry, ...partial } : entry
        );
        valueRef.current = next;
        onChange(next);
      },
      [onChange]
    );

    const startUpload = useCallback(
      (entry: UploadFile, file: File) => {
        const uploader = upload;
        if (!uploader) return;

        controllersRef.current.get(entry.id)?.abort();
        const controller = new AbortController();
        controllersRef.current.set(entry.id, controller);
        patch(entry.id, {
          status: "uploading",
          progress: 0,
          error: undefined,
        });

        void uploader(file, {
          signal: controller.signal,
          onProgress: (percent) => {
            if (controller.signal.aborted) return;
            patch(entry.id, {
              progress: Math.max(0, Math.min(100, Math.round(percent))),
            });
          },
        })
          .then((result) => {
            if (controller.signal.aborted) return;
            patch(entry.id, {
              ...result,
              id: entry.id,
              name: entry.name,
              size: entry.size,
              type: entry.type,
              status: "done",
              progress: 100,
            });
            setAnnounce(labels.done ? `${labels.done}: ${entry.name}` : "");
          })
          .catch((error: unknown) => {
            if (controller.signal.aborted) return;
            patch(entry.id, {
              status: "error",
              error:
                error instanceof Error && error.message
                  ? error.message
                  : undefined,
            });
            setAnnounce(`${labels.failed}: ${entry.name}`);
          })
          .finally(() => {
            controllersRef.current.delete(entry.id);
          });
      },
      [labels.done, labels.failed, patch, upload]
    );

    const acceptFiles = useCallback(
      (files: File[]) => {
        if (locked || files.length === 0) return;

        const next = [...valueRef.current];
        const acceptedCount = next.filter(
          (entry) => entry.status !== "error"
        ).length;
        let slots = Math.max(0, maxFiles - acceptedCount);
        const firstRejection: string[] = [];

        for (const file of files) {
          const id = nextId();
          if (!matchesAccept(file, accept)) {
            firstRejection.push(labels.wrongType(file.name));
            next.push({
              id,
              name: file.name,
              size: file.size,
              type: file.type,
              status: "error",
              error: labels.wrongType(file.name),
            });
            continue;
          }
          if (file.size > maxSizeBytes) {
            const reason = labels.tooLarge(file.name, maxLabel);
            firstRejection.push(reason);
            next.push({
              id,
              name: file.name,
              size: file.size,
              type: file.type,
              status: "error",
              error: reason,
            });
            continue;
          }
          if (slots <= 0) {
            const reason = labels.tooMany(maxFiles);
            firstRejection.push(reason);
            next.push({
              id,
              name: file.name,
              size: file.size,
              type: file.type,
              status: "error",
              error: reason,
            });
            continue;
          }

          slots -= 1;
          const entry: UploadFile = {
            id,
            name: file.name,
            size: file.size,
            type: file.type,
            status: "idle",
            url: file.type.startsWith("image/") ? preview(file) : undefined,
          };
          rawRef.current.set(id, file);
          next.push(entry);
        }

        valueRef.current = next;
        onChange(next);
        setAnnounce(
          firstRejection.length > 0
            ? firstRejection[0]
            : upload
              ? labels.uploading
              : ""
        );

        // Kick off uploads only for the accepted (non-error) entries.
        if (upload) {
          for (const entry of next) {
            const raw = rawRef.current.get(entry.id);
            if (raw && entry.status === "idle") startUpload(entry, raw);
          }
        }
      },
      [
        accept,
        labels,
        locked,
        maxFiles,
        maxLabel,
        maxSizeBytes,
        onChange,
        startUpload,
        upload,
      ]
    );

    const handleInputChange = (event: ChangeEvent<HTMLInputElement>) => {
      const files = event.target.files ? Array.from(event.target.files) : [];
      acceptFiles(files);
      event.target.value = "";
    };

    const handleDragEnter = (event: DragEvent<HTMLLabelElement>) => {
      onDragEnter?.(event as unknown as DragEvent<HTMLDivElement>);
      if (locked) return;
      dragDepthRef.current += 1;
      setDragging(true);
    };

    const handleDragOver = (event: DragEvent<HTMLLabelElement>) => {
      onDragOver?.(event as unknown as DragEvent<HTMLDivElement>);
      if (locked) return;
      event.preventDefault();
      setDragging(true);
    };

    const handleDragLeave = (event: DragEvent<HTMLLabelElement>) => {
      onDragLeave?.(event as unknown as DragEvent<HTMLDivElement>);
      dragDepthRef.current = Math.max(0, dragDepthRef.current - 1);
      if (dragDepthRef.current === 0) setDragging(false);
    };

    const handleDrop = (event: DragEvent<HTMLLabelElement>) => {
      onDrop?.(event as unknown as DragEvent<HTMLDivElement>);
      dragDepthRef.current = 0;
      setDragging(false);
      if (locked) return;
      event.preventDefault();
      const files = event.dataTransfer?.files
        ? Array.from(event.dataTransfer.files)
        : [];
      acceptFiles(files);
    };

    const remove = (entry: UploadFile) => {
      if (locked) return;
      controllersRef.current.get(entry.id)?.abort();
      controllersRef.current.delete(entry.id);
      revoke(entry.url);
      rawRef.current.delete(entry.id);
      const next = valueRef.current.filter((item) => item.id !== entry.id);
      valueRef.current = next;
      onChange(next);
      setAnnounce(labels.remove(entry.name));
    };

    const retry = (entry: UploadFile) => {
      if (locked || !upload) return;
      const raw = rawRef.current.get(entry.id);
      if (!raw) return;
      startUpload(entry, raw);
    };

    const handleItemKeyDown = (
      event: KeyboardEvent<HTMLButtonElement>,
      entry: UploadFile
    ) => {
      if (event.key !== "Delete") return;
      if (locked) return;
      event.preventDefault();
      remove(entry);
    };

    return (
      <div ref={ref} className={cn("ui-file-upload", className)} {...rest}>
        <label
          htmlFor={inputId}
          className="ui-file-upload__dropzone"
          data-dragging={dragging ? "true" : undefined}
          data-disabled={locked ? "true" : undefined}
          aria-disabled={locked || undefined}
          onDragEnter={handleDragEnter}
          onDragOver={handleDragOver}
          onDragLeave={handleDragLeave}
          onDrop={handleDrop}
        >
          <input
            ref={inputRef}
            id={inputId}
            type="file"
            className="ui-file-upload__sr"
            accept={accept}
            multiple={multiple}
            disabled={locked}
            onChange={handleInputChange}
            data-testid="ui-file-upload-input"
          />
          <span className="ui-file-upload__icon" aria-hidden="true">
            <UploadIcon />
          </span>
          <span className="ui-file-upload__main">{labels.dropzone}</span>
          <span className="ui-file-upload__hint">
            {labels.hint(maxLabel)}
          </span>
          <Button
            variant="secondary"
            size="sm"
            disabled={locked}
            onClick={(event) => {
              event.preventDefault();
              inputRef.current?.click();
            }}
          >
            {labels.browse}
          </Button>
        </label>

        <div
          className="ui-file-upload__sr"
          role="status"
          aria-live="polite"
        >
          {announce}
        </div>

        {value.length > 0 ? (
          <ul className="ui-file-upload__list" aria-label={labels.dropzone}>
            {value.map((entry) => {
              const canRemove = !locked;
              const statusText =
                entry.status === "error"
                  ? labels.failed
                  : entry.status === "uploading"
                    ? labels.uploading
                    : entry.status === "done"
                      ? labels.done
                      : labels.selected;
              const tone =
                entry.status === "error"
                  ? "danger"
                  : entry.status === "done"
                    ? "success"
                    : entry.status === "uploading"
                      ? "info"
                      : "neutral";
              return (
                <li
                  key={entry.id}
                  className="ui-file-upload__item"
                  aria-busy={entry.status === "uploading" || undefined}
                >
                  <span className="ui-file-upload__thumb">
                    {isImage(entry) && entry.url ? (
                      <img
                        src={entry.url}
                        alt=""
                        width={40}
                        height={40}
                        className="ui-file-upload__thumb-img"
                      />
                    ) : (
                      <FileIcon />
                    )}
                  </span>
                  <span className="ui-file-upload__body">
                    <span
                      className="ui-file-upload__name"
                      title={entry.name}
                    >
                      {entry.name}
                    </span>
                    <span className="ui-file-upload__meta">
                      {formatBytes(entry.size)}
                      {entry.type ? ` · ${entry.type}` : ""}
                    </span>
                    {entry.status === "error" && entry.error ? (
                      <span className="ui-file-upload__error">
                        {entry.error}
                      </span>
                    ) : null}
                    {entry.status === "uploading" ? (
                      <Progress
                        value={entry.progress ?? null}
                        label={labels.uploading}
                        size="sm"
                        className="ui-file-upload__progress"
                      />
                    ) : null}
                  </span>
                  {statusText ? (
                    <Badge tone={tone} size="sm" dot>
                      {statusText}
                    </Badge>
                  ) : null}
                  <span className="ui-file-upload__actions">
                    {entry.status === "error" && upload ? (
                      <IconButton
                        aria-label={labels.retry(entry.name)}
                        variant="ghost"
                        size="sm"
                        disabled={locked}
                        onClick={() => retry(entry)}
                        onKeyDown={(event) => handleItemKeyDown(event, entry)}
                      >
                        <RetryIcon />
                      </IconButton>
                    ) : null}
                    {canRemove ? (
                      <IconButton
                        aria-label={labels.remove(entry.name)}
                        variant="ghost"
                        size="sm"
                        onClick={() => remove(entry)}
                        onKeyDown={(event) => handleItemKeyDown(event, entry)}
                      >
                        <TrashIcon />
                      </IconButton>
                    ) : null}
                  </span>
                </li>
              );
            })}
          </ul>
        ) : null}
      </div>
    );
  }
);
