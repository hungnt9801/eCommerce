"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

import { amount, dateOnly, money } from "@/lib/format";
import type { CustomerDto, CustomerLevelDto } from "@/lib/customer";

const PAGE_SIZE = 30;

/**
 * **Bảng danh sách khách + phân trang** — `DataTable` + `Pagination`
 * (`docs/ui/08-chuyen-dot-1.md` §3.10, BR-13). Adapter client mỏng: server
 * page truyền dữ liệu đã tải, wrapper chỉ nối props.
 *
 * 🔒 D5/D6: giữ `pageSize=30` (`D-371` Q3), tham số `q,tab,type,levelId,conNo,page`
 * và link chi tiết `/{business}/customer/{id}`; chỉ đổi lớp trình bày.
 */
export function CustomerListTable({
  business,
  rows,
  levels,
  filters,
  page,
  total,
}: {
  business: string;
  rows: CustomerDto[];
  levels: CustomerLevelDto[];
  filters: { q: string; tab: string; type: string; levelId: string; conNo: string };
  page: number;
  total: number;
}) {
  const router = useRouter();
  const t = useTranslations("common.customers.list");
  const tt = useTranslations("common.customers.enums.type");
  const tc = useTranslations("common.dataTable");
  const tp = useTranslations("common.inventoryBill.pagination");
  const tCommon = useTranslations("common");

  const capTheoId = new Map(levels.map((c) => [c.id, c]));
  const appliedCount = [filters.q, filters.type, filters.levelId, filters.conNo].filter(Boolean).length;

  function hrefFor(nextPage: number): string {
    const q = new URLSearchParams();
    if (filters.q) q.set("q", filters.q);
    if (filters.tab && filters.tab !== "all") q.set("tab", filters.tab);
    if (filters.type) q.set("type", filters.type);
    if (filters.levelId) q.set("levelId", filters.levelId);
    if (filters.conNo === "1") q.set("conNo", "1");
    q.set("page", String(nextPage));
    return `/${business}/customer/list?${q.toString()}`;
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
    range: (from, to, all) => tp("range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) =>
      tp("pageOf", { page: String(current), pageCount: String(pageCount) }),
    pageSize: tp("pageSize"),
    prev: tp("prev"),
    next: tp("next"),
  };

  const columns: DataTableColumn<CustomerDto>[] = [
    {
      key: "id",
      header: t("table.columns.id"),
      width: 90,
      cell: (row) => <span className="font-mono text-[11px]">{row.id.slice(0, 8)}</span>,
    },
    {
      key: "name",
      header: t("table.columns.name"),
      rowHeader: true,
      cell: (row) => (
        <span className="inline-flex items-center gap-1.5">
          <Link className="underline" href={`/${business}/customer/${row.id}`}>
            {row.name}
          </Link>
          {row.vuotHanMucNo ? (
            <Badge tone="danger" size="sm">
              {t("table.overLimit")}
            </Badge>
          ) : null}
        </span>
      ),
    },
    {
      key: "contact",
      header: t("table.columns.contact"),
      cell: (row) => (
        <span>
          {row.phone ?? tCommon("notAvailable")}
          {row.email ? (
            <span className="block text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {row.email}
            </span>
          ) : null}
        </span>
      ),
    },
    {
      key: "type",
      header: t("table.columns.type"),
      width: 120,
      cell: (row) => nhanLoai(row.type, tt, tCommon("notAvailable")),
    },
    {
      key: "level",
      header: t("table.columns.level"),
      width: 130,
      cell: (row) => {
        const cap = row.levelId ? capTheoId.get(row.levelId) : undefined;
        return cap?.name ?? tCommon("notAvailable");
      },
    },
    {
      key: "points",
      header: t("table.columns.points"),
      numeric: true,
      width: 100,
      cell: (row) => amount(row.points),
    },
    {
      key: "accumulated",
      header: t("table.columns.accumulated"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.accumulatedAmount),
    },
    {
      key: "debt",
      header: t("table.columns.debt"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.debtBalance),
    },
    {
      key: "debtLimit",
      header: t("table.columns.debtLimit"),
      numeric: true,
      width: 140,
      cell: (row) => (row.debtLimit > 0 ? money(row.debtLimit) : t("noDebtLimit")),
    },
    {
      key: "created",
      header: t("table.columns.created"),
      width: 130,
      cell: (row) => dateOnly(row.creationTime),
    },
  ];

  return (
    <div className="space-y-2">
      <DataTable<CustomerDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id}
        labels={dataTableLabels}
        loading={false}
        emptyVariant={appliedCount > 0 ? "emptyFiltered" : "empty"}
        onClearFilters={() => router.push(`/${business}/customer/list`)}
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

function nhanLoai(
  value: string | null | undefined,
  t: (key: "retail" | "wholesale" | "agency") => string,
  dash: string,
): string {
  switch (value) {
    case "Retail":
      return t("retail");
    case "Wholesale":
      return t("wholesale");
    case "Agency":
      return t("agency");
    default:
      return value ?? dash;
  }
}
