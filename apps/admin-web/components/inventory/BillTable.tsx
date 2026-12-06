"use client";

import { useEffect, useMemo, useState, useTransition } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { BulkActionBar, type BulkAction, type BulkActionBarLabels, type BulkActionBarResult } from "@ecommerce/ui/patterns/BulkActionBar";
import { Button } from "@ecommerce/ui/primitives/Button";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { ExportButton, type ExportButtonColumn, type ExportButtonLabels } from "@ecommerce/ui/patterns/ExportButton";
import { FilterBar, type FilterBarLabels } from "@ecommerce/ui/patterns/FilterBar";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";
import { type ColumnChooserLabels } from "@ecommerce/ui/patterns/ColumnChooser";

import { docLoiApi } from "@/lib/api-error";
import { amount, dateTime } from "@/lib/format";
import { DIRECTION_LABEL, MODE_OPTIONS, STATUS_LABEL, TYPE_LABEL, type Bill } from "@/lib/stock";
import { DirectionBadge, StatusBadge } from "./Badges";
import { migrateLegacySavedFilters, savedFiltersStorageKey } from "./SavedFilters";

export type BillRow = Bill & { warehouseCode: string; warehouseName: string };

export type WarehouseOption = { id: string; code: string; name: string };

export type BillFilters = {
  direction: string;
  mode: string;
  status: string;
  warehouseId: string;
  from: string;
  to: string;
};

type KetQuaHang = { number: string; ok: boolean; text: string; code?: string | null };

const COLUMN_KEYS = {
  number: "number",
  date: "date",
  direction: "direction",
  mode: "mode",
  type: "type",
  warehouse: "warehouse",
  lines: "lines",
  amount: "amount",
  status: "status",
  action: "action",
} as const;

/**
 * **DS phiếu kho** — thân màn dùng pattern T2 (`docs/ui/07-shell-thi-diem.md`
 * §3.9 hàng 1): `FilterBar` + `DataTable` (+ `ColumnChooser`) + `BulkActionBar`
 * + `ExportButton` + `Pagination`.
 *
 * 🔒 D5/D6: giữ nguyên `data-testid`/URL/tham số (`direction, mode, status,
 *    warehouseId, from, to, page`; in `?ids=a,b`) và hành vi nghiệp vụ (gọi
 *    đúng API `…/post|/cancel`, idempotency ở server). Chỉ đổi lớp trình bày.
 * 🔒 Gói `@ecommerce/ui` chỉ trình bày; app cấp dữ liệu, `next/link`, `next/navigation`
 *    và chuỗi `next-intl`.
 *
 * 🚨 **Bulk vẫn gọi API từng phiếu** (không có endpoint hàng loạt): `POST
 *    /stock/bills/{id}/post` là **một cửa duy nhất** đi qua `StockPostingService`
 *    (khoá phân tán + idempotency + append-only). Gọi lại an toàn nhờ mã `0010`.
 */
export function BillTable({
  business,
  rows,
  warehouses,
  filters,
  page,
  total,
  pageSize,
  error,
}: {
  business: string;
  rows: BillRow[];
  warehouses: WarehouseOption[];
  filters: BillFilters;
  page: number;
  total: number;
  pageSize: number;
  /** Mã lỗi `HTTP · eCommerce:…` do server giải; `null` khi tải được. */
  error: string | null;
}) {
  const t = useTranslations("common.inventoryBill");
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [dangChay, setDangChay] = useState<"post" | "cancel" | null>(null);
  const [ketQua, setKetQua] = useState<KetQuaHang[] | null>(null);
  const [soBoQua, setSoBoQua] = useState(0);
  const [storageReady, setStorageReady] = useState(false);

  const storageKey = savedFiltersStorageKey(business);
  const columnStorageKey = `nh:cols:v1:${business}:inventory-bill`;

  // Đọc v1 **một lần** rồi chuyển v2 TRƯỚC khi `FilterBar` đọc storage (§13.4);
  // `storageReady` đổi `key` để `FilterBar` mount lại sau khi đã ghi v2.
  useEffect(() => {
    migrateLegacySavedFilters(storageKey);
    setStorageReady(true);
  }, [storageKey]);

  const selectedRows = useMemo(() => rows.filter((row) => selected.has(row.id)), [rows, selected]);

  const buildHref = (next: BillFilters, targetPage: number): string => {
    const q = new URLSearchParams();
    if (next.direction) q.set("direction", next.direction);
    if (next.mode) q.set("mode", next.mode);
    if (next.status) q.set("status", next.status);
    if (next.warehouseId) q.set("warehouseId", next.warehouseId);
    if (next.from) q.set("from", next.from);
    if (next.to) q.set("to", next.to);
    if (targetPage > 1) q.set("page", String(targetPage));
    const query = q.toString();
    return `/${business}/inventory/bill${query ? `?${query}` : ""}`;
  };

  const readString = (value: unknown): string => (typeof value === "string" ? value : "");

  const applyFilters = (next: Record<string, unknown>): void => {
    const target = buildHref(
      {
        direction: readString(next.direction),
        mode: readString(next.mode),
        status: readString(next.status),
        warehouseId: readString(next.warehouseId),
        from: readString(next.from),
        to: readString(next.to),
      },
      1,
    );
    startTransition(() => router.push(target));
  };

  const appliedCount = [
    filters.direction,
    filters.mode,
    filters.warehouseId,
    filters.from,
    filters.to,
  ].filter(Boolean).length;
  const activeFilter = appliedCount > 0 || Boolean(filters.status);

  const totalPages = Math.max(1, Math.ceil(total / Math.max(1, pageSize)));
  const rangeText =
    total === 0 ? "0" : `${(page - 1) * pageSize + 1}–${Math.min(page * pageSize, total)} / ${total}`;

  async function chayBulk(action: "post" | "cancel") {
    const mucTieu = selectedRows.filter((row) => row.status === "Draft");

    if (mucTieu.length === 0) {
      // 🚨 "Không có gì để làm" KHÔNG phải lỗi — báo đỏ ở đây dạy người dùng bỏ qua màu đỏ.
      setKetQua([]);
      setSoBoQua(selectedRows.length);
      return;
    }

    setDangChay(action);
    setKetQua(null);
    setSoBoQua(selectedRows.length - mucTieu.length);

    const kq: KetQuaHang[] = [];

    for (const phieu of mucTieu) {
      try {
        const res = await fetch(`/api/proxy/v1/stock/bills/${phieu.id}/${action}`, { method: "POST" });
        const raw = await res.text();
        let body: unknown = null;
        try {
          body = raw.length > 0 ? JSON.parse(raw) : null;
        } catch {
          body = null;
        }

        if (!res.ok) {
          const loi = docLoiApi(body, res.status);
          kq.push({ number: phieu.number, ok: false, text: loi.message, code: loi.code });
          continue;
        }

        const butToan =
          body && typeof body === "object" && "postedEntries" in body
            ? Number((body as { postedEntries?: number }).postedEntries ?? 0)
            : null;

        kq.push({
          number: phieu.number,
          ok: true,
          text:
            action === "post"
              ? t("bulk.postedOk", { count: String(butToan ?? 0) })
              : t("bulk.cancelledOk"),
        });
      } catch {
        kq.push({ number: phieu.number, ok: false, text: t("bulk.proxyError") });
      }
    }

    setKetQua(kq);
    setDangChay(null);
    router.refresh();
  }

  function inPhieu() {
    const ids = (selectedRows.length > 0 ? selectedRows : rows).map((row) => row.id);
    if (ids.length === 0) return;
    window.open(`/${business}/inventory/bill/print?ids=${ids.join(",")}`, "_blank");
  }

  const dataTableLabels: DataTableLabels = {
    caption: t("table.caption"),
    loading: t("table.loading"),
    empty: t("table.empty"),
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

  const paginationLabels: PaginationLabels = {
    range: (from, to, all) =>
      t("pagination.range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) =>
      t("pagination.pageOf", { page: String(current), pageCount: String(pageCount) }),
    pageSize: t("pagination.pageSize"),
    prev: t("pagination.prev"),
    next: t("pagination.next"),
  };

  const bulkLabels: BulkActionBarLabels = {
    selected: (count) => t("bulk.selected", { count: String(count) }),
    selectedRegion: t("bulk.region"),
    clear: t("bulk.clear"),
    running: t("bulk.running"),
    success: (count) => t("bulk.success", { count: String(count) }),
    skipped: (count) => t("bulk.skipped", { count: String(count) }),
    failed: (count) => t("bulk.failed", { count: String(count) }),
    actionsMenu: t("bulk.actionsMenu"),
  };

  const chooserLabels: ColumnChooserLabels = {
    title: t("columns.title"),
    reset: t("columns.reset"),
    search: t("columns.search"),
    pinnedHint: t("columns.pinnedHint"),
  };

  const exportLabels: ExportButtonLabels = {
    export: t("toolbar.export"),
    exporting: t("toolbar.exporting"),
    empty: t("toolbar.exportEmpty"),
    scopeHint: (count) => t("toolbar.exportScopeHint", { count: String(count) }),
    error: t("toolbar.exportError"),
  };

  const csvValue: Record<string, (row: BillRow) => string> = {
    number: (row) => row.number,
    date: (row) => dateTime(row.occurredAtUtc),
    direction: (row) =>
      row.direction ? (DIRECTION_LABEL[row.direction] ?? row.direction) : t("table.noDirection"),
    mode: (row) => MODE_OPTIONS.find((option) => option.name === row.mode)?.label ?? (row.mode ?? ""),
    type: (row) => TYPE_LABEL[row.type] ?? row.type,
    warehouse: (row) => row.warehouseCode,
    lines: (row) => String(row.lineCount),
    // `null` = có dòng chưa khai giá ⇒ để rỗng trong CSV, KHÔNG ghi 0 (D-37).
    amount: (row) => (row.totalAmount === null ? "" : String(row.totalAmount)),
    status: (row) => STATUS_LABEL[row.status] ?? row.status,
  };

  const columns: DataTableColumn<BillRow>[] = [
    {
      key: COLUMN_KEYS.number,
      header: t("table.columns.number"),
      width: 180,
      cell: (row) => (
        <>
          <Link
            href={`/${business}/inventory/bill/${row.id}`}
            className="font-medium"
            style={{ color: "var(--primary)" }}
          >
            {row.number}
          </Link>
          {row.note ? (
            <div className="text-[11px] truncate max-w-[170px]" style={{ color: "var(--text-muted)" }}>
              {row.note}
            </div>
          ) : null}
        </>
      ),
    },
    {
      key: COLUMN_KEYS.date,
      header: t("table.columns.date"),
      width: 150,
      cell: (row) => (
        <span className="tabular" style={{ color: "var(--text-muted)" }}>
          {dateTime(row.occurredAtUtc)}
        </span>
      ),
    },
    {
      key: COLUMN_KEYS.direction,
      header: t("table.columns.direction"),
      width: 100,
      cell: (row) => <DirectionBadge direction={row.direction} />,
    },
    {
      key: COLUMN_KEYS.mode,
      header: t("table.columns.mode"),
      width: 150,
      cell: (row) => MODE_OPTIONS.find((option) => option.name === row.mode)?.label ?? (row.mode ?? "—"),
    },
    {
      key: COLUMN_KEYS.type,
      header: t("table.columns.type"),
      width: 130,
      cell: (row) => (
        <span style={{ color: "var(--text-muted)" }}>{TYPE_LABEL[row.type] ?? row.type}</span>
      ),
    },
    {
      key: COLUMN_KEYS.warehouse,
      header: t("table.columns.warehouse"),
      width: 150,
      cell: (row) => (
        <span className="text-[13px]" title={row.warehouseName}>
          {row.warehouseCode}
        </span>
      ),
    },
    {
      key: COLUMN_KEYS.lines,
      header: t("table.columns.lines"),
      width: 70,
      numeric: true,
      cell: (row) => row.lineCount,
    },
    {
      key: COLUMN_KEYS.amount,
      header: t("table.columns.amount"),
      width: 130,
      numeric: true,
      cell: (row) => amount(row.totalAmount),
    },
    {
      key: COLUMN_KEYS.status,
      header: t("table.columns.status"),
      width: 120,
      cell: (row) => <StatusBadge status={row.status} />,
    },
    {
      key: COLUMN_KEYS.action,
      header: "",
      width: 60,
      hideable: false,
      cell: (row) => (
        <Link
          href={`/${business}/inventory/bill/${row.id}`}
          className="text-[12px]"
          style={{ color: "var(--primary)" }}
        >
          {t("table.view")}
        </Link>
      ),
    },
  ];

  const exportColumns: ExportButtonColumn<BillRow>[] = [
    { key: COLUMN_KEYS.number, label: t("table.columns.number"), csvValue: csvValue.number },
    { key: COLUMN_KEYS.date, label: t("table.columns.date"), csvValue: csvValue.date },
    { key: COLUMN_KEYS.direction, label: t("table.columns.direction"), csvValue: csvValue.direction },
    { key: COLUMN_KEYS.mode, label: t("table.columns.mode"), csvValue: csvValue.mode },
    { key: COLUMN_KEYS.type, label: t("table.columns.type"), csvValue: csvValue.type },
    { key: COLUMN_KEYS.warehouse, label: t("table.columns.warehouse"), csvValue: csvValue.warehouse },
    { key: COLUMN_KEYS.lines, label: t("table.columns.lines"), csvValue: csvValue.lines },
    { key: COLUMN_KEYS.amount, label: t("table.columns.amount"), csvValue: csvValue.amount },
    { key: COLUMN_KEYS.status, label: t("table.columns.status"), csvValue: csvValue.status },
  ];

  const bulkActions: BulkAction[] = [
    {
      key: "post",
      label: t("bulk.post"),
      tone: "default",
      onSelect: () => void chayBulk("post"),
    },
    {
      key: "cancel",
      label: t("bulk.cancel"),
      tone: "default",
      onSelect: () => void chayBulk("cancel"),
    },
  ];

  const successCount = ketQua?.filter((entry) => entry.ok).length ?? 0;
  const failedCount = ketQua?.filter((entry) => !entry.ok).length ?? 0;

  const bulkResult: BulkActionBarResult | undefined = ketQua
    ? {
        success: successCount,
        skipped: soBoQua,
        failed: failedCount,
        details:
          ketQua.length > 0 || soBoQua > 0 ? (
            <div className="space-y-1 text-[12px]">
              {ketQua.map((entry, index) => (
                <div
                  key={`${entry.number}-${index}`}
                  style={{ color: entry.ok ? "var(--success)" : "var(--danger)" }}
                >
                  {entry.ok ? "✓" : "✗"} {entry.number}: {entry.text}
                  {entry.code ? (
                    <span className="tabular">
                      {" "}
                      — <code>{entry.code}</code>
                    </span>
                  ) : null}
                </div>
              ))}
              {soBoQua > 0 ? (
                <div style={{ color: "var(--text-muted)" }}>
                  • {t("bulk.skipNotDraft", { count: String(soBoQua) })}
                </div>
              ) : null}
            </div>
          ) : undefined,
      }
    : undefined;

  const toolbar = (
    <>
      <ExportButton<BillRow>
        columns={exportColumns}
        rows={rows}
        selectedRows={selectedRows}
        scope={selectedRows.length > 0 ? "selection" : "filtered"}
        screenSlug="phieu-kho"
        labels={exportLabels}
      />
      <Button
        type="button"
        variant="secondary"
        size="sm"
        disabled={rows.length === 0}
        onClick={inPhieu}
      >
        {t("toolbar.print")}
      </Button>
    </>
  );

  const selectionResetKey = [
    filters.status,
    filters.direction,
    filters.mode,
    filters.warehouseId,
    filters.from,
    filters.to,
  ].join("|");

  return (
    <div className="space-y-2">
      <FilterBar
        key={storageReady ? "saved-ready" : "saved-initial"}
        asForm
        action={`/${business}/inventory/bill`}
        method="get"
        onSubmit={applyFilters}
        onReset={() => startTransition(() => router.push(`/${business}/inventory/bill`))}
        appliedCount={appliedCount}
        savedFilters={[]}
        storageKey={storageKey}
        resultText={total === 0 ? rangeText : undefined}
        labels={filterBarLabels}
      >
        {filters.status ? <input type="hidden" name="status" value={filters.status} /> : null}

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.direction")}
          </span>
          <select
            className="ui-input mt-0.5"
            name="direction"
            defaultValue={filters.direction}
            style={{ width: 120, paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          >
            <option value="">{t("filter.all")}</option>
            <option value="In">{t("filter.in")}</option>
            <option value="Out">{t("filter.out")}</option>
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.mode")}
          </span>
          <select
            className="ui-input mt-0.5"
            name="mode"
            defaultValue={filters.mode}
            style={{ width: 190, paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          >
            <option value="">{t("filter.all")}</option>
            {MODE_OPTIONS.map((mode) => (
              <option key={mode.value} value={String(mode.value)}>
                {mode.label}
              </option>
            ))}
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.warehouse")}
          </span>
          <select
            className="ui-input mt-0.5"
            name="warehouseId"
            defaultValue={filters.warehouseId}
            style={{ width: 200, paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          >
            <option value="">{t("filter.all")}</option>
            {warehouses.map((warehouse) => (
              <option key={warehouse.id} value={warehouse.id}>
                {warehouse.code} — {warehouse.name}
              </option>
            ))}
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.from")}
          </span>
          <Input
            className="mt-0.5"
            type="date"
            name="from"
            defaultValue={filters.from}
            style={{ width: 150, paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          />
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.to")}
          </span>
          <Input
            className="mt-0.5"
            type="date"
            name="to"
            defaultValue={filters.to}
            style={{ width: 150, paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          />
        </label>
      </FilterBar>

      <BulkActionBar
        selectedCount={selectedRows.length}
        actions={bulkActions}
        onClear={() => setSelected(new Set())}
        running={dangChay !== null}
        result={bulkResult}
        labels={bulkLabels}
      />

      <DataTable<BillRow>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id}
        labels={dataTableLabels}
        selectable
        selection={selected}
        onSelectionChange={(next) =>
          setSelected(next === "allMatching" ? new Set() : new Set(next))
        }
        selectionResetKey={selectionResetKey}
        columnStorageKey={columnStorageKey}
        columnChooser={{ labels: chooserLabels }}
        toolbar={toolbar}
        loading={isPending}
        error={error ?? undefined}
        onRetry={() => router.refresh()}
        emptyVariant={activeFilter ? "emptyFiltered" : "empty"}
        onClearFilters={() => startTransition(() => router.push(`/${business}/inventory/bill`))}
        emptyAction={
          <Button asChild variant="primary" style={{ paddingInline: "14px" }}>
            <Link href={`/${business}/inventory/bill/new`}>{t("page.create")}</Link>
          </Button>
        }
        caption={t("table.caption")}
      />

      {total > 0 ? (
        <Pagination
          page={page}
          total={total}
          pageSize={pageSize}
          pageSizeOptions={[pageSize]}
          onPageChange={(nextPage) => {
            const target = Math.min(Math.max(1, nextPage), totalPages);
            startTransition(() => router.push(buildHref(filters, target)));
          }}
          labels={paginationLabels}
        />
      ) : null}
    </div>
  );
}
