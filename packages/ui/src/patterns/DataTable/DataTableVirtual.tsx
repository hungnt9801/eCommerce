"use client";

import { Fragment, type ReactNode, type RefObject } from "react";
import { useVirtualizer } from "@tanstack/react-virtual";

/**
 * Virtualised `<tbody>` (BR-08, `01` §13.5). This file is the **only** module
 * that imports `@tanstack/react-virtual`; `DataTable` reaches it with
 * `React.lazy(() => import(...))`, so a list below the threshold never downloads
 * the virtualisation chunk (BR-29, `D-359` ①). It is intentionally **not**
 * re-exported from `src/index.ts`.
 */
export interface DataTableVirtualBodyProps {
  scrollRef: RefObject<HTMLElement | null>;
  count: number;
  estimateSize: number;
  overscan: number;
  colSpan: number;
  renderRow: (index: number) => ReactNode;
}

export default function DataTableVirtualBody({
  scrollRef,
  count,
  estimateSize,
  overscan,
  colSpan,
  renderRow,
}: DataTableVirtualBodyProps) {
  const virtualizer = useVirtualizer({
    count,
    getScrollElement: () => scrollRef.current,
    estimateSize: () => estimateSize,
    overscan,
  });

  const items = virtualizer.getVirtualItems();
  const totalSize = virtualizer.getTotalSize();
  const first = items[0];
  const last = items[items.length - 1];
  const padTop = first ? first.start : 0;
  const padBottom = last ? totalSize - last.end : 0;

  return (
    <tbody className="ui-datatable__virtual-body">
      {padTop > 0 ? (
        <tr aria-hidden="true">
          <td
            colSpan={colSpan}
            style={{ height: padTop, padding: 0, border: 0 }}
          />
        </tr>
      ) : null}
      {items.map((item) => (
        <Fragment key={item.key}>{renderRow(item.index)}</Fragment>
      ))}
      {padBottom > 0 ? (
        <tr aria-hidden="true">
          <td
            colSpan={colSpan}
            style={{ height: padBottom, padding: 0, border: 0 }}
          />
        </tr>
      ) : null}
    </tbody>
  );
}
