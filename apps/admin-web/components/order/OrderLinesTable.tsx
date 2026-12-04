"use client";

import { useTranslations } from "next-intl";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Timeline, type TimelineItem, type TimelineLabels } from "@ecommerce/ui/patterns/Timeline";

import { int, money } from "@/lib/format";
import type { OrderLineItemDto, OrderStatusHistoryDto } from "@/lib/order";

/**
 * **Bảng dòng hàng của đơn** — wrapper `"use client"` trên `DataTable`
 * (`docs/ui/09-chuyen-dot-2.md` §3.3, BR-05). Page là server component nên
 * `cell`/`rowKey` phải sống ở biên client.
 *
 * 🔒 D5/D6: giữ **7 cột** hiện có (SKU · SL · Đã trả · Đơn giá · Giảm · VAT · Thành tiền),
 *    tiền/số do server trả; chỉ đổi lớp trình bày. Rỗng là empty, không phải error.
 */
export function OrderLinesTable({ lines }: { lines: OrderLineItemDto[] }) {
  const t = useTranslations("common.orders.detail");
  const tc = useTranslations("common");
  const dash = tc("notAvailable");

  const columns: DataTableColumn<OrderLineItemDto>[] = [
    {
      key: "sku",
      header: t("lines.columns.sku"),
      width: 200,
      cell: (row) => (
        <div>
          <code>{row.sku ?? dash}</code>
          {row.productId && (
            <div className="text-[10px]" style={{ color: "var(--text-muted)" }}>
              {t("lines.product", { id: row.productId.slice(0, 8) })}
            </div>
          )}
        </div>
      ),
    },
    {
      key: "quantity",
      header: t("lines.columns.quantity"),
      numeric: true,
      width: 90,
      cell: (row) => int(row.quantity ?? 0),
    },
    {
      key: "returnedQuantity",
      header: t("lines.columns.returned"),
      numeric: true,
      width: 90,
      cell: (row) => int(row.returnedQuantity ?? 0),
    },
    {
      key: "unitPrice",
      header: t("lines.columns.unitPrice"),
      numeric: true,
      width: 120,
      cell: (row) => money(row.unitPrice),
    },
    {
      key: "discountAmount",
      header: t("lines.columns.discount"),
      numeric: true,
      width: 110,
      cell: (row) => money(row.discountAmount),
    },
    {
      key: "taxAmount",
      header: t("lines.columns.vat"),
      numeric: true,
      width: 100,
      cell: (row) => money(row.taxAmount),
    },
    {
      key: "lineTotal",
      header: t("lines.columns.lineTotal"),
      numeric: true,
      width: 120,
      cell: (row) => <span className="font-medium">{money(row.lineTotal)}</span>,
    },
  ];

  const labels: DataTableLabels = {
    caption: t("lines.caption"),
    loading: tc("dataTable.loading"),
    empty: t("linesEmpty"),
    emptyFiltered: t("linesEmpty"),
    error: t("lines.error"),
    retry: tc("dataTable.retry"),
    selectRow: (rowName) => tc("dataTable.selectRow", { rowName }),
    selectAllPage: tc("dataTable.selectAllPage"),
    selectAllMatching: (count) => tc("dataTable.selectAllMatching", { count: String(count) }),
    clearSelection: tc("dataTable.clearSelection"),
    sortAsc: (column) => tc("dataTable.sortAsc", { column }),
    sortDesc: (column) => tc("dataTable.sortDesc", { column }),
    sortNone: (column) => tc("dataTable.sortNone", { column }),
    groupCount: (count) => tc("dataTable.groupCount", { count: String(count) }),
    totalRow: tc("dataTable.totalRow"),
    clearFilters: tc("dataTable.clearFilters"),
  };

  return (
    <DataTable<OrderLineItemDto>
      rows={lines}
      columns={columns}
      rowKey={(row) => row.id ?? ""}
      labels={labels}
      caption={t("lines.caption")}
    />
  );
}

/**
 * **Lịch trình trạng thái** — wrapper `"use client"` trên `Timeline` (`§3.3`).
 * `Timeline` nhận `labels.tone` là **hàm** ⇒ page server không truyền trực tiếp
 * được (`01` §13.1); nhãn và item được dựng ở biên client từ dữ liệu thuần
 * (`history`). Rỗng là empty, không phải error.
 */
export function OrderHistoryTimeline({ history }: { history: OrderStatusHistoryDto[] }) {
  const t = useTranslations("common.orders.detail");
  const te = useTranslations("common.orders.enums");
  const tc = useTranslations("common");
  const dash = tc("notAvailable");

  const statusLabel = (status: number | null | undefined): string =>
    status === null || status === undefined ? dash : te(`fulfillment.${status}`);

  const items: TimelineItem[] = history.map((entry) => ({
    id: entry.id ?? `${entry.occurredAtUtc ?? ""}-${entry.versionAfter ?? ""}`,
    time: entry.occurredAtUtc ?? "",
    title: (
      <>
        {statusLabel(entry.fromStatus)}
        {" → "}
        <b>{statusLabel(entry.toStatus)}</b>
      </>
    ),
    actor: entry.axis ?? undefined,
    description: (
      <>
        {entry.actorType ?? ""}
        {entry.reasonCode ? (
          <>
            {" · "}
            <code>{entry.reasonCode}</code>
          </>
        ) : null}
        {entry.reasonText ? ` · ${entry.reasonText}` : ""}
        {entry.versionAfter !== null && entry.versionAfter !== undefined ? (
          <span className="tabular" style={{ color: "var(--text-muted)" }}>
            {" "}
            (v{entry.versionAfter})
          </span>
        ) : null}
      </>
    ),
  }));

  const labels: TimelineLabels = {
    empty: t("historyEmpty"),
    loadMore: t("timeline.loadMore"),
    retry: tc("retry"),
    error: t("timeline.error"),
    loading: tc("loading"),
    tone: (tone) => t(`timeline.tone.${tone}`),
  };

  return (
    <Card>
      <Timeline items={items} labels={labels} />
    </Card>
  );
}
