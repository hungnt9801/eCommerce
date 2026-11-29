import {
  forwardRef,
  type CSSProperties,
  type HTMLAttributes,
} from "react";

import { cn } from "../../lib/cn";
import "./Skeleton.css";

export interface SkeletonProps extends HTMLAttributes<HTMLDivElement> {
  /** Width in px (number) or any CSS length string. */
  width?: number | string;
  /** Height in px (number) or any CSS length string. */
  height?: number | string;
  /** Override the default `--radius-sm` corner radius with a token value. */
  radius?: string;
}

/**
 * Presentational loading placeholder. It is decorative by default
 * (`aria-hidden="true"`): to announce loading, wrap the region in a
 * `role="status"` label or render a titled `Spinner` alongside it (BR-21).
 */
export const Skeleton = forwardRef<HTMLDivElement, SkeletonProps>(
  function Skeleton(
    { className, width, height, radius, style, ...rest },
    ref
  ) {
    const dimensions: CSSProperties = {
      width,
      height,
      ...(radius ? { borderRadius: radius } : null),
      ...style,
    };

    return (
      <div
        ref={ref}
        className={cn("ui-skeleton", className)}
        style={dimensions}
        aria-hidden="true"
        {...rest}
      />
    );
  }
);
