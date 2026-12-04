"use client";

import { useTransition } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { ExportButton, type ExportButtonColumn, type ExportButtonLabels } from "@ecommerce/ui/patterns/ExportButton";
import { FilterBar, type FilterBarLabels } from "@ecommerce/ui/patterns/FilterBar";
import { Input } from "@ecommerce/ui/primitives/Input";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { StatCard, type StatCardLabels } from "@ecommerce/ui/patterns/StatCard";

import { amount, int, qty } from "@/lib/format";
import {
  buildCsv,
  csvFileName,
  type DongTonKhoDto,
  type MatHangSapHetDto,
  type TongQuanTonKhoDto,
} from "@/lib/report";

/** Tải CSV bằng đúng bộ dựng hiện có (`D-36`: BOM + `;` + CRLF) ⇒ nội dung/định dạng không đổi. */
function taiCsv(fileName: string, headers: string[], rows: string[][]): void {
  const blob = new Blob([buildCsv(headers, rows)], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  anchor.rel = "noopener";
  anchor.style.display = "none";
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}

/**
 * Thân màn **Báo cáo tồn kho** (`/{business}/report/inventory`) — `WP-47`/`U47-3`
 * (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 6, BR-11/BR-12/BR-15/BR-20):
 * `PageHeader` + `StatCard` ×4 + `DataTable` ×2 + `ExportButton` + `FilterBar` (ngày).
 *
 * 🔒 D5/D6: giữ `?ngay=`, `tbody tr`, **tên tệp CSV** và **định dạng CSV** (`D-36`) cùng
 *    mọi lời gọi API; chỉ đổi lớp trình bày. `daCoDuLieu = false` ⇒ hiện **"—"** (empty,
 *    **không** "0", **không** error) — giữ hiện trạng.
 */
export function InventoryReportView({
  business,
  ngay,
  homNay,
  data,
  error,
}: {
  business: string;
  ngay: string;
  homNay: string;
  data: TongQuanTonKhoDto | null;
  /** Mã lỗi `HTTP · eCommerce:…` do server giải; `null` khi tải được. */
  error: string | null;
}) {
  const t = useTranslations("common.inventoryReport");
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  const bc = data;
  const theoKho = bc?.theoKho ?? [];
  const sapHet = bc?.sapHet ?? [];
  const daCoDuLieu = bc?.daCoDuLieu === true;

  const ngayChup = bc?.ngayChup ?? homNay;

  // CSV: cột bảng và cột CSV là **cùng** nguồn nhãn; số thô, không dấu phân cách nghìn.
  const cotKho = [
    t("tables.columns.warehouse"),
    t("tables.columns.skuCount"),
    t("tables.columns.onHand"),
    t("tables.columns.available"),
    t("tables.columns.holding"),
  ];
  const cotSapHet = [
    t("tables.columns.sku"),
    t("tables.columns.warehouse"),
    t("tables.columns.onHand"),
    t("tables.columns.available"),
  ];

  const csvKho = theoKho.map((k) => [
    k.kho ?? k.warehouseId ?? "",
    String(k.soSku ?? 0),
    String(k.onHand ?? 0),
    String(k.khaDung ?? 0),
    String(k.tamGiu ?? 0),
  ]);
  const csvSapHet = sapHet.map((m) => [
    m.sku ?? "",
    m.kho ?? m.warehouseId ?? "",
    String(m.onHand ?? 0),
    String(m.khaDung ?? 0),
  ]);

  const exportLabels: ExportButtonLabels = {
    export: t("export.label"),
    exporting: t("export.exporting"),
    empty: t("export.empty"),
    scopeHint: (count) => t("export.scopeHint", { count: String(count) }),
    error: t("export.error"),
  };

  const filterBarLabels: FilterBarLabels = {
    submit: t("filterBar.submit"),
    reset: t("filterBar.reset"),
    savedTitle: t("filterBar.savedTitle"),
    saveCurrent: t("filterBar.saveCurrent"),
    savedHeading: t("filterBar.savedHeading"),
    applySaved: (name) => t("filterBar.applySaved", { name }),
    deleteSaved: (name) => t("filterBar.deleteSaved", { name }),
    appliedCount: (count) => t("filterBar.appliedCount", { count: String(count) }),
    dialogTitle: t("filterBar.dialogTitle"),
    dialogDescription: t("filterBar.dialogDescription"),
    nameLabel: t("filterBar.nameLabel"),
    namePlaceholder: t("filterBar.namePlaceholder"),
    confirm: t("filterBar.confirm"),
    cancel: t("filterBar.cancel"),
    close: t("filterBar.close"),
    storageNote: t("filterBar.storageNote"),
    overwriteTitle: t("filterBar.overwriteTitle"),
    overwriteDescription: (name) => t("filterBar.overwriteDescription", { name }),
    deleteTitle: t("filterBar.deleteTitle"),
    deleteDescription: (name) => t("filterBar.deleteDescription", { name }),
  };

  const statCardLabels: StatCardLabels = {
    comparePeriod: t("statCard.comparePeriod"),
    up: t("statCard.up"),
    down: t("statCard.down"),
    flat: t("statCard.flat"),
    sparklineAlt: (days) => t("statCard.sparklineAlt", { days: String(days) }),
    error: t("statCard.error"),
  };

  const makeTableLabels = (caption: string, empty: string): DataTableLabels => ({
    caption,
    loading: t("table.loading"),
    empty,
    emptyFiltered: t("table.emptyFiltered"),
    error: t("table.error"),
    retry: t("table.retry"),
    selectRow: (rowName) => t("table.selectRow", { rowName }),
    selectAllPage: t("table.selectAllPage"),
    selectAllMatching: (count) => t("table.selectAllMatching", { count: String(count) }),
    clearSelection: t("table.clearSelection"),
    sortAsc: (column) => t("table.sortAsc", { column }),
    sortDesc: (column) => t("table.sortDesc", { column }),
    sortNone: (column) => t("table.sortNone", { column }),
    groupCount: (count) => t("table.groupCount", { count: String(count) }),
    totalRow: t("table.totalRow"),
    clearFilters: t("table.clearFilters"),
  });

  const khoColumns: DataTableColumn<DongTonKhoDto>[] = [
    {
      key: "warehouse",
      header: t("tables.columns.warehouse"),
      cell: (k) => k.kho ?? k.warehouseId,
    },
    {
      key: "soSku",
      header: t("tables.columns.skuCount"),
      numeric: true,
      cell: (k) => int(k.soSku),
    },
    {
      key: "onHand",
      header: t("tables.columns.onHand"),
      numeric: true,
      cell: (k) => qty(k.onHand),
    },
    {
      key: "available",
      header: t("tables.columns.available"),
      numeric: true,
      cell: (k) => <span className="font-medium">{qty(k.khaDung)}</span>,
    },
    {
      key: "holding",
      header: t("tables.columns.holding"),
      numeric: true,
      cell: (k) => qty(k.tamGiu),
    },
  ];

  const sapHetColumns: DataTableColumn<MatHangSapHetDto>[] = [
    {
      key: "sku",
      header: t("tables.columns.sku"),
      cell: (m) => m.sku,
    },
    {
      key: "warehouse",
      header: t("tables.columns.warehouse"),
      cell: (m) => m.kho ?? m.warehouseId,
    },
    {
      key: "onHand",
      header: t("tables.columns.onHand"),
      numeric: true,
      cell: (m) => qty(m.onHand),
    },
    {
      key: "available",
      header: t("tables.columns.available"),
      numeric: true,
      cell: (m) => (
        <span className="tabular" style={{ color: "var(--danger)" }}>
          {qty(m.khaDung)}
        </span>
      ),
    },
  ];

  const khoExportColumns: ExportButtonColumn<DongTonKhoDto>[] = [
    { key: "warehouse", label: cotKho[0], csvValue: (k) => k.kho ?? k.warehouseId ?? "" },
    { key: "soSku", label: cotKho[1], csvValue: (k) => String(k.soSku ?? 0) },
    { key: "onHand", label: cotKho[2], csvValue: (k) => String(k.onHand ?? 0) },
    { key: "available", label: cotKho[3], csvValue: (k) => String(k.khaDung ?? 0) },
    { key: "holding", label: cotKho[4], csvValue: (k) => String(k.tamGiu ?? 0) },
  ];

  const sapHetExportColumns: ExportButtonColumn<MatHangSapHetDto>[] = [
    { key: "sku", label: cotSapHet[0], csvValue: (m) => m.sku ?? "" },
    { key: "warehouse", label: cotSapHet[1], csvValue: (m) => m.kho ?? m.warehouseId ?? "" },
    { key: "onHand", label: cotSapHet[2], csvValue: (m) => String(m.onHand ?? 0) },
    { key: "available", label: cotSapHet[3], csvValue: (m) => String(m.khaDung ?? 0) },
  ];

  const fileNameKho = csvFileName("ton-kho", { tu: ngayChup });
  const fileNameSapHet = csvFileName("sap-het", { tu: ngayChup });

  return (
    <div className="space-y-4">
      <PageHeader
        title={t("page.title")}
        description={t.rich("page.description", { b: (chunks) => <b>{chunks}</b> })}
        labels={{ breadcrumb: t("page.breadcrumb"), back: t("page.back") }}
        actions={
          <>
            <ExportButton<DongTonKhoDto>
              columns={khoExportColumns}
              rows={theoKho}
              filename={fileNameKho}
              labels={exportLabels}
              onExport={() => taiCsv(fileNameKho, cotKho, csvKho)}
            />
            <Button asChild variant="secondary" style={{ paddingInline: "14px" }}>
              <Link href={`/${business}/report/revenue`}>{t("page.revenueLink")}</Link>
            </Button>
          </>
        }
      />

      <FilterBar
        asForm
        action={`/${business}/report/inventory`}
        method="get"
        onSubmit={(values) => {
          const next = typeof values.ngay === "string" ? values.ngay : "";
          const query = next ? `?ngay=${encodeURIComponent(next)}` : "";
          startTransition(() => router.push(`/${business}/report/inventory${query}`));
        }}
        onReset={() => startTransition(() => router.push(`/${business}/report/inventory`))}
        appliedCount={ngay ? 1 : 0}
        storageKey={`nh:filters:v2:${business}:report-inventory`}
        resultText={t.rich("capturedOn", {
          date: bc?.ngayChup ?? t("noCapture"),
          b: (chunks) => <b>{chunks}</b>,
        })}
        labels={filterBarLabels}
      >
        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.date")}
          </span>
          <Input
            className="mt-0.5"
            type="date"
            name="ngay"
            defaultValue={ngay}
            style={{ paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          />
        </label>
      </FilterBar>

      {error ? (
        <ErrorState
          title={t("loadError.title", { code: error })}
          description={t.rich("loadError.description", {
            code: (chunks) => <code>{chunks}</code>,
          })}
          retrying={isPending}
          onRetry={() => startTransition(() => router.refresh())}
          retryLabel={t("loadError.retry")}
        />
      ) : (
        <>
          {!daCoDuLieu ? (
            <Card className="p-4 text-[13px]">
              <div>
                <b>{t("notCaptured.title")}</b> —{" "}
                {t.rich("notCaptured.description", {
                  code: (chunks) => <code>{chunks}</code>,
                })}
              </div>
              <div className="text-[12px] mt-1" style={{ color: "var(--text-muted)" }}>
                {t.rich("notCaptured.note", { b: (chunks) => <b>{chunks}</b> })}
              </div>
            </Card>
          ) : null}

          <div className="grid grid-cols-4 gap-3">
            <StatCard
              size="md"
              label={t("kpi.onHand")}
              value={daCoDuLieu ? qty(bc?.tongOnHand) : "—"}
              labels={statCardLabels}
              loading={isPending}
            />
            <StatCard
              size="md"
              label={t("kpi.available")}
              value={daCoDuLieu ? qty(bc?.tongKhaDung) : "—"}
              labels={statCardLabels}
              loading={isPending}
            />
            <StatCard
              size="md"
              label={t("kpi.counts")}
              value={daCoDuLieu ? `${int(bc?.soKho)} · ${int(bc?.soSku)}` : "—"}
              labels={statCardLabels}
              loading={isPending}
            />
            <StatCard
              size="md"
              label={t("kpi.lowStock")}
              value={daCoDuLieu ? int(sapHet.length) : "—"}
              labels={statCardLabels}
              loading={isPending}
            />
          </div>

          <DataTable<DongTonKhoDto>
            rows={theoKho}
            columns={khoColumns}
            rowKey={(k) => `${k.warehouseId ?? ""}-${k.kho ?? ""}`}
            labels={makeTableLabels(t("tables.warehouseCaption"), t("tables.warehouseEmpty"))}
            loading={isPending}
          />

          <section className="space-y-2">
            <h2 className="text-[15px] font-semibold">{t("tables.lowStockTitle")}</h2>
            <DataTable<MatHangSapHetDto>
              rows={sapHet}
              columns={sapHetColumns}
              rowKey={(m) => `${m.warehouseId ?? ""}-${m.sku ?? ""}`}
              labels={makeTableLabels(t("tables.lowStockCaption"), t("tables.lowStockEmpty"))}
              loading={isPending}
              toolbar={
                <ExportButton<MatHangSapHetDto>
                  columns={sapHetExportColumns}
                  rows={sapHet}
                  filename={fileNameSapHet}
                  labels={exportLabels}
                  onExport={() => taiCsv(fileNameSapHet, cotSapHet, csvSapHet)}
                />
              }
            />
          </section>

          <Card className="p-4 text-[12px] space-y-1" style={{ color: "var(--text-muted)" }}>
            <div className="font-medium" style={{ color: "var(--text)" }}>
              {t("note.title")}
            </div>
            <div>
              {t.rich("note.definition", {
                b: (chunks) => <b>{chunks}</b>,
                code: (chunks) => <code>{chunks}</code>,
              })}
            </div>
            <div>
              {t.rich("note.threshold", {
                b: (chunks) => <b>{chunks}</b>,
                code: (chunks) => <code>{chunks}</code>,
              })}
            </div>
            <div>{t("note.holdingFooter", { amount: amount(bc?.tongTamGiu ?? 0) })}</div>
          </Card>
        </>
      )}
    </div>
  );
}
