"use client";

import { forwardRef, useEffect, useState, type HTMLAttributes } from "react";

import { cn } from "../../lib/cn";
import "./Spinner.css";

type SpinnerSize = "sm" | "md";

interface SpinnerBaseProps extends HTMLAttributes<HTMLSpanElement> {
  /** Ring size: sm 16 / md 20. */
  size?: SpinnerSize;
}

/**
 * Spinning indicator. `label` is required at the type level (BR-24) because it
 * is the accessible name of the `role="status"` region; pass `decorative` when
 * adjacent text already announces loading and the ring is purely visual.
 */
export type SpinnerProps = SpinnerBaseProps &
  ({ decorative: true; label?: string } | { decorative?: false; label: string });

/**
 * Tracks `prefers-reduced-motion` so the ring can be frozen even without the
 * stylesheet (tested with a stubbed `matchMedia`). The CSS also disables the
 * animation under the media query, so both paths are safe.
 */
function usePrefersReducedMotion(): boolean {
  const [reduced, setReduced] = useState(false);

  useEffect(() => {
    if (
      typeof window === "undefined" ||
      typeof window.matchMedia !== "function"
    ) {
      return;
    }
    const query = window.matchMedia("(prefers-reduced-motion: reduce)");
    const update = () => setReduced(query.matches);
    update();
    query.addEventListener?.("change", update);
    return () => query.removeEventListener?.("change", update);
  }, []);

  return reduced;
}

export const Spinner = forwardRef<HTMLSpanElement, SpinnerProps>(
  function Spinner(props, ref) {
    const {
      className,
      size = "md",
      decorative = false,
      label,
      ...rest
    } = props;
    const reduced = usePrefersReducedMotion();
    const classes = cn("ui-spinner", `ui-spinner--${size}`, className);
    const dataMotion = reduced ? "static" : undefined;

    if (decorative) {
      return (
        <span
          ref={ref}
          className={classes}
          data-motion={dataMotion}
          aria-hidden="true"
          {...rest}
        >
          <span className="ui-spinner__ring" aria-hidden="true" />
        </span>
      );
    }

    return (
      <span
        ref={ref}
        className={classes}
        role="status"
        aria-label={label}
        data-motion={dataMotion}
        {...rest}
      >
        <span className="ui-spinner__ring" aria-hidden="true" />
      </span>
    );
  }
);
