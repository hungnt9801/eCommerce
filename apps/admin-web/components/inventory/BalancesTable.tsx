"use client";

import { useTranslations } from "next-intl";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

import { amount, qty } from "@/lib/format";
import type { Balance, BillLine } from "@/lib/stock";
import { StockBadge } from "./Badges";

/**
 * Bảng **tồn kho 9 chiều** (Nhanh: cột tồn của màn kho). Dùng ở màn `/{business}/product/inventory`
 * và ở phần "Tồn hiện tại" của chi tiết phiếu.
 *
 * 🔒 **Mọi số lấy từ API** — kể cả `InWarehouse`/`Available`; component này **không** tính lại công thức
 * `D-27`. Nếu UI tự tính, hai nơi có thể lệch nhau và không biết tin nơi nào.
 * 📌 4 chiều `Đang chuyển`/`Đặt trước`/`Chờ nhập`/`BH giữ` **chưa có nghiệp vụ sinh** (thuộc WP-05/POS) ⇒
 * luôn 0; màn hình ghi rõ điều đó thay vì để người dùng tin là "đã theo dõi".
 *
 * 📌 `WP-47`/`U47-3` (`docs/ui/07-shell-thi-diem.md` §3.9): thân bảng là **wrapper mỏng trên `DataTable`**.
 *    **API giữ nguyên** (`rows`/`showWarehouse`/`emptyText`) để `product/inventory` dùng lại; **13/12 cột**
 *    và `title` tooltip của từng cột giữ nguyên (`title` gắn trên `<span>` của header vì `DataTableColumn`
 *    không có trường `title`).
 */
export function BalancesTable({
  rows,
  showWarehouse = true,
  emptyText,
}: {
  rows: Balance[];
  showWarehouse?: boolean;
  emptyText?: string;
}) {
  const t = useTranslations("common.stockBalances");
  const empty = emptyText ?? t("empty");

  const columns: DataTableColumn<Balance>[] = [];

  if (showWarehouse) {
    columns.push({
      key: "warehouse",
      header: t("columns.warehouse"),
      width: 160,
      cell: (row) => (
        <div className="text-[13px]" style={{ color: "var(--text-muted)" }}>
          <div className="font-medium" style={{ color: "var(--text)" }}>
            {row.warehouseCode || "—"}
          </div>
          <div className="text-[11px]">{row.warehouseName}</div>
        </div>
      ),
    });
  }

  columns.push(
    {
      key: "sku",
      header: t("columns.sku"),
      width: 180,
      cell: (row) => <span className="font-medium">{row.sku}</span>,
    },
    {
      key: "stock",
      header: t("columns.onReservedAvailable"),
      width: 130,
      cell: (row) => (
        <StockBadge onHand={row.onHand} reserved={row.reserved} available={row.available} />
      ),
    },
    {
      key: "inWarehouse",
      header: <span title={t("titles.inWarehouse")}>{t("columns.inWarehouse")}</span>,
      numeric: true,
      width: 90,
      cell: (row) => qty(row.inWarehouse),
    },
    {
      key: "transferring",
      header: <span title={t("titles.transferring")}>{t("columns.transferring")}</span>,
      numeric: true,
      width: 90,
      cell: (row) => qty(row.transferring),
    },
    {
      key: "shipping",
      header: <span title={t("titles.shipping")}>{t("columns.shipping")}</span>,
      numeric: true,
      width: 90,
      cell: (row) => qty(row.shipping),
    },
    {
      key: "holding",
      header: <span title={t("titles.holding")}>{t("columns.holding")}</span>,
      numeric: true,
      width: 90,
      cell: (row) => qty(row.holding),
    },
    {
      key: "damaged",
      header: <span title={t("titles.damaged")}>{t("columns.damaged")}</span>,
      numeric: true,
      width: 80,
      cell: (row) => qty(row.damaged),
    },
    {
      key: "warranty",
      header: <span title={t("titles.warranty")}>{t("columns.warranty")}</span>,
      numeric: true,
      width: 80,
      cell: (row) => qty(row.warranty),
    },
    {
      key: "warrantyHolding",
      header: <span title={t("titles.warrantyHolding")}>{t("columns.warrantyHolding")}</span>,
      numeric: true,
      width: 90,
      cell: (row) => qty(row.warrantyHolding),
    },
    {
      key: "preOrder",
      header: <span title={t("titles.preOrder")}>{t("columns.preOrder")}</span>,
      numeric: true,
      width: 90,
      cell: (row) => qty(row.preOrder),
    },
    {
      key: "waitingInbound",
      header: <span title={t("titles.waitingInbound")}>{t("columns.waitingInbound")}</span>,
      numeric: true,
      width: 90,
      cell: (row) => qty(row.waitingInbound),
    },
    {
      key: "available",
      header: <span title={t("titles.available")}>{t("columns.available")}</span>,
      numeric: true,
      width: 110,
      cell: (row) => (
        <span
          className="font-semibold"
          style={{ color: row.available < 0 ? "var(--danger)" : "var(--success)" }}
        >
          {qty(row.available)}
        </span>
      ),
    },
  );

  const labels: DataTableLabels = {
    caption: t("caption"),
    loading: t("loading"),
    empty,
    emptyFiltered: t("emptyFiltered"),
    error: t("error"),
    retry: t("retry"),
    selectRow: (rowName) => t("selectRow", { rowName }),
    selectAllPage: t("selectAllPage"),
    selectAllMatching: (count) => t("selectAllMatching", { count: String(count) }),
    clearSelection: t("clearSelection"),
    sortAsc: (column) => t("sortAsc", { column }),
    sortDesc: (column) => t("sortDesc", { column }),
    sortNone: (column) => t("sortNone", { column }),
    groupCount: (count) => t("groupCount", { count: String(count) }),
    totalRow: t("totalRow"),
    clearFilters: t("clearFilters"),
  };

  return (
    <DataTable<Balance>
      rows={rows}
      columns={columns}
      rowKey={(row) => `${row.warehouseId}-${row.sku}`}
      labels={labels}
      caption={t("caption")}
    />
  );
}

/** Tồn của một SKU tại kho phiếu — chỉ 3 số "Tồn / Giữ / Bán" (API tính, UI không tính lại). */
export type BillLineStock = Pick<Balance, "onHand" | "reserved" | "available">;

/**
 * **Bảng dòng hàng của phiếu kho** (màn chi tiết `/{business}/inventory/bill/[id]`).
 *
 * 📌 Tách ở đây (cùng tệp với `BalancesTable`) vì `[id]/page.tsx` là **server component**: `DataTable`
 *    cần callback `cell` nên phải dựng ở biên client; các prop của component này đều **serializable**
 *    (`lines`, `stock` là dữ liệu thuần). Bảng **7 cột** giữ đúng tên cột/thứ tự/bố cục của bảng cũ.
 */
export function BillLinesTable({
  warehouseId,
  lines,
  stock,
}: {
  warehouseId: string;
  lines: BillLine[];
  /** Khoá `${warehouseId}|${sku}` → tồn; plain object để qua được biên server → client. */
  stock: Record<string, BillLineStock>;
}) {
  const t = useTranslations("common.inventoryBillDetail");

  const columns: DataTableColumn<BillLine>[] = [
    {
      key: "sku",
      header: t("lines.columns.sku"),
      width: 180,
      cell: (row) => <span className="font-medium">{row.sku}</span>,
    },
    {
      key: "quantity",
      header: t("lines.columns.quantity"),
      numeric: true,
      width: 110,
      cell: (row) => qty(row.quantity),
    },
    {
      key: "unitPrice",
      header: t("lines.columns.unitPrice"),
      numeric: true,
      width: 120,
      cell: (row) => amount(row.unitPrice),
    },
    {
      key: "vat",
      header: t("lines.columns.vat"),
      numeric: true,
      width: 90,
      cell: (row) => (row.vatPercent === null ? "—" : qty(row.vatPercent)),
    },
    {
      key: "amount",
      header: t("lines.columns.amount"),
      numeric: true,
      width: 120,
      cell: (row) => <span className="font-medium">{amount(row.amount)}</span>,
    },
    {
      key: "serial",
      header: t("lines.columns.serial"),
      width: 200,
      cell: (row) => (
        <span className="text-[12px]" style={{ color: "var(--text-muted)" }}>
          {row.imeiSerials ?? "—"}
        </span>
      ),
    },
    {
      key: "stock",
      header: t("lines.columns.stock"),
      width: 140,
      cell: (row) => {
        const ton = stock[`${warehouseId}|${row.sku}`];
        return ton ? (
          <StockBadge onHand={ton.onHand} reserved={ton.reserved} available={ton.available} />
        ) : (
          <span className="text-[12px]" style={{ color: "var(--text-muted)" }}>
            {t("lines.noStock")}
          </span>
        );
      },
    },
  ];

  const labels: DataTableLabels = {
    caption: t("lines.caption"),
    loading: t("table.loading"),
    empty: t("lines.empty"),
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

  return (
    <DataTable<BillLine>
      rows={lines}
      columns={columns}
      rowKey={(row) => row.id}
      labels={labels}
      caption={t("lines.caption")}
    />
  );
}
