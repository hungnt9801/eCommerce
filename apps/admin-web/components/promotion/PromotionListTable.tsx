"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Badge, type BadgeProps } from "@ecommerce/ui/primitives/Badge";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

import { dateOnly, int, money, qty } from "@/lib/format";
import {
  type NhanI18n,
  type PromotionListItemDto,
  nhanKieuGiam,
  nhanLoai,
  nhanTrangThai,
} from "@/lib/promotion";

const PAGE_SIZE = 50;

function trangThaiTone(status: number | undefined): NonNullable<BadgeProps["tone"]> {
  if (status === 1 || status === 2) return "success";
  if (status === 0) return "warning";
  if (status === 3) return "warning2";
  return "neutral";
}

function moTaGiam(row: PromotionListItemDto, te: NhanI18n): string {
  if (row.discountKind === 0) {
    return `${nhanKieuGiam(row.discountKind, te)} ${qty(row.discountValue)}%`;
  }
  if (row.discountKind === 1) {
    return `${nhanKieuGiam(row.discountKind, te)} ${money(row.discountValue)}`;
  }
  return nhanKieuGiam(row.discountKind, te);
}

/**
 * **Bảng danh sách khuyến mãi + phân trang** — `DataTable` + `Pagination`
 * (`docs/ui/08-chuyen-dot-1.md` §3.7). Giữ cỡ trang **50** (`D-371` Q3) và
 * giữ `status,kind,page` khi đổi trang.
 *
 * 🔒 D5/D6: chỉ đổi lớp trình bày; Badge dùng cặp `--<tone>-soft/-on-soft`.
 */
export function PromotionListTable({
  business,
  rows,
  page,
  total,
  status,
  kind,
  error,
}: {
  business: string;
  rows: PromotionListItemDto[];
  page: number;
  total: number;
  status: string;
  kind: string;
  error: string | null;
}) {
  const router = useRouter();
  const t = useTranslations("common.promotions.list");
  const tc = useTranslations("common.dataTable");
  const te = useTranslations("common.promotions.enums");
  const tp = useTranslations("common.inventoryBill.pagination");

  const appliedCount = [status, kind].filter(Boolean).length;

  function hrefFor(nextPage: number): string {
    const q = new URLSearchParams();
    if (status) q.set("status", status);
    if (kind) q.set("kind", kind);
    if (nextPage > 1) q.set("page", String(nextPage));
    const query = q.toString();
    return `/${business}/promotion${query ? `?${query}` : ""}`;
  }

  const dataTableLabels: DataTableLabels = {
    caption: t("table.caption"),
    loading: tc("loading"),
    empty: t("table.empty"),
    emptyFiltered: t("table.emptyFiltered"),
    error: t("table.error"),
    retry: tc("retry"),
    selectRow: (rowName) => tc("selectRow", { rowName }),
    selectAllPage: tc("selectAllPage"),
    selectAllMatching: (count) => tc("selectAllMatching", { count: String(count) }),
    clearSelection: tc("clearSelection"),
    sortAsc: (column) => tc("sortAsc", { column }),
    sortDesc: (column) => tc("sortDesc", { column }),
    sortNone: (column) => tc("sortNone", { column }),
    groupCount: (count) => tc("groupCount", { count: String(count) }),
    totalRow: tc("totalRow"),
    clearFilters: tc("clearFilters"),
  };

  const paginationLabels: PaginationLabels = {
    range: (from, to, all) =>
      tp("range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) =>
      tp("pageOf", { page: String(current), pageCount: String(pageCount) }),
    pageSize: tp("pageSize"),
    prev: tp("prev"),
    next: tp("next"),
  };

  const columns: DataTableColumn<PromotionListItemDto>[] = [
    {
      key: "code",
      header: t("table.columns.code"),
      width: 150,
      cell: (row) => (
        <span className="font-mono text-[12px]" style={{ color: "var(--primary)" }}>
          {row.code}
        </span>
      ),
    },
    {
      key: "name",
      header: t("table.columns.name"),
      cell: (row) => <span className="font-medium">{row.name}</span>,
    },
    {
      key: "kind",
      header: t("table.columns.kind"),
      width: 150,
      cell: (row) => nhanLoai(row.kind, te),
    },
    {
      key: "discountKind",
      header: t("table.columns.discountKind"),
      width: 140,
      cell: (row) => moTaGiam(row, te),
    },
    {
      key: "status",
      header: t("table.columns.status"),
      width: 120,
      cell: (row) => (
        <Badge tone={trangThaiTone(row.status)}>{nhanTrangThai(row.status, te)}</Badge>
      ),
    },
    {
      key: "used",
      header: t("table.columns.used"),
      width: 110,
      numeric: true,
      cell: (row) => int(row.usedCount),
    },
    {
      key: "maxUsage",
      header: t("table.columns.maxUsage"),
      width: 120,
      numeric: true,
      cell: (row) =>
        row.maxUsageTotal == null
          ? t("table.unlimited")
          : int(row.maxUsageTotal),
    },
    {
      key: "startsAt",
      header: t("table.columns.startsAt"),
      width: 150,
      cell: (row) => dateOnly(row.startsAtUtc),
    },
    {
      key: "action",
      header: t("table.columns.action"),
      width: 110,
      hideable: false,
      cell: (row) => (
        <Link className="ui-btn ui-btn--sm" href={`/${business}/promotion/${row.id}`}>
          {t("detail")}
        </Link>
      ),
    },
  ];

  return (
    <div className="space-y-2">
      <DataTable<PromotionListItemDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id ?? ""}
        labels={dataTableLabels}
        loading={false}
        error={error ?? undefined}
        onRetry={() => router.refresh()}
        emptyVariant={appliedCount > 0 ? "emptyFiltered" : "empty"}
        onClearFilters={() => router.push(`/${business}/promotion`)}
      />

      <Pagination
        page={page}
        total={total}
        pageSize={PAGE_SIZE}
        pageSizeOptions={[PAGE_SIZE]}
        onPageChange={(nextPage) => router.push(hrefFor(nextPage))}
        labels={paginationLabels}
      />
    </div>
  );
}
