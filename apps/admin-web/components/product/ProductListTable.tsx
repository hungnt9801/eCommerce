"use client";

import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { useTransition } from "react";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

import { dateOnly, int, money } from "@/lib/format";

export type ProductRow = {
  id: string;
  code: string;
  name: string;
  sku: string | null;
  barcode: string | null;
  price: number | null;
  status: string;
  variantCount: number;
  creationTime: string;
};

/**
 * Bảng **danh sách sản phẩm** (`/{business}/product/item`) — wrapper `"use client"` vì
 * `DataTable`/`Pagination` nhận hàm (`docs/ui/01-kien-truc-ui.md` §13.1; `09-chuyen-dot-2.md`
 * §3.5, BR-05/BR-10).
 *
 * 🔒 D5/D6: giữ **8 cột** (ID · Mã · Tên · SKU · Giá bán · Biến thể · Trạng thái · Ngày tạo),
 *    `tbody tr` lọc theo text, màu mã SP `--link-text`, `pageSize=20` và tham số `q,status,page`.
 */
export function ProductListTable({
  business,
  rows,
  q,
  status,
  page,
  total,
  pageSize,
}: {
  business: string;
  rows: ProductRow[];
  q: string;
  status: string;
  page: number;
  total: number;
  pageSize: number;
}) {
  const t = useTranslations("common.products");
  const tc = useTranslations("common");
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  const dash = tc("notAvailable");
  const totalPages = Math.max(1, Math.ceil(total / Math.max(1, pageSize)));

  const buildHref = (nextPage: number): string => {
    const params = new URLSearchParams();
    if (q) params.set("q", q);
    if (status) params.set("status", status);
    if (nextPage > 1) params.set("page", String(nextPage));
    const query = params.toString();
    return `/${business}/product/item${query ? `?${query}` : ""}`;
  };

  const statusText = (value: string): string => {
    switch (value.toLowerCase()) {
      case "draft":
        return t("enums.status.draft");
      case "published":
        return t("enums.status.published");
      case "unpublished":
        return t("enums.status.unpublished");
      case "archived":
        return t("enums.status.archived");
      default:
        return value;
    }
  };

  const columns: DataTableColumn<ProductRow>[] = [
    {
      key: "id",
      header: t("table.columns.id"),
      width: 90,
      cell: (row) => (
        <span className="tabular" style={{ color: "var(--text-muted)" }}>
          {row.id.slice(0, 8)}
        </span>
      ),
    },
    {
      key: "code",
      header: t("table.columns.code"),
      width: 130,
      cell: (row) => <span style={{ color: "var(--link-text)" }}>{row.code}</span>,
    },
    {
      key: "name",
      header: t("table.columns.name"),
      cell: (row) => <span className="font-medium">{row.name}</span>,
    },
    {
      key: "sku",
      header: t("table.columns.sku"),
      width: 140,
      cell: (row) => row.sku ?? dash,
    },
    {
      key: "price",
      header: t("table.columns.price"),
      numeric: true,
      width: 130,
      cell: (row) => money(row.price),
    },
    {
      key: "variantCount",
      header: t("table.columns.variants"),
      numeric: true,
      width: 120,
      cell: (row) => int(row.variantCount),
    },
    {
      key: "status",
      header: t("table.columns.status"),
      width: 130,
      cell: (row) => (
        <Badge tone={row.status === "Published" ? "success" : "neutral"} size="sm">
          {statusText(row.status)}
        </Badge>
      ),
    },
    {
      key: "creationTime",
      header: t("table.columns.created"),
      width: 140,
      cell: (row) => (
        <span className="tabular" style={{ color: "var(--text-muted)" }}>
          {dateOnly(row.creationTime)}
        </span>
      ),
    },
  ];

  const labels: DataTableLabels = {
    caption: t("table.caption"),
    loading: tc("dataTable.loading"),
    empty: t("table.empty"),
    emptyFiltered: t("table.emptyFiltered"),
    error: t("table.error"),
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
      <DataTable<ProductRow>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        caption={t("table.caption")}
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
