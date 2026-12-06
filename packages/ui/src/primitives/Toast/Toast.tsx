"use client";

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  type CSSProperties,
  type ReactNode,
} from "react";
import {
  Toaster,
  toast as sonnerToast,
  type ExternalToast,
  type ToasterProps,
} from "sonner";

import { Spinner } from "../Spinner/Spinner";
import "./Toast.css";

export type ToastTone = "success" | "error" | "info" | "warning" | "loading";

/** Reusable label set (D-353). `close` labels the dismiss button, `loading` the spinner. */
export interface ToastLabels {
  close?: string;
  loading?: string;
}

/** Per-tone auto-dismiss delay; `loading` never auto-closes (§3.3.7). */
const DEFAULT_DURATION: Record<ToastTone, number | undefined> = {
  success: 4000,
  info: 4000,
  warning: 8000,
  error: 8000,
  loading: undefined,
};

// ── Tone icons (20px chip; decoration only — the state is also in the text) ──

function CheckIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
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

function CrossIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M4 4L12 12M12 4L4 12"
        stroke="currentColor"
        strokeWidth="1.6"
        strokeLinecap="round"
      />
    </svg>
  );
}

function InfoIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <circle cx="8" cy="8" r="6" stroke="currentColor" strokeWidth="1.4" />
      <path
        d="M8 7.25V11"
        stroke="currentColor"
        strokeWidth="1.6"
        strokeLinecap="round"
      />
      <circle cx="8" cy="5" r="0.9" fill="currentColor" />
    </svg>
  );
}

function WarningIcon() {
  return (
    <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M8 2.5L14 13H2L8 2.5Z"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinejoin="round"
      />
      <path
        d="M8 6.5V9"
        stroke="currentColor"
        strokeWidth="1.6"
        strokeLinecap="round"
      />
      <circle cx="8" cy="11" r="0.8" fill="currentColor" />
    </svg>
  );
}

function ToneChip({
  tone,
  children,
}: {
  tone: "success" | "danger" | "warning" | "info" | "loading";
  children: ReactNode;
}) {
  return (
    <span className={`ui-toast__icon ui-toast__icon--${tone}`} aria-hidden="true">
      {children}
    </span>
  );
}

/**
 * Built lazily inside `ToastProvider` (not at module load) so importing the
 * package barrel from a non-React-jsx environment never evaluates this JSX.
 */
function createToneIcons(): ToasterProps["icons"] {
  return {
    success: (
      <ToneChip tone="success">
        <CheckIcon />
      </ToneChip>
    ),
    error: (
      <ToneChip tone="danger">
        <CrossIcon />
      </ToneChip>
    ),
    warning: (
      <ToneChip tone="warning">
        <WarningIcon />
      </ToneChip>
    ),
    info: (
      <ToneChip tone="info">
        <InfoIcon />
      </ToneChip>
    ),
    loading: (
      <ToneChip tone="loading">
        <Spinner size="sm" decorative />
      </ToneChip>
    ),
  };
}

interface ShowOptions {
  duration?: number;
  labels?: ToastLabels;
  onClose?: () => void;
}

interface ToastContextValue {
  show: (tone: ToastTone, message: ReactNode, options?: ShowOptions) => string | number;
  dismiss: (id?: string | number) => void;
}

const ToastContext = createContext<ToastContextValue | null>(null);

/** The sonner toast region is a `section[data-react-aria-top-layer]`. */
function getRegion(): HTMLElement | null {
  if (typeof document === "undefined") {
    return null;
  }
  return document.querySelector<HTMLElement>("section[data-react-aria-top-layer]");
}

/**
 * Returns focus to the element that was focused before a toast appeared when
 * focus fell to `body` or into the (now empty) toast region (BR-09).
 */
function useFocusReturn() {
  const lastFocusRef = useRef<HTMLElement | null>(null);

  const remember = useCallback(() => {
    const region = getRegion();
    const active = document.activeElement as HTMLElement | null;
    if (active && active !== document.body && !region?.contains(active)) {
      lastFocusRef.current = active;
    }
  }, []);

  const restore = useCallback(() => {
    window.setTimeout(() => {
      const active = document.activeElement;
      const region = getRegion();
      if (
        !active ||
        active === document.body ||
        (region != null && region.contains(active))
      ) {
        lastFocusRef.current?.focus?.({ preventScroll: true });
      }
    }, 0);
  }, []);

  return { remember, restore };
}

export interface ToastProviderProps {
  children?: ReactNode;
  /** Screen position of the stack (default `bottom-right`). */
  position?: ToasterProps["position"];
  /** Maximum concurrently visible toasts (default 3). */
  maxVisible?: number;
  /** Reusable labels; `close` becomes the dismiss button's accessible name. */
  labels?: ToastLabels;
}

/**
 * Mounts the sonner region and lets `Toast`/`useToast` fire toasts. The region
 * stays `aria-live="polite"` except while an `error` toast is visible, when it
 * switches to `assertive` (A-10). Toasts never steal focus; `Esc` and the close
 * button dismiss them and return focus (BR-08/BR-09).
 */
export function ToastProvider({
  children,
  position = "bottom-right",
  maxVisible = 3,
  labels,
}: ToastProviderProps) {
  const errorIds = useRef(new Set<string | number>());
  const { remember, restore } = useFocusReturn();

  const applyLive = useCallback((mode: "polite" | "assertive") => {
    getRegion()?.setAttribute("aria-live", mode);
  }, []);

  const show = useCallback<ToastContextValue["show"]>(
    (tone, message, options = {}) => {
      remember();

      let id: string | number = 0;
      const handleDismiss = () => {
        errorIds.current.delete(id);
        applyLive(errorIds.current.size > 0 ? "assertive" : "polite");
        restore();
        options.onClose?.();
      };

      const durationMs = options.duration ?? DEFAULT_DURATION[tone];
      const data: ExternalToast = {
        className: "ui-toast",
        closeButton: true,
        dismissible: true,
        duration: durationMs,
        onDismiss: handleDismiss,
        onAutoClose: handleDismiss,
      };

      switch (tone) {
        case "success":
          id = sonnerToast.success(message, data);
          break;
        case "error":
          id = sonnerToast.error(message, data);
          break;
        case "warning":
          id = sonnerToast.warning(message, data);
          break;
        case "loading":
          id = sonnerToast.loading(message, data);
          break;
        default:
          id = sonnerToast.info(message, data);
          break;
      }

      if (tone === "error") {
        errorIds.current.add(id);
        applyLive("assertive");
      } else {
        applyLive(errorIds.current.size > 0 ? "assertive" : "polite");
      }

      return id;
    },
    [applyLive, remember, restore]
  );

  const dismiss = useCallback<ToastContextValue["dismiss"]>((id) => {
    sonnerToast.dismiss(id);
    if (id == null) {
      errorIds.current.clear();
    } else {
      errorIds.current.delete(id);
    }
    applyLive(errorIds.current.size > 0 ? "assertive" : "polite");
  }, [applyLive]);

  // `Esc` while focus is inside the region dismisses the stack (BR-08).
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const region = getRegion();
      if (event.key === "Escape" && region != null && region.contains(document.activeElement)) {
        dismiss();
        restore();
      }
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [dismiss, restore]);

  const value = useMemo<ToastContextValue>(
    () => ({ show, dismiss }),
    [dismiss, show]
  );

  // Icons are created during render so no JSX is evaluated at module load.
  const toneIcons = useMemo(() => createToneIcons(), []);

  const toastStyle: CSSProperties = {
    "--normal-bg": "var(--surface-overlay)",
    "--normal-text": "var(--text)",
    "--normal-border": "var(--border)",
    "--border-radius": "var(--radius)",
  } as CSSProperties;

  return (
    <ToastContext.Provider value={value}>
      <Toaster
        position={position}
        visibleToasts={maxVisible}
        closeButton
        theme="light"
        className="ui-toast-viewport"
        icons={toneIcons}
        toastOptions={{
          className: "ui-toast",
          closeButtonAriaLabel: labels?.close,
          style: toastStyle,
        }}
      />
      {children}
    </ToastContext.Provider>
  );
}

export interface ToastProps {
  /** Show the toast while true (default true). Fire once per `tone` change. */
  open?: boolean;
  /** Semantic tone; selects icon, accent bar and default duration. */
  tone?: ToastTone;
  /** Message content (string or rich node). */
  message: ReactNode;
  /** Overrides the tone default (success/info 4000ms, error/warning 8000ms). */
  duration?: number;
  /** Per-instance labels; `loading` names the spinner text. */
  labels?: ToastLabels;
  /** Called once when the toast is dismissed (close, `Esc` or auto-close). */
  onClose?: () => void;
}

/**
 * Declarative toast. Renders nothing itself — it asks the surrounding
 * `ToastProvider` to show a sonner toast while `open` is true. `message` is
 * required at the type level.
 */
export function Toast({
  open = true,
  tone = "info",
  message,
  duration,
  labels,
  onClose,
}: ToastProps) {
  const ctx = useContext(ToastContext);
  const idRef = useRef<string | number | null>(null);
  const messageRef = useRef(message);
  const durationRef = useRef(duration);
  const labelsRef = useRef(labels);
  const onCloseRef = useRef(onClose);
  messageRef.current = message;
  durationRef.current = duration;
  labelsRef.current = labels;
  onCloseRef.current = onClose;

  useEffect(() => {
    if (ctx == null) {
      return;
    }
    if (!open) {
      if (idRef.current != null) {
        ctx.dismiss(idRef.current);
        idRef.current = null;
      }
      return;
    }

    const id = ctx.show(tone, messageRef.current, {
      duration: durationRef.current,
      labels: labelsRef.current,
      onClose: () => onCloseRef.current?.(),
    });
    idRef.current = id;

    return () => {
      if (idRef.current != null) {
        ctx.dismiss(idRef.current);
        idRef.current = null;
      }
    };
  }, [ctx, open, tone]);

  return null;
}

/** Imperative escape hatch for callers that fire toasts from event handlers. */
export function useToast(): ToastContextValue {
  const ctx = useContext(ToastContext);
  if (ctx == null) {
    throw new Error("useToast must be used inside <ToastProvider>");
  }
  return ctx;
}
