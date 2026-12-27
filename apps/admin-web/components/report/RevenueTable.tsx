"use client";

import { useTranslations } from "next-intl";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

import { amount, int, money } from "@/lib/format";
import { chuaNgay, type DiemDoanhThuDto, type NhomTrangThaiDonDto } from "@/lib/report";

export function tableLabels(t: ReturnType<typeof useTranslations<"common">>, caption: string, empty: string): DataTableLabels {
  return {
    caption,
    loading: t("dataTable.loading"),
    empty,
    emptyFiltered: empty,
    error: t("reports.revenue.table.error"),
    retry: t("dataTable.retry"),
    selectRow: (rowName) => t("dataTable.selectRow", { rowName }),
    selectAllPage: t("dataTable.selectAllPage"),
    selectAllMatching: (count) => t("dataTable.selectAllMatching", { count: String(count) }),
    clearSelection: t("dataTable.clearSelection"),
    sortAsc: (column) => t("dataTable.sortAsc", { column }),
    sortDesc: (column) => t("dataTable.sortDesc", { column }),
    sortNone: (column) => t("dataTable.sortNone", { column }),
    groupCount: (count) => t("dataTable.groupCount", { count: String(count) }),
    totalRow: t("dataTable.totalRow"),
    clearFilters: t("dataTable.clearFilters"),
  };
}

/**
 * **Bảng doanh thu theo kỳ** (`UI-49` §3.6, BR-05/BR-11) — wrapper `"use client"` để
 * `cell`/`rowKey` (hàm) không đi qua biên RSC. Giữ 6 cột hiện có và cột `tbody tr` cho E2E.
 *
 * `id="revenue-table"` là **bảng thay thế A-17** mà `Chart` trỏ tới (`alternativeTableId`).
 */
export function RevenueTable({
  rows,
  daTongHop,
  homNay,
}: {
  rows: DiemDoanhThuDto[];
  daTongHop: boolean;
  /** Ngày kinh doanh hôm nay (UTC+7): điểm chứa ngày này mang nhãn *tạm tính*. */
  homNay: string;
}) {
  const t = useTranslations("common");

  const columns: DataTableColumn<DiemDoanhThuDto>[] = [
    {
      key: "period",
      header: t("reports.revenue.table.period"),
      cell: (d) =>
        chuaNgay(d, homNay) ? `${d.nhan ?? ""} (${t("reports.revenue.provisional")})` : (d.nhan ?? ""),
      rowHeader: true,
      width: 140,
    },
    {
      key: "retail",
      header: t("reports.revenue.table.retail"),
      numeric: true,
      cell: (d) => amount(d.doanhThuBanLe),
    },
    {
      key: "orders",
      header: t("reports.revenue.table.orders"),
      numeric: true,
      cell: (d) => amount(d.doanhThuDonHang),
    },
    {
      key: "total",
      header: t("reports.revenue.table.total"),
      numeric: true,
      cell: (d) => <span className="font-medium">{amount(d.tongDoanhThu)}</span>,
    },
    {
      key: "vat",
      header: t("reports.revenue.table.vat"),
      numeric: true,
      cell: (d) => amount(d.tienVat),
    },
    {
      key: "documents",
      header: t("reports.revenue.table.documents"),
      numeric: true,
      cell: (d) => int(d.soChungTu),
    },
  ];

  return (
    <div id="revenue-table">
      <DataTable<DiemDoanhThuDto>
        rows={rows}
        columns={columns}
        rowKey={(d) =>
          `${d.nhan ?? ""}|${d.doanhThuBanLe ?? ""}|${d.doanhThuDonHang ?? ""}|${d.soChungTu ?? ""}`
        }
        labels={tableLabels(
          t,
          t("reports.revenue.table.caption"),
          daTongHop ? t("reports.revenue.table.empty") : t("reports.revenue.table.notAggregated"),
        )}
      />
    </div>
  );
}

/**
 * **Bảng "Đơn hàng trong kỳ"** (`UI-49` §3.6) — cùng wrapper client; giữ 3 cột và các số
 * (`tongDon`, `soDonHuy`, `giaTriDon`) do server tính. Empty ≠ error: bảng rỗng chỉ báo
 * "không có đơn hàng nào trong kỳ".
 */
export function RevenueOrderTable({
  rows,
  tongDon,
  soDonHuy,
  giaTriDon,
}: {
  rows: NhomTrangThaiDonDto[];
  tongDon: number | null | undefined;
  soDonHuy: number | null | undefined;
  giaTriDon: number | null | undefined;
}) {
  const t = useTranslations("common");

  const columns: DataTableColumn<NhomTrangThaiDonDto>[] = [
    {
      key: "status",
      header: t("reports.revenue.ordersTable.status"),
      cell: (r) => r.trangThai ?? "",
      rowHeader: true,
    },
    {
      key: "count",
      header: t("reports.revenue.ordersTable.count"),
      numeric: true,
      cell: (r) => int(r.soDon),
    },
    {
      key: "value",
      header: t("reports.revenue.ordersTable.value"),
      numeric: true,
      cell: (r) => amount(r.giaTriDon),
    },
  ];

  return (
    <section className="space-y-2">
      <div className="flex items-baseline justify-between">
        <h2 className="text-[15px] font-semibold">{t("reports.revenue.ordersTitle")}</h2>
        <span className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("reports.revenue.ordersSummary", {
            count: int(tongDon),
            cancelled: int(soDonHuy),
            value: money(giaTriDon),
          })}
        </span>
      </div>
      <DataTable<NhomTrangThaiDonDto>
        rows={rows}
        columns={columns}
        rowKey={(r) => r.trangThai ?? ""}
        labels={tableLabels(
          t,
          t("reports.revenue.ordersTable.caption"),
          t("reports.revenue.ordersEmpty"),
        )}
      />
    </section>
  );
}
