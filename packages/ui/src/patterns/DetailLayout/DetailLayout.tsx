import {
  forwardRef,
  type CSSProperties,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import "./DetailLayout.css";

/**
 * Detail layout (`UI-45`, BR-18, P-12): a two-column grid with a 320px rail.
 * DOM order is main first, then `aside`, so at ≤1024px the single column keeps
 * the reading order and the rail simply drops below (no `order` swap).
 */

export interface DetailLayoutProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  main: ReactNode;
  rail: ReactNode;
  /** Rail width in px on the two-column layout (default 320). */
  railWidth?: number;
  /** Sticky rail on ≥1025px (default true); ignored in the one-column layout. */
  railSticky?: boolean;
}

type DetailLayoutStyle = CSSProperties & {
  "--ui-detail-rail-w"?: string;
};

export const DetailLayout = forwardRef<HTMLDivElement, DetailLayoutProps>(
  function DetailLayout(
    {
      main,
      rail,
      railWidth = 320,
      railSticky = true,
      className,
      style,
      ...rest
    },
    ref
  ) {
    const layoutStyle: DetailLayoutStyle = {
      "--ui-detail-rail-w": `${railWidth}px`,
      ...style,
    };

    return (
      <div
        ref={ref}
        className={cn("ui-detail-layout", className)}
        style={layoutStyle}
        {...rest}
      >
        <div className="ui-detail-layout__main">{main}</div>
        <aside
          className="ui-detail-layout__rail"
          data-sticky={railSticky ? "true" : undefined}
        >
          {rail}
        </aside>
      </div>
    );
  }
);
