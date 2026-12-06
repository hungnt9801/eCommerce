"use client";

import { Dialog } from "../../primitives/Dialog/Dialog";
import CommandPaletteBody from "./CommandPaletteBody";
import type {
  CommandPaletteGroup,
  CommandPaletteLabels,
} from "./CommandPalette";

/**
 * Code-split presentation of `CommandPalette` (`D-412` ①(2) / BR-07).
 *
 * Loaded through `React.lazy` from the eager shell so `Radix Dialog` and the
 * `cmdk` body move out of the first chunk while the hotkey listener, the
 * trigger and the `Kbd` chips stay eager in `Topbar`. The body is imported
 * statically here (not nested in a second `lazy`): one chunk keeps `cmdk` out
 * of the first chunk and means the dialog never appears before its content.
 * The shell keeps this component mounted after the first open, so Radix still
 * owns the focus trap, `Esc`, `onCloseAutoFocus` focus return and `aria-modal`
 * exactly as before.
 *
 * Never re-exported from `src/index.ts`: a static re-export would pull Radix
 * `Dialog` back into the barrel chunk.
 */

export interface CommandPaletteDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  groups: CommandPaletteGroup[];
  labels: CommandPaletteLabels;
  /** `onSelect` + close, wrapped by the eager shell. */
  onSelect: (id: string) => void;
}

export default function CommandPaletteDialog({
  open,
  onOpenChange,
  groups,
  labels,
  onSelect,
}: CommandPaletteDialogProps) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={labels.title}
      labels={{ close: labels.close }}
      className="ui-command-palette__dialog"
    >
      <div className="ui-command-palette">
        <CommandPaletteBody
          groups={groups}
          labels={labels}
          onSelect={onSelect}
        />
      </div>
    </Dialog>
  );
}
