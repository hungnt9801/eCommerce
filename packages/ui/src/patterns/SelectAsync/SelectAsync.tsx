"use client";

import {
  forwardRef,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { Combobox, type ComboboxItem } from "../../primitives/Combobox/Combobox";
import "./SelectAsync.css";

/** One option supplied by the caller; the component never fetches. */
export interface SelectAsyncOption {
  value: string;
  label: string;
  description?: string;
  disabled?: boolean;
}

/** A page returned by `loadOptions`. `hasMore`/`nextCursor` are echoed back. */
export interface SelectAsyncPage {
  items: SelectAsyncOption[];
  hasMore?: boolean;
  nextCursor?: string | null;
}

/** Second argument of `loadOptions`: cancellation signal and optional cursor. */
export interface SelectAsyncLoadContext {
  signal: AbortSignal;
  cursor?: string | null;
}

export type SelectAsyncLoadOptions = (
  query: string,
  context: SelectAsyncLoadContext
) => Promise<SelectAsyncPage>;

/** Resolves the label for an already-selected value (initial display). */
export type SelectAsyncLoadSelected = (
  value: string
) => Promise<SelectAsyncOption | null>;

export interface SelectAsyncLabels {
  loading: string;
  empty: string;
  error: string;
  retry: string;
  clear: string;
  placeholder?: string;
  searchPlaceholder?: string;
}

export interface SelectAsyncProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange"> {
  /** `string` (single) or `string[]` (multiple); `null`/`[]` = empty. */
  value: string | string[] | null;
  onValueChange: (value: string | string[] | null) => void;
  /** **Required** loader — the package performs **no** `fetch` itself. */
  loadOptions: SelectAsyncLoadOptions;
  /** Optional label resolver for a value not present in the loaded page. */
  loadSelected?: SelectAsyncLoadSelected;
  /** Reusable labels — all five status strings are required (`D-353`). */
  labels: SelectAsyncLabels;
  /** Multi-select with read-only chips. */
  multiple?: boolean;
  /** Debounce for typed queries (default 300 ms). */
  debounceMs?: number;
  /** Characters required before searching (default 0); empty query always loads. */
  minChars?: number;
  /** Instance cache keyed by query; pass a `Map` to share between mounts. */
  cache?: Map<string, SelectAsyncPage>;
  disabled?: boolean;
  /** Accessible name of the trigger (falls back to `labels.placeholder`). */
  ariaLabel?: string;
}

type Status = "loading" | "ready" | "error";

function renderOption(option: SelectAsyncOption): ReactNode {
  if (!option.description) return option.label;
  return (
    <span className="ui-select-async__option">
      <span className="ui-select-async__option-label">{option.label}</span>
      <span className="ui-select-async__option-desc">{option.description}</span>
    </span>
  );
}

/**
 * Server-side combobox (06 BR-16). It composes the `Combobox` primitive (cmdk
 * roles, arrow keys, modal popover, focus return) and owns only the request
 * lifecycle: debounce, abort the previous request, ignore a response whose
 * request sequence was superseded, and keep an instance `Map` cache. The
 * package calls **no** endpoint — the caller supplies `loadOptions`.
 *
 * Loading, empty and error are three distinct visual states; error offers a
 * retry and empty is not an error. Options load on mount (`query=""`) and on
 * each settled query; opening the popover reuses the cached first page.
 */
export const SelectAsync = forwardRef<HTMLDivElement, SelectAsyncProps>(
  function SelectAsync(
    {
      value,
      onValueChange,
      loadOptions,
      loadSelected,
      labels,
      multiple = false,
      debounceMs = 300,
      minChars = 0,
      cache,
      disabled = false,
      ariaLabel,
      className,
      ...rest
    },
    ref
  ) {
    const [options, setOptions] = useState<SelectAsyncOption[]>([]);
    const [status, setStatus] = useState<Status>("loading");
    const [query, setQuery] = useState("");
    const [selectedOptions, setSelectedOptions] = useState<
      Record<string, SelectAsyncOption>
    >({});

    const cacheRef = useRef<Map<string, SelectAsyncPage>>(
      cache ?? new Map<string, SelectAsyncPage>()
    );
    const loadOptionsRef = useRef(loadOptions);
    const controllerRef = useRef<AbortController | null>(null);
    const requestIdRef = useRef(0);
    const pendingSelectedRef = useRef<Set<string>>(new Set());
    const resolvedSelectedRef = useRef<Map<string, SelectAsyncOption>>(new Map());
    const mountedRef = useRef(true);

    useEffect(() => {
      loadOptionsRef.current = loadOptions;
    }, [loadOptions]);

    useEffect(() => {
      if (cache) cacheRef.current = cache;
    }, [cache]);

    useEffect(() => {
      mountedRef.current = true;
      return () => {
        mountedRef.current = false;
        controllerRef.current?.abort();
      };
    }, []);

    const runLoad = useCallback(
      async (nextQuery: string) => {
        // `minChars` gates typed searches only; the default (empty) page must
        // still load so the control is not blank before the first keystroke.
        if (nextQuery !== "" && nextQuery.length < minChars) {
          controllerRef.current?.abort();
          requestIdRef.current += 1;
          setOptions([]);
          setStatus("ready");
          return;
        }

        const cached = cacheRef.current.get(nextQuery);
        if (cached) {
          controllerRef.current?.abort();
          requestIdRef.current += 1;
          setOptions(cached.items);
          setStatus("ready");
          return;
        }

        controllerRef.current?.abort();
        const controller = new AbortController();
        controllerRef.current = controller;
        const requestId = requestIdRef.current + 1;
        requestIdRef.current = requestId;
        setStatus("loading");

        try {
          const page = await loadOptionsRef.current(nextQuery, {
            signal: controller.signal,
          });
          // A newer request owns the UI now; drop this (possibly aborted)
          // response instead of letting it overwrite fresh results.
          if (requestId !== requestIdRef.current) return;
          cacheRef.current.set(nextQuery, page);
          setOptions(page.items);
          setStatus("ready");
        } catch {
          if (requestId !== requestIdRef.current || controller.signal.aborted) {
            return;
          }
          setStatus("error");
        }
      },
      [minChars]
    );

    useEffect(() => {
      if (query === "" || debounceMs <= 0) {
        void runLoad(query);
        return;
      }
      const timer = setTimeout(() => void runLoad(query), debounceMs);
      return () => clearTimeout(timer);
    }, [query, debounceMs, runLoad]);

    const retry = useCallback(() => {
      void runLoad(query);
    }, [runLoad, query]);

    // Resolve labels for values the current page does not contain.
    useEffect(() => {
      if (!loadSelected) return;
      const values = multiple
        ? Array.isArray(value)
          ? value
          : []
        : typeof value === "string"
          ? [value]
          : [];
      values.forEach((itemValue) => {
        if (
          resolvedSelectedRef.current.has(itemValue) ||
          pendingSelectedRef.current.has(itemValue)
        ) {
          return;
        }
        pendingSelectedRef.current.add(itemValue);
        void loadSelected(itemValue)
          .then((option) => {
            pendingSelectedRef.current.delete(itemValue);
            if (!option) return;
            resolvedSelectedRef.current.set(itemValue, option);
            if (mountedRef.current) {
              setSelectedOptions((previous) => ({
                ...previous,
                [itemValue]: option,
              }));
            }
          })
          .catch(() => {
            pendingSelectedRef.current.delete(itemValue);
          });
      });
    }, [value, multiple, loadSelected]);

    const items = useMemo<ComboboxItem[]>(() => {
      const byValue = new Map<string, SelectAsyncOption>();
      options.forEach((option) => byValue.set(option.value, option));
      Object.values(selectedOptions).forEach((option) => {
        if (!byValue.has(option.value)) byValue.set(option.value, option);
      });
      return Array.from(byValue.values()).map((option) => ({
        value: option.value,
        label: renderOption(option),
        disabled: option.disabled,
      }));
    }, [options, selectedOptions]);

    const handleValueChange = useCallback(
      (next: string | string[] | null) => {
        onValueChange(next);
        // Reset the search so the next open starts on the default page again.
        setQuery("");
      },
      [onValueChange]
    );

    return (
      <div ref={ref} className={cn("ui-select-async", className)} {...rest}>
        <Combobox
          items={items}
          labels={{
            empty: labels.empty,
            clear: labels.clear,
            loading: labels.loading,
            error: labels.error,
          }}
          multiple={multiple}
          value={value}
          onValueChange={handleValueChange}
          onSearch={setQuery}
          loading={status === "loading"}
          error={status === "error"}
          disabled={disabled}
          placeholder={labels.placeholder}
          searchPlaceholder={labels.searchPlaceholder ?? labels.placeholder}
          ariaLabel={ariaLabel ?? labels.placeholder}
        />
        {status === "error" ? (
          <div className="ui-select-async__error" role="alert">
            <span className="ui-select-async__error-text">{labels.error}</span>
            <button
              type="button"
              className="ui-select-async__retry"
              onClick={retry}
            >
              {labels.retry}
            </button>
          </div>
        ) : null}
      </div>
    );
  }
);
