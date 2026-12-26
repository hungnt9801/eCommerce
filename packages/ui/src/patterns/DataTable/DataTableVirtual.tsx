"use client";

import { memo, type ReactNode, type RefObject } from "react";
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

interface VirtualRowProps {
  index: number;
  renderRow: (index: number) => ReactNode;
}

/**
 * A scroll only re-renders `DataTableVirtualBody`, so `renderRow` keeps its
 * identity and rows that stay in the window skip rendering. Any `DataTable`
 * render passes a **new** `renderRow`: every visible row then re-renders, so a
 * `column.cell` that closes over caller state never shows stale content. Do not
 * wrap `renderRow` in `useCallback`.
 */
const VirtualRow = memo(function VirtualRow({ index, renderRow }: VirtualRowProps) {
  return renderRow(index);
});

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
        <VirtualRow key={item.key} index={item.index} renderRow={renderRow} />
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
