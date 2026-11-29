import { forwardRef, type ComponentPropsWithoutRef } from "react";
import { Separator as RadixSeparator } from "radix-ui";

import { cn } from "../../lib/cn";
import "./Separator.css";

/**
 * Separator on Radix. Decorative by default (`role="none"`); pass
 * `decorative={false}` when it conveys a real structural break so assistive
 * tech gets `role="separator"` + `aria-orientation` (from Radix).
 */
export type SeparatorProps = ComponentPropsWithoutRef<typeof RadixSeparator.Root>;

export const Separator = forwardRef<HTMLDivElement, SeparatorProps>(
  function Separator(
    { className, orientation = "horizontal", decorative = true, ...rest },
    ref
  ) {
    return (
      <RadixSeparator.Root
        ref={ref}
        orientation={orientation}
        decorative={decorative}
        className={cn(
          "ui-separator",
          orientation === "vertical"
            ? "ui-separator--vertical"
            : "ui-separator--horizontal",
          className
        )}
        {...rest}
      />
    );
  }
);
