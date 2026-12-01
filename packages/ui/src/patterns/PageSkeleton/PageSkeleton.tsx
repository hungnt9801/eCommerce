"use client";

import {
  forwardRef,
  useEffect,
  useState,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import "./PageSkeleton.css";

export type PageSkeletonVariant = "list" | "detail" | "form" | "dashboard";

export interface PageSkeletonProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  /** Page shape; each variant has its own block layout (BR-18). */
  variant: PageSkeletonVariant;
  /** Required spoken label ("Đang tải…") on the `role="status"` region. */
  label: string;
  /** Row count for `variant="list"` (default 8, clamped to 1–8 to cap blocks). */
  rows?: number;
}

const MAX_BLOCKS = 12;
const DEFAULT_ROWS = 8;

/**
 * Tracks `prefers-reduced-motion` so the placeholder can be frozen even when
 * the stylesheet media query is not loaded (BR-36). The shared `Skeleton`
 * stylesheet also disables the shimmer under the same media query.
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

function ListSkeleton({ rows }: { rows: number }) {
  return (
    <>
      <div className="ui-page-skeleton__header">
        <Skeleton height={28} width="40%" />
      </div>
      <div className="ui-page-skeleton__filters">
        <Skeleton height={32} width={180} />
        <Skeleton height={32} width={180} />
      </div>
      <div className="ui-page-skeleton__table-head">
        <Skeleton height={16} />
      </div>
      <div className="ui-page-skeleton__rows">
        {Array.from({ length: rows }, (_, index) => (
          <Skeleton key={index} height={40} />
        ))}
      </div>
    </>
  );
}

function DetailSkeleton() {
  return (
    <>
      <div className="ui-page-skeleton__header">
        <Skeleton height={28} width="35%" />
        <Skeleton height={16} width="20%" />
      </div>
      <div className="ui-page-skeleton__split">
        <div className="ui-page-skeleton__grid">
          <Skeleton height={20} />
          <Skeleton height={20} />
          <Skeleton height={20} />
          <Skeleton height={20} />
        </div>
        <div className="ui-page-skeleton__rail">
          <Skeleton height={96} />
          <Skeleton height={32} />
        </div>
      </div>
    </>
  );
}

function FormSkeleton() {
  return (
    <>
      <div className="ui-page-skeleton__header">
        <Skeleton height={28} width="30%" />
      </div>
      <div className="ui-page-skeleton__form">
        {Array.from({ length: 5 }, (_, index) => (
          <div key={index} className="ui-page-skeleton__field">
            <Skeleton height={16} width="40%" />
            <Skeleton height={36} />
          </div>
        ))}
      </div>
    </>
  );
}

function DashboardSkeleton() {
  return (
    <>
      <div className="ui-page-skeleton__kpis">
        {Array.from({ length: 4 }, (_, index) => (
          <Skeleton key={index} height={88} />
        ))}
      </div>
      <Skeleton height={240} />
    </>
  );
}

const VARIANT_RENDERERS: Record<
  PageSkeletonVariant,
  (rows: number) => ReactNode
> = {
  list: (rows) => <ListSkeleton rows={rows} />,
  detail: () => <DetailSkeleton />,
  form: () => <FormSkeleton />,
  dashboard: () => <DashboardSkeleton />,
};

/**
 * Page-level loading placeholder (06 BR-18/BR-37). The root is a
 * `role="status"` region with `aria-busy="true"` and a required spoken
 * `label`; every inner `Skeleton` is decorative (`aria-hidden`) so the
 * placeholder is announced once. The layout stays at or below 12 blocks.
 */
export const PageSkeleton = forwardRef<HTMLDivElement, PageSkeletonProps>(
  function PageSkeleton(
    { className, variant, label, rows = DEFAULT_ROWS, ...rest },
    ref
  ) {
    const reduced = usePrefersReducedMotion();
    const safeRows = Math.min(
      Math.max(1, Math.floor(rows)),
      MAX_BLOCKS - 4 // header + two filters + table head already take 4 blocks
    );

    return (
      <div
        {...rest}
        ref={ref}
        role="status"
        aria-busy="true"
        aria-label={label}
        data-motion={reduced ? "static" : undefined}
        className={cn(
          "ui-page-skeleton",
          `ui-page-skeleton--${variant}`,
          className
        )}
      >
        {VARIANT_RENDERERS[variant](safeRows)}
      </div>
    );
  }
);
