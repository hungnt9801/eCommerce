"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

import { amount, dateOnly, money } from "@/lib/format";
import type { CustomerDetailDto } from "@/lib/customer";
import type { OrderListItemDto } from "@/lib/order";
import type { RetailBillDto } from "@/lib/pos";

/** Dòng công nợ lấy thẳng từ DTO chi tiết (phần tử vẫn mang `?` của OpenAPI). */
type CongNoRow = NonNullable<CustomerDetailDto["congNo"]>[number];

/**
 * **3 bảng tab của chi tiết khách** — adapter client mỏng cho `DataTable`
 * (`docs/ui/08-chuyen-dot-1.md` §3.11, BR-14). Server page tải dữ liệu rồi
 * truyền `rows`; wrapper chỉ nối cột + nhãn.
 *
 * 🔒 D5/D6: giữ endpoint/tham số/link và cách định dạng; chỉ đổi lớp trình bày.
 */

export function CustomerOrdersTable({
  business,
  rows,
  total,
}: {
  business: string;
  rows: OrderListItemDto[];
  total: number;
}) {
  const t = useTranslations("common.customers.ordersTable");
  const tc = useTranslations("common.dataTable");
  const labels = bangNhan(tc, t);

  const columns: DataTableColumn<OrderListItemDto>[] = [
    {
      key: "number",
      header: t("columns.number"),
      cell: (row) => <span className="font-mono text-[11px]">{row.number}</span>,
    },
    {
      key: "channel",
      header: t("columns.channel"),
      width: 130,
      cell: (row) => row.channelCode,
    },
    {
      key: "status",
      header: t("columns.status"),
      cell: (row) => row.statusLabel,
    },
    {
      key: "total",
      header: t("columns.total"),
      numeric: true,
      width: 150,
      cell: (row) => money(row.grandTotal),
    },
    {
      key: "created",
      header: t("columns.created"),
      width: 130,
      cell: (row) => dateOnly(row.creationTime),
    },
    {
      key: "action",
      header: t("columns.action"),
      width: 90,
      hideable: false,
      cell: (row) => (
        <Link className="underline" href={`/${business}/order/manage/${row.id}`}>
          {t("columns.open")}
        </Link>
      ),
    },
  ];

  return (
    <div className="space-y-2">
      <DataTable<OrderListItemDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id ?? ""}
        labels={labels}
        loading={false}
      />
      <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("note", { total: money(total) })}
      </p>
    </div>
  );
}

export function CustomerInvoicesTable({
  business,
  rows,
  total,
}: {
  business: string;
  rows: RetailBillDto[];
  total: number;
}) {
  const t = useTranslations("common.customers.invoicesTable");
  const tc = useTranslations("common.dataTable");
  const labels = bangNhan(tc, t);

  const columns: DataTableColumn<RetailBillDto>[] = [
    {
      key: "number",
      header: t("columns.number"),
      cell: (row) => <span className="font-mono text-[11px]">{row.number}</span>,
    },
    {
      key: "status",
      header: t("columns.status"),
      width: 120,
      cell: (row) => (row.status === "Voided" ? t("status.voided") : t("status.sold")),
    },
    {
      key: "totalPayment",
      header: t("columns.totalPayment"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.totalPayment),
    },
    {
      key: "paid",
      header: t("columns.paid"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.paidAmount),
    },
    {
      key: "debt",
      header: t("columns.debt"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.debtAmount),
    },
    {
      key: "points",
      header: t("columns.points"),
      numeric: true,
      width: 140,
      cell: (row) => `+${amount(row.pointsEarned)} / −${amount(row.pointsUsed)}`,
    },
    {
      key: "created",
      header: t("columns.created"),
      width: 130,
      cell: (row) => dateOnly(row.creationTime),
    },
    {
      key: "action",
      header: t("columns.action"),
      width: 80,
      hideable: false,
      cell: (row) => (
        <Link className="underline" href={`/${business}/print/bill/${row.id}`}>
          {t("columns.print")}
        </Link>
      ),
    },
  ];

  return (
    <div className="space-y-2">
      <DataTable<RetailBillDto>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id ?? ""}
        labels={labels}
        loading={false}
      />
      <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("note", { total: money(total) })}
      </p>
    </div>
  );
}

export function CustomerDebtTable({ rows }: { rows: CongNoRow[] }) {
  const t = useTranslations("common.customers.debtTable");
  const tc = useTranslations("common.dataTable");
  const tCommon = useTranslations("common");
  const labels = bangNhan(tc, t);

  const columns: DataTableColumn<CongNoRow>[] = [
    {
      key: "number",
      header: t("columns.number"),
      cell: (row) => <span className="font-mono text-[11px]">{row.number}</span>,
    },
    {
      key: "totalPayment",
      header: t("columns.totalPayment"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.totalPayment),
    },
    {
      key: "paid",
      header: t("columns.paid"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.paidAmount),
    },
    {
      key: "debt",
      header: t("columns.debt"),
      numeric: true,
      width: 140,
      cell: (row) => money(row.debtAmount),
    },
    {
      key: "dueDate",
      header: t("columns.dueDate"),
      width: 150,
      cell: (row) => (row.dueDateUtc ? dateOnly(row.dueDateUtc) : tCommon("notAvailable")),
    },
    {
      key: "overdue",
      header: t("columns.overdue"),
      width: 110,
      cell: (row) => (row.quaHan ? t("overdueYes") : tCommon("notAvailable")),
    },
    {
      key: "created",
      header: t("columns.created"),
      width: 130,
      cell: (row) => dateOnly(row.creationTime),
    },
  ];

  return (
    <DataTable<CongNoRow>
      rows={rows}
      columns={columns}
      rowKey={(row) => row.billId ?? row.number ?? ""}
      labels={labels}
      loading={false}
    />
  );
}

/** Nối nhãn chung của `DataTable` + nhãn theo màn (caption/empty/error). */
function bangNhan(
  tc: ReturnType<typeof useTranslations>,
  t: ReturnType<typeof useTranslations>,
): DataTableLabels {
  return {
    caption: t("caption"),
    loading: tc("loading"),
    empty: t("empty"),
    emptyFiltered: t("emptyFiltered"),
    error: t("error"),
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
}
