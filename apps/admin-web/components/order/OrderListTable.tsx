"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { useTransition } from "react";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

import { dateOnly, money } from "@/lib/format";
import {
  FULFILLMENT_LABEL,
  SOURCE_OPTIONS,
  TYPE_OPTIONS,
  type OrderListItemDto,
} from "@/lib/order";
import { OrderStatusBadge } from "./OrderStatusBadge";

export type OrderListFilters = {
  tab: string;
  q: string;
  type: string;
  source: string;
  warehouseId: string;
  from: string;
  to: string;
};

/**
 * Bảng **danh sách đơn** (`/{business}/order/manage`) — wrapper client vì `DataTable`/`Pagination`
 * nhận hàm (`docs/ui/01-kien-truc-ui.md` §13.1; `09-chuyen-dot-2.md` §1.2, BR-05/BR-06).
 *
 * 🔒 D5/D6: giữ cột `Số đơn · Loại/Nguồn · Trạng thái · Thanh toán · Tiền hàng · COD · Vận đơn · Dòng`,
 *    link `order/manage/{id}` **chỉ** ở cột số đơn (không biến `<tr>` thành vùng bấm), `pageSize=20`, và
 *    toàn bộ tham số URL khi đổi trang. Chỉ đổi lớp trình bày.
 */
export function OrderListTable({
  business,
  rows,
  warehouseCode,
  filters,
  page,
  total,
  pageSize,
}: {
  business: string;
  rows: OrderListItemDto[];
  /** `warehouseId → code` do server giải (bảng client không giữ cả danh sách kho). */
  warehouseCode: Record<string, string>;
  filters: OrderListFilters;
  page: number;
  total: number;
  pageSize: number;
}) {
  const t = useTranslations("common.orders");
  const te = useTranslations("common.orders.enums");
  const tc = useTranslations("common");
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  const dash = tc("notAvailable");
  const totalPages = Math.max(1, Math.ceil(total / Math.max(1, pageSize)));

  const buildHref = (nextPage: number): string => {
    const q = new URLSearchParams();
    if (filters.tab) q.set("tab", filters.tab);
    if (filters.q) q.set("q", filters.q);
    if (filters.type) q.set("type", filters.type);
    if (filters.source) q.set("source", filters.source);
    if (filters.warehouseId) q.set("warehouseId", filters.warehouseId);
    if (filters.from) q.set("from", filters.from);
    if (filters.to) q.set("to", filters.to);
    if (nextPage > 1) q.set("page", String(nextPage));
    const query = q.toString();
    return `/${business}/order/manage${query ? `?${query}` : ""}`;
  };

  const typeLabel = (value: OrderListItemDto["type"]): string => {
    if (value === null || value === undefined) return dash;
    const option = TYPE_OPTIONS.find((item) => item.value === value);
    return option ? te(`type.${option.value}`) : String(value);
  };

  const sourceLabel = (value: OrderListItemDto["source"]): string => {
    if (value === null || value === undefined) return dash;
    const option = SOURCE_OPTIONS.find((item) => item.value === value);
    return option ? te(`source.${option.value}`) : String(value);
  };

  const fulfillmentText = (value: OrderListItemDto["fulfillmentStatus"]): string => {
    if (value === null || value === undefined) return dash;
    return FULFILLMENT_LABEL[value] !== undefined ? te(`fulfillment.${value}`) : String(value);
  };

  // `PaymentStatus` là enum **số** 0..5 (`schema.d.ts`) — nhãn qua `common.orders.enums.payment.*`.
  const paymentText = (value: OrderListItemDto["paymentStatus"]): string => {
    if (value === null || value === undefined) return dash;
    return te(`payment.${value}`);
  };

  const columns: DataTableColumn<OrderListItemDto>[] = [
    {
      key: "number",
      header: t("list.table.columns.number"),
      rowHeader: true,
      width: 180,
      cell: (row) => (
        <div>
          <Link
            href={`/${business}/order/manage/${row.id}`}
            className="font-semibold"
            style={{ color: "var(--link-text)" }}
          >
            {row.number ?? dash}
          </Link>
          <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {row.warehouseId ? (warehouseCode[row.warehouseId] ?? dash) : t("list.noWarehouse")}
            {" · "}
            {row.channelCode ?? dash}
          </div>
        </div>
      ),
    },
    {
      key: "typeSource",
      header: t("list.table.columns.typeSource"),
      width: 170,
      cell: (row) => (
        <div>
          <div>{typeLabel(row.type)}</div>
          <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {sourceLabel(row.source)}
          </div>
        </div>
      ),
    },
    {
      key: "status",
      header: t("list.table.columns.status"),
      width: 160,
      cell: (row) => (
        <div>
          <OrderStatusBadge
            label={row.statusLabel ?? ""}
            status={row.fulfillmentStatus}
            isCancelled={row.isCancelled ?? false}
          />
          <div className="text-[11px] mt-0.5" style={{ color: "var(--text-muted)" }}>
            {fulfillmentText(row.fulfillmentStatus)}
          </div>
        </div>
      ),
    },
    {
      key: "payment",
      header: t("list.table.columns.payment"),
      width: 130,
      cell: (row) => <span style={{ color: "var(--text-muted)" }}>{paymentText(row.paymentStatus)}</span>,
    },
    {
      key: "grandTotal",
      header: t("list.table.columns.grandTotal"),
      numeric: true,
      width: 120,
      cell: (row) => money(row.grandTotal),
    },
    {
      key: "cod",
      header: t("list.table.columns.cod"),
      numeric: true,
      width: 110,
      cell: (row) => money(row.codAmount),
    },
    {
      key: "tracking",
      header: t("list.table.columns.tracking"),
      width: 150,
      cell: (row) =>
        row.trackingNumber ? (
          <code className="text-[11px]">{row.trackingNumber}</code>
        ) : (
          <span style={{ color: "var(--text-muted)" }}>{dash}</span>
        ),
    },
    {
      key: "lines",
      header: t("list.table.columns.lines"),
      numeric: true,
      width: 80,
      cell: (row) => row.lineCount ?? 0,
    },
  ];

  // Nhóm theo ngày tạo (pattern "grouped rows" của Nhanh) — đếm sẵn để câu nhóm có số đơn.
  const countByDay = new Map<string, number>();
  for (const row of rows) {
    const day = dateOnly(row.creationTime ?? null);
    countByDay.set(day, (countByDay.get(day) ?? 0) + 1);
  }

  const groupBy = (row: OrderListItemDto) => {
    const day = dateOnly(row.creationTime ?? null);
    return {
      key: day,
      label: t.rich("list.groupDay", {
        date: day,
        count: String(countByDay.get(day) ?? 0),
        b: (chunks) => <b>{chunks}</b>,
      }),
    };
  };

  const labels: DataTableLabels = {
    caption: t("list.table.caption"),
    loading: tc("dataTable.loading"),
    empty: t("list.table.empty"),
    emptyFiltered: t("list.table.emptyFiltered"),
    error: t("list.table.error"),
    retry: tc("dataTable.retry"),
    selectRow: (rowName) => tc("dataTable.selectRow", { rowName }),
    selectAllPage: tc("dataTable.selectAllPage"),
    selectAllMatching: (count) => tc("dataTable.selectAllMatching", { count: String(count) }),
    clearSelection: tc("dataTable.clearSelection"),
    sortAsc: (column) => tc("dataTable.sortAsc", { column }),
    sortDesc: (column) => tc("dataTable.sortDesc", { column }),
    sortNone: (column) => tc("dataTable.sortNone", { column }),
    // Câu đếm nằm trong `list.groupDay` (đúng định dạng "ngày · N đơn"); bỏ nhãn đếm mặc định.
    groupCount: () => "",
    totalRow: tc("dataTable.totalRow"),
    clearFilters: tc("dataTable.clearFilters"),
  };

  const paginationLabels: PaginationLabels = {
    range: (from, to, all) =>
      t("list.pagination.range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) =>
      t("list.pagination.pageOf", { page: String(current), pageCount: String(pageCount) }),
    pageSize: t("list.pagination.pageSize"),
    prev: t("list.pagination.prev"),
    next: t("list.pagination.next"),
  };

  return (
    <div className="space-y-2">
      <DataTable<OrderListItemDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id ?? ""}
        labels={labels}
        caption={t("list.table.caption")}
        mode="grouped"
        groupBy={groupBy}
        aria-busy={isPending || undefined}
      />

      <Pagination
        page={page}
        total={total}
        pageSize={pageSize}
        pageSizeOptions={[pageSize]}
        disabled={isPending}
        onPageChange={(nextPage) => {
          const target = Math.min(Math.max(1, nextPage), totalPages);
          startTransition(() => router.push(buildHref(target)));
        }}
        labels={paginationLabels}
      />
    </div>
  );
}
