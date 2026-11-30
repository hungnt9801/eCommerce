"use client";

import {
  forwardRef,
  type HTMLAttributes,
  type ReactNode,
} from "react";

import { cn } from "../../lib/cn";
import { dateTimeDMY } from "../../lib/format";
import { Button } from "../../primitives/Button/Button";
import { Skeleton } from "../../primitives/Skeleton/Skeleton";
import "./Timeline.css";

/**
 * Timeline / activity log (`UI-45`, BR-21). A semantic `<ol>`: each entry has a
 * machine-readable `<time dateTime>` plus `dd/MM/YYYY HH:mm` text. The tone is
 * carried by an icon **and** a word (`labels.tone`) so meaning never relies on
 * colour alone (§3.15). The connector line is decorative.
 *
 * The pattern only displays props: no polling, no auto-scroll, no realtime
 * feed (§6.15.10). Loading keeps three skeleton entries, empty and error are
 * distinct states, and `hasMore` adds a ghost `labels.loadMore` button.
 */

export type TimelineTone = "info" | "success" | "warning" | "danger";

export interface TimelineItem {
  id: string;
  /** ISO string or `Date`; rendered in Asia/Ho_Chi_Minh. */
  time: string | Date;
  /** The action taken. */
  title: ReactNode;
  description?: ReactNode;
  /** Person or entity that acted. */
  actor?: ReactNode;
  tone?: TimelineTone;
}

export interface TimelineLabels {
  empty: string;
  loadMore: string;
  retry: string;
  error: string;
  loading: string;
  tone: (tone: TimelineTone) => string;
}

export interface TimelineProps
  extends Omit<HTMLAttributes<HTMLDivElement>, "children"> {
  items: TimelineItem[];
  hasMore?: boolean;
  onLoadMore?: () => void;
  loading?: boolean;
  error?: boolean;
  onRetry?: () => void;
  labels: TimelineLabels;
}

function isoOf(time: string | Date): string {
  return typeof time === "string" ? time : time.toISOString();
}

function ToneIcon({ tone }: { tone?: TimelineTone }) {
  if (!tone) return null;
  if (tone === "success") {
    return (
      <svg
        width="12"
        height="12"
        viewBox="0 0 16 16"
        fill="none"
        aria-hidden="true"
        focusable="false"
      >
        <path
          d="M3.5 8.5 6.5 11.5 12.5 4.5"
          stroke="currentColor"
          strokeWidth="1.6"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
      </svg>
    );
  }
  if (tone === "warning" || tone === "danger") {
    return (
      <svg
        width="12"
        height="12"
        viewBox="0 0 16 16"
        fill="none"
        aria-hidden="true"
        focusable="false"
      >
        <path
          d="M8 3.2v5.4"
          stroke="currentColor"
          strokeWidth="1.6"
          strokeLinecap="round"
        />
        <circle cx="8" cy="12" r="0.9" fill="currentColor" />
      </svg>
    );
  }
  return (
    <svg
      width="12"
      height="12"
      viewBox="0 0 16 16"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      <circle cx="8" cy="8" r="5.2" stroke="currentColor" strokeWidth="1.4" />
      <path
        d="M8 7.2v3.2"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinecap="round"
      />
      <circle cx="8" cy="5.2" r="0.8" fill="currentColor" />
    </svg>
  );
}

export const Timeline = forwardRef<HTMLDivElement, TimelineProps>(
  function Timeline(
    {
      items,
      hasMore = false,
      onLoadMore,
      loading = false,
      error = false,
      onRetry,
      labels,
      className,
      ...rest
    },
    ref
  ) {
    return (
      <div
        ref={ref}
        className={cn("ui-timeline", className)}
        aria-busy={loading ? true : undefined}
        {...rest}
      >
        {loading ? (
          <>
            <span className="ui-timeline__status" role="status">
              {labels.loading}
            </span>
            <ol className="ui-timeline__list" aria-hidden="true">
              {Array.from({ length: 3 }, (_, index) => (
                <li className="ui-timeline__item" key={index}>
                  <span className="ui-timeline__marker" aria-hidden="true">
                    <span className="ui-timeline__dot" />
                  </span>
                  <div className="ui-timeline__content">
                    <Skeleton height={14} width="55%" />
                    <Skeleton
                      height={12}
                      width="35%"
                      style={{ marginTop: "var(--space-1)" }}
                    />
                  </div>
                </li>
              ))}
            </ol>
          </>
        ) : error ? (
          <div className="ui-timeline__error" role="alert">
            <p className="ui-timeline__error-text">{labels.error}</p>
            {onRetry ? (
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={onRetry}
              >
                {labels.retry}
              </Button>
            ) : null}
          </div>
        ) : items.length === 0 ? (
          <p className="ui-timeline__empty">{labels.empty}</p>
        ) : (
          <>
            <ol className="ui-timeline__list">
              {items.map((item) => (
                <li
                  className="ui-timeline__item"
                  key={item.id}
                  data-tone={item.tone ?? "neutral"}
                >
                  <span className="ui-timeline__marker" aria-hidden="true">
                    <span
                      className={cn(
                        "ui-timeline__dot",
                        item.tone
                          ? `ui-timeline__dot--${item.tone}`
                          : "ui-timeline__dot--neutral"
                      )}
                    >
                      <ToneIcon tone={item.tone} />
                    </span>
                  </span>
                  <div className="ui-timeline__content">
                    <div className="ui-timeline__head">
                      <span className="ui-timeline__title">{item.title}</span>
                      <time
                        className="ui-timeline__time"
                        dateTime={isoOf(item.time)}
                      >
                        {dateTimeDMY(isoOf(item.time))}
                      </time>
                    </div>
                    {item.actor !== undefined ||
                    item.tone !== undefined ||
                    item.description !== undefined ? (
                      <div className="ui-timeline__meta">
                        {item.actor !== undefined ? (
                          <span className="ui-timeline__actor">
                            {item.actor}
                          </span>
                        ) : null}
                        {item.tone !== undefined ? (
                          <span className="ui-timeline__tone">
                            {labels.tone(item.tone)}
                          </span>
                        ) : null}
                      </div>
                    ) : null}
                    {item.description !== undefined ? (
                      <p className="ui-timeline__description">
                        {item.description}
                      </p>
                    ) : null}
                  </div>
                </li>
              ))}
            </ol>
            {hasMore && onLoadMore ? (
              <div className="ui-timeline__more">
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  onClick={onLoadMore}
                >
                  {labels.loadMore}
                </Button>
              </div>
            ) : null}
          </>
        )}
      </div>
    );
  }
);
