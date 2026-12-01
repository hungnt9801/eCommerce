"use client";

import {
  forwardRef,
  useCallback,
  useEffect,
  useId,
  useRef,
  useState,
  type HTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import { Combobox } from "../../primitives/Combobox/Combobox";
import { Label } from "../../primitives/Label/Label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../../primitives/Select/Select";
import { Spinner } from "../../primitives/Spinner/Spinner";
import "./CascadeSelect.css";

/** One option rendered in a cascade level. */
export interface CascadeOption {
  value: string;
  label: string;
  disabled?: boolean;
}

/** Second argument of `loadOptions`: the cancellation signal. */
export interface CascadeLoadContext {
  signal: AbortSignal;
}

/** One level definition; the caller owns loading and business rules. */
export interface CascadeLevel {
  key: string;
  label: string;
  placeholder: string;
  /** Uses the searchable `Combobox` instead of the plain `Select`. */
  searchable?: boolean;
  /** Loads the options for a given parent value (`null` for the root). */
  loadOptions: (
    parentValue: string | null,
    context: CascadeLoadContext
  ) => Promise<CascadeOption[]>;
}

/** Required status labels (`D-353`); level labels come from `levels[]`. */
export interface CascadeSelectLabels {
  loading: string;
  empty: string;
  error: string;
  retry: string;
  /** Accessible name of the searchable clear control. */
  clear?: string;
  /** Search input placeholder override for searchable levels. */
  searchPlaceholder?: string;
}

/** Metadata emitted alongside `onChange`. */
export interface CascadeSelectChangeMeta {
  level: number;
  option: CascadeOption | null;
}

export interface CascadeSelectProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "onChange" | "name"> {
  /** 2–3 level definitions; **required** (BR-37). */
  levels: CascadeLevel[];
  /** Selected value per level (`null` = not chosen). */
  value: (string | null)[];
  /** Emits the trimmed array and the level that changed. */
  onChange: (
    value: (string | null)[],
    meta: CascadeSelectChangeMeta
  ) => void;
  /** Required labels (BR-37/D-353). */
  labels: CascadeSelectLabels;
  disabled?: boolean;
  required?: boolean;
  /** When set, hidden inputs are named `${name}[i]` for form submission. */
  name?: string;
}

type LevelStatus = "idle" | "loading" | "ready" | "error";

function normalizeLength(
  input: (string | null)[],
  length: number
): (string | null)[] {
  return Array.from({ length }, (_, index) => input[index] ?? null);
}

/**
 * Cascading select (06 §3.5.5/§6.4). It owns **only** the request lifecycle:
 * level 0 loads on mount, choosing level i emits a trimmed array, aborts the
 * previous child request, loads level i+1 and moves focus there once options
 * arrive. A stale response is dropped by its request id. The package calls no
 * endpoint — every level supplies `loadOptions`.
 */
export const CascadeSelect = forwardRef<HTMLDivElement, CascadeSelectProps>(
  function CascadeSelect(
    {
      levels,
      value,
      onChange,
      labels,
      disabled = false,
      required = false,
      name,
      className,
      ...rest
    },
    ref
  ) {
    const baseId = useId();
    const levelsRef = useRef(levels);
    const valueRef = useRef(value);
    const loadedParentRef = useRef<Array<string | null | undefined>>([]);
    const loadingParentRef = useRef<Array<string | null | undefined>>([]);
    const controllersRef = useRef<Array<AbortController | null>>([]);
    const requestIdsRef = useRef<number[]>([]);
    const triggersRef = useRef<Array<HTMLElement | null>>([]);
    const pendingFocusRef = useRef<number | null>(null);

    const [optionsByLevel, setOptionsByLevel] = useState<CascadeOption[][]>(
      () => levels.map(() => [])
    );
    const [statusByLevel, setStatusByLevel] = useState<LevelStatus[]>(() =>
      levels.map((_, index) => (index === 0 ? "loading" : "idle"))
    );

    levelsRef.current = levels;
    valueRef.current = value;

    const setOptionsAt = useCallback(
      (levelIndex: number, items: CascadeOption[]) => {
        setOptionsByLevel((previous) => {
          const next = [...previous];
          next[levelIndex] = items;
          return next;
        });
      },
      []
    );

    const setStatusAt = useCallback(
      (levelIndex: number, status: LevelStatus) => {
        setStatusByLevel((previous) => {
          const next = [...previous];
          next[levelIndex] = status;
          return next;
        });
      },
      []
    );

    const runLoad = useCallback(
      async (levelIndex: number, parent: string | null) => {
        controllersRef.current[levelIndex]?.abort();
        const controller = new AbortController();
        controllersRef.current[levelIndex] = controller;
        const requestId = (requestIdsRef.current[levelIndex] ?? 0) + 1;
        requestIdsRef.current[levelIndex] = requestId;
        loadingParentRef.current[levelIndex] = parent;
        setOptionsAt(levelIndex, []);
        setStatusAt(levelIndex, "loading");

        try {
          const level = levelsRef.current[levelIndex];
          if (!level) return;
          const items = await level.loadOptions(parent, {
            signal: controller.signal,
          });
          if (requestIdsRef.current[levelIndex] !== requestId) return;
          loadedParentRef.current[levelIndex] = parent;
          loadingParentRef.current[levelIndex] = undefined;
          setOptionsAt(levelIndex, items);
          setStatusAt(levelIndex, "ready");
        } catch {
          if (
            requestIdsRef.current[levelIndex] !== requestId ||
            controller.signal.aborted
          ) {
            return;
          }
          loadedParentRef.current[levelIndex] = undefined;
          loadingParentRef.current[levelIndex] = undefined;
          setStatusAt(levelIndex, "error");
        }
      },
      [setOptionsAt, setStatusAt]
    );

    const focusLevel = useCallback((levelIndex: number) => {
      const node = triggersRef.current[levelIndex];
      if (!node) return;
      if (node.tagName === "BUTTON") {
        node.focus();
        return;
      }
      const inner = node.querySelector<HTMLElement>(
        "button.ui-combobox__trigger, button.ui-select__trigger, button"
      );
      (inner ?? node).focus();
    }, []);

    const valueKey = value.join("\u0000");
    const levelsKey = levels.map((level) => level.key).join("|");

    // Load (or clear) each level from the current value prefix.
    useEffect(() => {
      const currentLevels = levelsRef.current;
      const currentValue = valueRef.current;
      currentLevels.forEach((_, levelIndex) => {
        const parent =
          levelIndex === 0 ? null : (currentValue[levelIndex - 1] ?? null);

        if (levelIndex > 0 && parent === null) {
          if (
            loadedParentRef.current[levelIndex] !== undefined ||
            loadingParentRef.current[levelIndex] !== undefined
          ) {
            controllersRef.current[levelIndex]?.abort();
            loadingParentRef.current[levelIndex] = undefined;
            loadedParentRef.current[levelIndex] = undefined;
            setOptionsAt(levelIndex, []);
            setStatusAt(levelIndex, "idle");
          }
          return;
        }

        if (loadedParentRef.current[levelIndex] === parent) return;
        if (loadingParentRef.current[levelIndex] === parent) return;
        void runLoad(levelIndex, parent);
      });
    }, [valueKey, levelsKey, runLoad, setOptionsAt, setStatusAt]);

    useEffect(() => {
      const controllers = controllersRef.current;
      return () => {
        controllers.forEach((controller) => controller?.abort());
      };
    }, []);

    // Move focus to the child once its options have loaded. Deferred to the
    // next task so a closing popover finishing its own focus return cannot
    // steal it back.
    useEffect(() => {
      const levelIndex = pendingFocusRef.current;
      if (levelIndex === null) return;
      if (statusByLevel[levelIndex] !== "ready") return;
      pendingFocusRef.current = null;
      if ((optionsByLevel[levelIndex]?.length ?? 0) === 0) return;
      const handle = setTimeout(() => focusLevel(levelIndex), 0);
      void handle;
    }, [statusByLevel, optionsByLevel, focusLevel]);

    const selectOption = (
      levelIndex: number,
      optionValue: string | null,
      source: CascadeOption[]
    ) => {
      if (disabled || optionValue === null) return;
      const option =
        source.find((candidate) => candidate.value === optionValue) ?? null;
      if (!option || option.disabled) return;

      const count = levelsRef.current.length;
      const next = normalizeLength(valueRef.current, count);
      next[levelIndex] = option.value;
      for (let index = levelIndex + 1; index < count; index += 1) {
        next[index] = null;
      }
      valueRef.current = next;
      pendingFocusRef.current =
        levelIndex + 1 < count ? levelIndex + 1 : null;
      onChange(next, { level: levelIndex, option });
    };

    const retryLevel = (levelIndex: number) => {
      if (disabled) return;
      const parent =
        levelIndex === 0 ? null : (valueRef.current[levelIndex - 1] ?? null);
      if (levelIndex > 0 && parent === null) return;
      void runLoad(levelIndex, parent);
    };

    const isLevelDisabled = (levelIndex: number): boolean => {
      if (disabled) return true;
      if (levelIndex > 0 && (value[levelIndex - 1] ?? null) === null) {
        return true;
      }
      const status = statusByLevel[levelIndex] ?? "idle";
      return status === "loading" || status === "error";
    };

    return (
      <div
        ref={ref}
        className={cn("ui-cascade-select", className)}
        {...rest}
      >
        {name
          ? levels.map((level, levelIndex) => (
              <input
                key={`hidden-${level.key}`}
                type="hidden"
                name={`${name}[${levelIndex}]`}
                value={value[levelIndex] ?? ""}
                readOnly
              />
            ))
          : null}

        {levels.map((level, levelIndex) => {
          const status = statusByLevel[levelIndex] ?? "idle";
          const options = optionsByLevel[levelIndex] ?? [];
          const selected = value[levelIndex] ?? null;
          const controlId = `${baseId}-${level.key}`;
          const levelDisabled = isLevelDisabled(levelIndex);
          const levelRequired = required && levelIndex === 0;
          const showEmpty = status === "ready" && options.length === 0;

          return (
            <div key={level.key} className="ui-cascade-select__level">
              {level.searchable ? (
                <Label required={levelRequired}>{level.label}</Label>
              ) : (
                <Label htmlFor={controlId} required={levelRequired}>
                  {level.label}
                </Label>
              )}

              <div className="ui-cascade-select__control">
                {level.searchable ? (
                  <Combobox
                    ref={(node) => {
                      triggersRef.current[levelIndex] = node;
                    }}
                    items={options
                      .filter((option) => option.value !== "")
                      .map((option) => ({
                        value: option.value,
                        label: option.label,
                        disabled: option.disabled,
                      }))}
                    labels={{
                      empty: labels.empty,
                      clear: labels.clear ?? labels.empty,
                      loading: labels.loading,
                    }}
                    value={selected}
                    onValueChange={(next) =>
                      selectOption(
                        levelIndex,
                        typeof next === "string" ? next : null,
                        options
                      )
                    }
                    loading={status === "loading"}
                    disabled={levelDisabled}
                    placeholder={level.placeholder}
                    searchPlaceholder={
                      labels.searchPlaceholder ?? level.placeholder
                    }
                    ariaLabel={level.label}
                  />
                ) : (
                  <Select
                    value={selected ?? ""}
                    onValueChange={(next) =>
                      selectOption(levelIndex, next, options)
                    }
                    disabled={levelDisabled}
                  >
                    <SelectTrigger
                      ref={(node) => {
                        triggersRef.current[levelIndex] = node;
                      }}
                      id={controlId}
                      className="ui-cascade-select__trigger"
                      aria-label={level.label}
                      aria-required={levelRequired || undefined}
                    >
                      <SelectValue placeholder={level.placeholder} />
                      {status === "loading" ? (
                        <Spinner size="sm" decorative />
                      ) : null}
                    </SelectTrigger>
                    <SelectContent>
                      {status === "loading" ? (
                        <div className="ui-cascade-select__status">
                          {labels.loading}
                        </div>
                      ) : null}
                      {showEmpty ? (
                        <div className="ui-cascade-select__status">
                          {labels.empty}
                        </div>
                      ) : null}
                      {status === "ready"
                        ? options
                            .filter((option) => option.value !== "")
                            .map((option) => (
                              <SelectItem
                                key={option.value}
                                value={option.value}
                                disabled={option.disabled}
                              >
                                {option.label}
                              </SelectItem>
                            ))
                        : null}
                    </SelectContent>
                  </Select>
                )}
              </div>

              {status === "error" ? (
                <div className="ui-cascade-select__error" role="alert">
                  <span className="ui-cascade-select__error-text">
                    {labels.error}
                  </span>
                  <button
                    type="button"
                    className="ui-cascade-select__retry"
                    onClick={() => retryLevel(levelIndex)}
                  >
                    {labels.retry}
                  </button>
                </div>
              ) : null}
            </div>
          );
        })}
      </div>
    );
  }
);
