"use client";

import {
  forwardRef,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type FormEvent,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { resolveDefaultStorage, type UiStorage } from "../../lib/storage";
import { AlertDialog } from "../../primitives/AlertDialog/AlertDialog";
import { Button } from "../../primitives/Button/Button";
import { Card } from "../../primitives/Card/Card";
import { Dialog } from "../../primitives/Dialog/Dialog";
import {
  DropdownMenu,
  type MenuItem,
} from "../../primitives/DropdownMenu/DropdownMenu";
import { Input } from "../../primitives/Input/Input";
import "./FilterBar.css";

/**
 * Filter bar pattern (`UI-45`, BR-11/BR-12, `D-359`). One flex-wrap row of
 * caller-supplied controls (pill inputs, `Select`, `DatePicker`) plus submit,
 * reset and saved-filter affordances.
 *
 * Pending values are read from the wrapping `<form>` at submit time, so `Enter`
 * in a text input or a click on the submit button sends exactly the values the
 * user is typing — never a debounced echo while typing (BR-11). With `asForm`
 * the form keeps `method`/`action` for the no-JS fallback.
 *
 * Saved filters are caller-owned (`savedFilters`) plus a v1 localStorage copy
 * behind `storageKey`/`UiStorage` (`D-359` ③, `01` §13.4). The pattern never
 * touches `window` directly and never reads storage during SSR.
 */

export interface SavedFilter {
  id: string;
  name: string;
  filters: Record<string, unknown>;
}

export interface FilterBarLabels {
  /** Submit button label. */
  submit: string;
  /** Reset button, only rendered while filters are applied. */
  reset: string;
  /** Saved-filter menu trigger label. */
  savedTitle: string;
  /** Menu item that opens the naming dialog. */
  saveCurrent: string;
  /** Group label above the saved list. */
  savedHeading: string;
  applySaved: (name: string) => string;
  deleteSaved: (name: string) => string;
  appliedCount: (count: number) => string;
  dialogTitle: string;
  dialogDescription: string;
  nameLabel: string;
  namePlaceholder: string;
  confirm: string;
  cancel: string;
  /** Accessible name of the dialog close button. */
  close: string;
  /** Reminder that saved filters stay on this device (`01` §13.4). */
  storageNote: string;
  overwriteTitle: string;
  overwriteDescription: (name: string) => string;
  deleteTitle: string;
  deleteDescription: (name: string) => string;
}

export interface FilterBarProps
  extends Omit<HTMLAttributes<HTMLElement>, "onSubmit" | "children"> {
  /** Filter controls (Input/Select/DatePicker) — each with a label. */
  children?: ReactNode;
  /** Receives the **pending** values, not the last applied set (BR-11). */
  onSubmit?: (filters: Record<string, unknown>) => void;
  onReset?: () => void;
  /** Render a real `<form>` with `method`/`action` for the no-JS fallback. */
  asForm?: boolean;
  action?: string;
  method?: "get" | "post";
  appliedCount?: number;
  resultText?: ReactNode;
  savedFilters?: SavedFilter[];
  onApplySaved?: (filters: Record<string, unknown>) => void;
  onSaveFilter?: (name: string, filters: Record<string, unknown>) => void;
  onDeleteSaved?: (id: string) => void;
  /** Enables the v1 localStorage copy of saved filters (`D-359` ③). */
  storageKey?: string;
  /** Storage adapter; defaults to `window.localStorage` on the client only. */
  storage?: UiStorage;
  labels: FilterBarLabels;
  disabled?: boolean;
}

let savedFilterSeq = 0;

function createSavedFilterId(): string {
  savedFilterSeq += 1;
  return `saved-filter-${savedFilterSeq}`;
}

function readFormFilters(form: HTMLFormElement | null): Record<string, unknown> {
  if (!form) return {};
  const filters: Record<string, unknown> = {};
  new FormData(form).forEach((value, key) => {
    if (typeof value !== "string") return;
    const existing = filters[key];
    if (existing === undefined) filters[key] = value;
    else if (Array.isArray(existing)) existing.push(value);
    else filters[key] = [existing, value];
  });
  return filters;
}

function isSavedFilter(value: unknown): value is SavedFilter {
  if (value == null || typeof value !== "object") return false;
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate.id === "string" &&
    typeof candidate.name === "string" &&
    candidate.filters != null &&
    typeof candidate.filters === "object"
  );
}

function ChevronDownIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M4 6L8 10L12 6"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export const FilterBar = forwardRef<HTMLElement, FilterBarProps>(
  function FilterBar(
    {
      children,
      onSubmit,
      onReset,
      asForm = false,
      action,
      method = "get",
      appliedCount = 0,
      resultText,
      savedFilters = [],
      onApplySaved,
      onSaveFilter,
      onDeleteSaved,
      storageKey,
      storage,
      labels,
      disabled = false,
      className,
      ...rest
    },
    ref
  ) {
    const formRef = useRef<HTMLFormElement | null>(null);
    const nameInputId = useId();
    const [persisted, setPersisted] = useState<SavedFilter[]>([]);
    const [saveOpen, setSaveOpen] = useState(false);
    const [saveName, setSaveName] = useState("");
    const [pendingFilters, setPendingFilters] = useState<Record<string, unknown>>(
      {}
    );
    const [overwrite, setOverwrite] = useState<{
      name: string;
      filters: Record<string, unknown>;
    } | null>(null);
    const [deleteTarget, setDeleteTarget] = useState<SavedFilter | null>(null);

    useEffect(() => {
      if (!storageKey) {
        setPersisted([]);
        return;
      }
      const store = storage ?? resolveDefaultStorage();
      if (!store) return;
      let raw: string | null = null;
      try {
        raw = store.getItem(storageKey);
      } catch {
        return;
      }
      if (raw === null) return;
      try {
        const parsed: unknown = JSON.parse(raw);
        if (Array.isArray(parsed)) {
          setPersisted(parsed.filter(isSavedFilter));
        }
      } catch {
        // Corrupt JSON: keep the caller-provided list only.
      }
    }, [storageKey, storage]);

    const mergedSaved = useMemo(() => {
      const byName = new Map<string, SavedFilter>();
      for (const entry of savedFilters) byName.set(entry.name, entry);
      // The local copy is the most recent edit of a same-named filter.
      for (const entry of persisted) byName.set(entry.name, entry);
      return Array.from(byName.values());
    }, [savedFilters, persisted]);

    const writePersisted = (next: SavedFilter[]) => {
      setPersisted(next);
      if (!storageKey) return;
      const store = storage ?? resolveDefaultStorage();
      if (!store) return;
      try {
        store.setItem(storageKey, JSON.stringify(next));
      } catch {
        // Storage full / private mode: keep the in-memory list.
      }
    };

    const readFilters = (): Record<string, unknown> =>
      readFormFilters(formRef.current);

    const submit = () => {
      if (disabled) return;
      onSubmit?.(readFilters());
    };

    const handleFormSubmit = (event: FormEvent<HTMLFormElement>) => {
      event.preventDefault();
      submit();
    };

    // `Enter` in a text input is a submit (BR-11). Attached to the form element
    // itself: a form is not an interactive role, so jsx-a11y would reject a JSX
    // handler, and the browser default would otherwise double-submit.
    useEffect(() => {
      const form = formRef.current;
      if (!form) return;
      const handleEnter = (event: globalThis.KeyboardEvent) => {
        if (event.key !== "Enter" || event.defaultPrevented) return;
        const target = event.target;
        if (!(target instanceof HTMLInputElement)) return;
        if (
          ["button", "submit", "reset", "checkbox", "radio", "file"].includes(
            target.type
          )
        ) {
          return;
        }
        // Portalled dialogs are outside the form's DOM subtree.
        if (target.closest("[role='dialog'],[role='alertdialog']")) return;
        event.preventDefault();
        if (disabled) return;
        onSubmit?.(readFormFilters(form));
      };
      form.addEventListener("keydown", handleEnter);
      return () => form.removeEventListener("keydown", handleEnter);
    }, [disabled, onSubmit]);

    const openSaveDialog = () => {
      setPendingFilters(readFilters());
      setSaveName("");
      setSaveOpen(true);
    };

    const finalizeSave = (
      name: string,
      filters: Record<string, unknown>
    ) => {
      const trimmed = name.trim();
      if (!trimmed) return;
      const existing = mergedSaved.find((entry) => entry.name === trimmed);
      const entry: SavedFilter = {
        id: existing?.id ?? createSavedFilterId(),
        name: trimmed,
        filters,
      };
      writePersisted([
        ...persisted.filter((item) => item.name !== trimmed),
        entry,
      ]);
      onSaveFilter?.(trimmed, filters);
    };

    const confirmSave = () => {
      const trimmed = saveName.trim();
      if (!trimmed) return;
      const duplicate = mergedSaved.some((entry) => entry.name === trimmed);
      setSaveOpen(false);
      if (duplicate) {
        setOverwrite({ name: trimmed, filters: pendingFilters });
        return;
      }
      finalizeSave(trimmed, pendingFilters);
    };

    const confirmDelete = () => {
      if (!deleteTarget) return;
      onDeleteSaved?.(deleteTarget.id);
      writePersisted(
        persisted.filter(
          (entry) =>
            entry.id !== deleteTarget.id && entry.name !== deleteTarget.name
        )
      );
      setDeleteTarget(null);
    };

    const menuItems: MenuItem[] = [
      { label: labels.saveCurrent, onSelect: openSaveDialog },
    ];
    if (mergedSaved.length > 0) {
      menuItems.push(
        { type: "separator" },
        { type: "label", label: labels.savedHeading },
        ...mergedSaved.map<MenuItem>((entry) => ({
          label: labels.applySaved(entry.name),
          onSelect: () => onApplySaved?.(entry.filters),
        })),
        { type: "separator" },
        ...mergedSaved.map<MenuItem>((entry) => ({
          label: labels.deleteSaved(entry.name),
          destructive: true,
          onSelect: () => setDeleteTarget(entry),
        }))
      );
    }

    return (
      <Card
        {...rest}
        ref={ref}
        padding="none"
        className={cn("ui-filterbar", className)}
      >
        <form
          ref={formRef}
          className="ui-filterbar__form"
          method={asForm ? method : undefined}
          action={asForm ? action : undefined}
          onSubmit={handleFormSubmit}
        >
          <div className="ui-filterbar__fields">{children}</div>

          <div className="ui-filterbar__actions">
            <Button type="submit" variant="primary" disabled={disabled}>
              {labels.submit}
            </Button>
            {appliedCount > 0 ? (
              <Button
                type="button"
                variant="ghost"
                onClick={() => onReset?.()}
                disabled={disabled}
              >
                {labels.reset}
              </Button>
            ) : null}
            <DropdownMenu
              trigger={
                <Button
                  type="button"
                  variant="secondary"
                  iconEnd={<ChevronDownIcon />}
                  disabled={disabled}
                >
                  {labels.savedTitle}
                </Button>
              }
              items={menuItems}
            />
          </div>

          <div className="ui-filterbar__meta">
            {appliedCount > 0 ? (
              <span>{labels.appliedCount(appliedCount)}</span>
            ) : null}
            {resultText != null ? <span>{resultText}</span> : null}
          </div>
        </form>

        <Dialog
          open={saveOpen}
          onOpenChange={setSaveOpen}
          title={labels.dialogTitle}
          description={labels.dialogDescription}
          labels={{ close: labels.close }}
          footer={
            <>
              <Button variant="secondary" onClick={() => setSaveOpen(false)}>
                {labels.cancel}
              </Button>
              <Button
                variant="primary"
                onClick={confirmSave}
                disabled={!saveName.trim()}
              >
                {labels.confirm}
              </Button>
            </>
          }
        >
          <label className="ui-filterbar__field" htmlFor={nameInputId}>
            <span>{labels.nameLabel}</span>
            <Input
              id={nameInputId}
              value={saveName}
              placeholder={labels.namePlaceholder}
              onChange={(event) => setSaveName(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  event.preventDefault();
                  confirmSave();
                }
              }}
            />
          </label>
          <p className="ui-filterbar__note">{labels.storageNote}</p>
        </Dialog>

        <AlertDialog
          open={overwrite !== null}
          onOpenChange={(open) => {
            if (!open) setOverwrite(null);
          }}
          title={labels.overwriteTitle}
          description={
            overwrite
              ? labels.overwriteDescription(overwrite.name)
              : undefined
          }
          labels={{ confirm: labels.confirm, cancel: labels.cancel }}
          onConfirm={() => {
            if (overwrite) finalizeSave(overwrite.name, overwrite.filters);
          }}
        />

        <AlertDialog
          open={deleteTarget !== null}
          onOpenChange={(open) => {
            if (!open) setDeleteTarget(null);
          }}
          title={labels.deleteTitle}
          description={
            deleteTarget
              ? labels.deleteDescription(deleteTarget.name)
              : undefined
          }
          labels={{ confirm: labels.confirm, cancel: labels.cancel }}
          onConfirm={confirmDelete}
        />
      </Card>
    );
  }
);
