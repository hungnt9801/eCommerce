"use client";

import {
  Suspense,
  lazy,
  useEffect,
  type ReactNode,
} from "react";

import { Dialog } from "../../primitives/Dialog/Dialog";
import "./CommandPalette.css";

/**
 * Command palette pattern (`UI-47`, `07` §3.4/§6.4, BR-05). The eager shell is
 * the `Dialog` (Radix owns the focus trap, `Esc`, focus return, `role="dialog"`
 * and `aria-modal`) plus the global `Ctrl/Cmd+K` hotkey. Only the result body
 * (`cmdk`) is code-split through `React.lazy` so the native trigger and hotkey
 * stay in the first chunk (BR-16, `01` §15.4/R28).
 *
 * Presentational only: the app supplies groups already filtered by permission,
 * handles `onSelect` (navigation) and passes every label. The package never
 * imports `next/*`, never calls an API and holds zero strings.
 */

const CommandPaletteBody = lazy(() => import("./CommandPaletteBody"));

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

  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={labels.title}
      labels={{ close: labels.close }}
      className="ui-command-palette__dialog"
    >
      <div className="ui-command-palette">
        <Suspense fallback={null}>
          <CommandPaletteBody
            groups={groups}
            labels={labels}
            onSelect={handleSelect}
          />
        </Suspense>
      </div>
    </Dialog>
  );
}
