"use client";

import {
  forwardRef,
  useCallback,
  useId,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import {
  Command,
  CommandEmpty,
  CommandInput,
  CommandItem,
  CommandList,
} from "cmdk";

import { cn } from "../../lib/cn";
import { Popover } from "../Popover/Popover";
import { Spinner } from "../Spinner/Spinner";
import "./Combobox.css";

export interface ComboboxItem {
  /** Stable unique value. */
  value: string;
  /** Visible label. */
  label: ReactNode;
  /** Extra match keywords for local filtering. */
  keywords?: string[];
  /** Disable interaction for this option. */
  disabled?: boolean;
}

export interface ComboboxLabels {
  /** Shown when there are no matches — **required** (BR-24). */
  empty: string;
  /** Accessible name of the clear button — **required** (BR-24). */
  clear: string;
  /** Shown while `loading` (optional). */
  loading?: string;
  /** Shown when `error` is set (optional; empty ≠ error). */
  error?: string;
}

export interface ComboboxProps {
  /** Options supplied by the caller (never fetched here). */
  items: ComboboxItem[];
  /** Reusable labels — `empty` and `clear` are required (BR-24). */
  labels: ComboboxLabels;
  /** Multi-select with read-only chips + per-chip remove buttons. */
  multiple?: boolean;
  /** Controlled selection: string|null for single, string[] for multiple. */
  value?: string | string[] | null;
  /** Selection change callback. */
  onValueChange?: (value: string | string[] | null) => void;
  /** Called with the search query when the caller filters server-side. */
  onSearch?: (query: string) => void;
  /** Loading state (spinner + `labels.loading`). */
  loading?: boolean;
  /** Error state (shows `labels.error`; empty ≠ error). */
  error?: boolean;
  /** Disable the trigger. */
  disabled?: boolean;
  /** Content placeholder shown in the trigger. */
  placeholder?: string;
  /** Content placeholder for the search input (falls back to `placeholder`). */
  searchPlaceholder?: string;
  /** Accessible name of the trigger control. */
  ariaLabel?: string;
  /** Accessible name of a chip remove button (per-instance ARIA prop). */
  removeLabel?: (item: ComboboxItem) => string;
  className?: string;
}

function ChevronIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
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

function CrossIcon() {
  return (
    <svg
      width="14"
      height="14"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <path
        d="M4 4L12 12M12 4L4 12"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

function CheckIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
      className="ui-combobox__check"
    >
      <path
        d="M3.5 8.5L6.5 11.5L12.5 5"
        stroke="currentColor"
        strokeWidth="1.6"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

/**
 * Combobox on `cmdk`, wrapped in the modal `Popover` so the list traps focus
 * and returns it to the trigger on `Esc` (BR-09). The primitive never fetches:
 * the caller owns `items` and, for server-side filtering, `onSearch`. Empty is
 * distinct from error; both messages come from `labels`.
 */
export const Combobox = forwardRef<HTMLDivElement, ComboboxProps>(
  function Combobox(
    {
      items,
      labels,
      multiple = false,
      value,
      onValueChange,
      onSearch,
      loading = false,
      error = false,
      disabled = false,
      placeholder,
      searchPlaceholder,
      ariaLabel,
      removeLabel,
      className,
    },
    ref
  ) {
    const [open, setOpen] = useState(false);
    const contextLabelId = useId();
    const valueId = useId();

    const selectedValues = useMemo<string[]>(() => {
      if (multiple) {
        return Array.isArray(value) ? value : [];
      }
      return typeof value === "string" ? [value] : [];
    }, [multiple, value]);

    const selectedItems = useMemo(
      () => items.filter((item) => selectedValues.includes(item.value)),
      [items, selectedValues]
    );

    const hasValue = selectedValues.length > 0;

    const labelForValue = useCallback(
      (itemValue: string) =>
        items.find((item) => item.value === itemValue)?.label ?? itemValue,
      [items]
    );

    const selectItem = useCallback(
      (item: ComboboxItem) => {
        if (item.disabled) {
          return;
        }
        if (multiple) {
          const next = selectedValues.includes(item.value)
            ? selectedValues.filter((candidate) => candidate !== item.value)
            : [...selectedValues, item.value];
          onValueChange?.(next);
          return;
        }
        onValueChange?.(item.value);
        setOpen(false);
      },
      [multiple, onValueChange, selectedValues]
    );

    const clear = useCallback(() => {
      onValueChange?.(multiple ? [] : null);
    }, [multiple, onValueChange]);

    const removeOne = useCallback(
      (itemValue: string) => {
        onValueChange?.(selectedValues.filter((candidate) => candidate !== itemValue));
      },
      [onValueChange, selectedValues]
    );

    const triggerLabel = multiple
      ? placeholder
      : hasValue
        ? labelForValue(selectedValues[0])
        : placeholder;

    const searchLabel = searchPlaceholder ?? placeholder ?? ariaLabel;

    // WCAG 2.5.3: the accessible name must contain the visible text. Keep the
    // caller's `aria-label` when it already contains the shown value (or when
    // there is no label, so the text content names the trigger); otherwise
    // compose the name from a visually hidden context label plus the visible
    // value span — this still reads "level label + chosen value" to SRs.
    const triggerText =
      typeof triggerLabel === "string" || typeof triggerLabel === "number"
        ? String(triggerLabel)
        : null;
    const normalize = (text: string) =>
      text.replace(/\s+/g, " ").trim().toLowerCase();
    const labelIncludesValue =
      ariaLabel != null &&
      triggerText != null &&
      normalize(ariaLabel).includes(normalize(triggerText));
    const useLabelledBy = ariaLabel != null && !labelIncludesValue;

    return (
      <div
        ref={ref}
        className={cn("ui-combobox", className)}
        data-disabled={disabled ? "true" : undefined}
      >
        {multiple && selectedItems.length > 0 ? (
          <div className="ui-combobox__chips">
            {selectedItems.map((item) => (
              <span key={item.value} className="ui-combobox__chip">
                <span className="ui-combobox__chip-label">{item.label}</span>
                <button
                  type="button"
                  className="ui-combobox__chip-remove"
                  aria-label={removeLabel?.(item) ?? labels.clear}
                  onClick={() => removeOne(item.value)}
                >
                  <CrossIcon />
                </button>
              </span>
            ))}
          </div>
        ) : null}
        <div className="ui-combobox__control">
          <Popover
            modal
            className="ui-combobox__popup"
            aria-label={searchLabel ?? labels.empty}
            open={open}
            onOpenChange={setOpen}
            trigger={
              <button
                type="button"
                className="ui-combobox__trigger"
                aria-label={
                  ariaLabel != null && !useLabelledBy ? ariaLabel : undefined
                }
                aria-labelledby={
                  useLabelledBy ? `${contextLabelId} ${valueId}` : undefined
                }
                disabled={disabled}
              >
                {useLabelledBy ? (
                  <span id={contextLabelId} className="ui-combobox__sr">
                    {ariaLabel}
                  </span>
                ) : null}
                <span id={valueId} className="ui-combobox__value">
                  {triggerLabel}
                </span>
                <ChevronIcon />
              </button>
            }
          >
            <Command
              className="ui-combobox__command"
              label={searchLabel}
              shouldFilter={onSearch ? false : true}
            >
              <div className="ui-combobox__search">
                <CommandInput
                  className="ui-combobox__input"
                  placeholder={searchPlaceholder ?? placeholder}
                  aria-label={searchLabel}
                  onValueChange={(query) => onSearch?.(query)}
                />
              </div>
              {loading ? (
                <div className="ui-combobox__status" role="status">
                  <Spinner size="sm" decorative />
                  {labels.loading != null ? (
                    <span>{labels.loading}</span>
                  ) : null}
                </div>
              ) : null}
              {!loading && error ? (
                <div className="ui-combobox__status ui-combobox__status--error" role="status">
                  {labels.error}
                </div>
              ) : null}
              {/* Keep the listbox mounted while loading/error: `CommandInput`
                  always points `aria-controls` at its id, so unmounting it
                  leaves a dangling id (axe `aria-valid-attr-value`). `hidden`
                  makes it 0-pixel; options are simply not rendered. */}
              <CommandList
                className="ui-combobox__list"
                hidden={loading || error}
              >
                {!loading && !error
                  ? items.map((item) => {
                      const selected = selectedValues.includes(item.value);
                      return (
                        <CommandItem
                          key={item.value}
                          value={item.value}
                          keywords={item.keywords}
                          disabled={item.disabled}
                          onSelect={() => selectItem(item)}
                          className={cn(
                            "ui-combobox__item",
                            selected && "ui-combobox__item--selected"
                          )}
                        >
                          <span className="ui-combobox__item-label">
                            {item.label}
                          </span>
                          {selected ? <CheckIcon /> : null}
                        </CommandItem>
                      );
                    })
                  : null}
              </CommandList>
              {!loading && !error ? (
                <CommandEmpty className="ui-combobox__empty">
                  {labels.empty}
                </CommandEmpty>
              ) : null}
            </Command>
          </Popover>
          {hasValue ? (
            <button
              type="button"
              className="ui-combobox__clear"
              aria-label={labels.clear}
              onClick={clear}
            >
              <CrossIcon />
            </button>
          ) : null}
        </div>
      </div>
    );
  }
);
