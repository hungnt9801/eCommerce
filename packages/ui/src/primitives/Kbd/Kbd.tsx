import { Fragment, forwardRef, type HTMLAttributes, type ReactNode } from "react";

import { cn } from "../../lib/cn";
import "./Kbd.css";

export interface KbdProps extends Omit<HTMLAttributes<HTMLElement>, "children"> {
  /**
   * Key combination. Keys are rendered joined by a readable `+` separator, so
   * assistive tech announces e.g. “Ctrl + K” (BR-37/§5).
   */
  keys?: string[];
  /** Single-key content when `keys` is not used. */
  children?: ReactNode;
}

/**
 * Keyboard shortcut chip. Static — no interactive states. `keys` is the
 * preferred API for combos; plain children remain available for one key.
 */
export const Kbd = forwardRef<HTMLElement, KbdProps>(function Kbd(
  { className, keys, children, ...rest },
  ref
) {
  if (keys && keys.length > 0) {
    return (
      <kbd ref={ref} className={cn("ui-kbd-combo", className)} {...rest}>
        {keys.map((key, index) => (
          <Fragment key={`${key}-${index}`}>
            {index > 0 ? (
              <span className="ui-kbd-combo__sep">{" + "}</span>
            ) : null}
            <kbd className="ui-kbd">{key}</kbd>
          </Fragment>
        ))}
      </kbd>
    );
  }

  return (
    <kbd ref={ref} className={cn("ui-kbd", className)} {...rest}>
      {children}
    </kbd>
  );
});
