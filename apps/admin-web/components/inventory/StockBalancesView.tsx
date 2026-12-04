"use client";

import { useTransition } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { FilterBar, type FilterBarLabels } from "@ecommerce/ui/patterns/FilterBar";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

import { int } from "@/lib/format";
import type { Balance } from "@/lib/stock";
import { BalancesTable } from "./BalancesTable";

export type WarehouseOption = { id: string; code: string; name: string };

/**
 * Thân màn **Tồn kho 9 chiều** (`/{business}/product/inventory`) — `WP-47`/`U47-3`
 * (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 5, BR-11/BR-12/BR-15/BR-20):
 * `FilterBar` + `DataTable` (balances, qua `BalancesTable` — **không** viết lại bảng) + `Pagination`.
 *
 * 🔒 D5/D6: giữ nguyên tham số `sku, warehouseId, page`, `tbody tr` lọc theo text và **mọi** lời
 *    gọi API; chỉ đổi lớp trình bày. Thêm `data-testid="stock-balances"` (thêm, không thay selector cũ).
 * 🔒 `BalancesTable` là wrapper `DataTable` đã có (`U47-3` Batch C) — dùng lại nguyên API.
 */
export function StockBalancesView({
  business,
  rows,
  warehouses,
  sku,
  warehouseId,
  page,
  pageSize,
  total,
  error,
}: {
  business: string;
  rows: Balance[];
  warehouses: WarehouseOption[];
  sku: string;
  warehouseId: string;
  page: number;
  pageSize: number;
  total: number;
  /** Mã lỗi `HTTP · eCommerce:…` do server giải; `null` khi tải được. */
  error: string | null;
}) {
  const t = useTranslations("common.stockBalancesView");
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  const filtered = Boolean(sku || warehouseId);
  const totalPages = Math.max(1, Math.ceil(total / Math.max(1, pageSize)));

  const buildHref = (nextPage: number): string => {
    const q = new URLSearchParams();
    if (sku) q.set("sku", sku);
    if (warehouseId) q.set("warehouseId", warehouseId);
    if (nextPage > 1) q.set("page", String(nextPage));
    const query = q.toString();
    return `/${business}/product/inventory${query ? `?${query}` : ""}`;
  };

  const readString = (value: unknown): string => (typeof value === "string" ? value : "");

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

  return (
    <div className="space-y-2">
      <FilterBar
        asForm
        action={`/${business}/product/inventory`}
        method="get"
        onSubmit={(values) => {
          const q = new URLSearchParams();
          const nextSku = readString(values.sku).trim();
          const nextWarehouseId = readString(values.warehouseId);
          if (nextSku) q.set("sku", nextSku);
          if (nextWarehouseId) q.set("warehouseId", nextWarehouseId);
          const query = q.toString();
          startTransition(() => router.push(`/${business}/product/inventory${query ? `?${query}` : ""}`));
        }}
        onReset={() => startTransition(() => router.push(`/${business}/product/inventory`))}
        appliedCount={[sku, warehouseId].filter(Boolean).length}
        storageKey={`nh:filters:v2:${business}:stock-balances`}
        resultText={t("result", { count: int(total) })}
        labels={filterBarLabels}
      >
        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.sku")}
          </span>
          <Input
            className="mt-0.5"
            name="sku"
            defaultValue={sku}
            placeholder={t("filter.skuPlaceholder")}
            style={{ width: 260, paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          />
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("filter.warehouse")}
          </span>
          <select
            className="ui-input mt-0.5"
            name="warehouseId"
            defaultValue={warehouseId}
            style={{ width: 220, paddingInline: "10px", borderColor: "var(--border)", display: "inline-block", borderRadius: "var(--radius)" }}
          >
            <option value="">{t("filter.all")}</option>
            {warehouses.map((kho) => (
              <option key={kho.id} value={kho.id}>
                {kho.code} — {kho.name}
              </option>
            ))}
          </select>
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
          {isPending ? (
            <p role="status" className="text-[12px]" style={{ color: "var(--text-muted)" }}>
              {t("loading")}
            </p>
          ) : null}

          <div data-testid="stock-balances" aria-busy={isPending || undefined}>
            <BalancesTable
              rows={rows}
              emptyText={filtered ? t("empty.filtered") : t("empty.none")}
            />
          </div>

          {total > pageSize ? (
            <Pagination
              page={page}
              total={total}
              pageSize={pageSize}
              pageSizeOptions={[pageSize]}
              onPageChange={(nextPage) => {
                const target = Math.min(Math.max(1, nextPage), totalPages);
                startTransition(() => router.push(buildHref(target)));
              }}
              labels={paginationLabels}
            />
          ) : null}
        </>
      )}
    </div>
  );
}
