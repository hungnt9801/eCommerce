"use client";

import {
  Suspense,
  lazy,
  useEffect,
  useState,
  type ReactNode,
} from "react";

import "./CommandPalette.css";

/**
 * Command palette pattern (`UI-47`, `07` §3.4/§6.4, BR-05). The eager shell
 * keeps only the global `Ctrl/Cmd+K` hotkey, the props contract and
 * `handleSelect`; the `Dialog` presentation (Radix focus trap, `Esc`, focus
 * return, `role="dialog"`/`aria-modal`) and the `cmdk` body load through
 * `React.lazy` (`D-412` ①(2) / BR-07). The trigger and `Kbd` chips live in the
 * eager `Topbar`, so the first chunk keeps the native open path (BR-16,
 * `01` §15.4/R28).
 *
 * Presentational only: the app supplies groups already filtered by permission,
 * handles `onSelect` (navigation) and passes every label. The package never
 * imports `next/*`, never calls an API and holds zero strings.
 */

const CommandPaletteDialog = lazy(() => import("./CommandPaletteDialog"));

export interface CommandPaletteItem {
  id: string;
  label: string;
  /** Extra search terms (aliases, route words) — matched in addition to id + label. */
  keywords?: string;
  /** Decorative icon node (e.g. Phosphor 20px). */
  icon?: ReactNode;
  /** Disabled items render but cannot be selected. */
  disabled?: boolean;
}

export interface CommandPaletteGroup {
  id: string;
  /** Visible group heading. */
  heading: string;
  items: CommandPaletteItem[];
}

export interface CommandPaletteLabels {
  /** Dialog heading — also the accessible name of the command menu. */
  title: string;
  /** Input placeholder and accessible name. */
  placeholder: string;
  /** Shown when no item matches — an empty state, never an error (BR-15). */
  empty: string;
  /** Accessible label of the corner close button (`iconButton`). */
  close: string;
  /** Optional footer hint; the key chips render next to it. */
  hint?: string;
  /**
   * Optional accessible label per group, keyed by the visible `heading`
   * (e.g. an expanded name for screen readers). Falls back to `heading`.
   */
  groupIds?: Record<string, string>;
}

export interface CommandPaletteProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Groups already filtered by permission by the app. */
  groups: CommandPaletteGroup[];
  /** Called with the item id; the palette closes itself right after. */
  onSelect: (id: string) => void;
  /** Display/hotkey combination — default `["Ctrl", "K"]`. */
  hotkey?: string[];
  labels: CommandPaletteLabels;
}

export function CommandPalette({
  open,
  onOpenChange,
  groups,
  onSelect,
  hotkey = ["Ctrl", "K"],
  labels,
}: CommandPaletteProps) {
  const hotkeyKey = (hotkey[hotkey.length - 1] ?? "K").toLowerCase();
  const [daNap, setDaNap] = useState(false);

  useEffect(() => {
    if (open) setDaNap(true);
  }, [open]);

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.repeat) return;
      if (
        (event.ctrlKey || event.metaKey) &&
        event.key.toLowerCase() === hotkeyKey
      ) {
        event.preventDefault();
        onOpenChange(!open);
      }
    }

    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [hotkeyKey, open, onOpenChange]);

  function handleSelect(id: string) {
    onSelect(id);
    onOpenChange(false);
  }

  if (!daNap) return null;

  return (
    <Suspense fallback={null}>
      <CommandPaletteDialog
        open={open}
        onOpenChange={onOpenChange}
        groups={groups}
        labels={labels}
        onSelect={handleSelect}
      />
    </Suspense>
  );
}
