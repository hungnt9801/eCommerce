"use client";

import { useCallback } from "react";
import { useTranslations } from "next-intl";
import { Card } from "@ecommerce/ui/primitives/Card";
import { EditableGrid, type EditableGridColumn, type EditableGridLabels } from "@ecommerce/ui/patterns/EditableGrid";
import { Kbd } from "@ecommerce/ui/primitives/Kbd";
import { money } from "@/lib/format";
import type { DongDraft, TabHoaDon } from "@/lib/pos";

/** Bảng giỏ (`EditableGrid`) + 3 ô SL/Đơn giá/CK + dải gợi ý phím — giữ `tr[data-pos-dong]`. */
export function CartPanel({
  tab,
  capNhat,
}: {
  tab: TabHoaDon;
  capNhat: (id: string, sua: (t: TabHoaDon) => TabHoaDon) => void;
}) {
  const t = useTranslations("common.pos");
  // Nhãn khung lưới dùng bộ khoá riêng `common.pos.cart.grid.*`.
  const tg = useTranslations("common.pos.cart.grid");

  const suaDong = useCallback(
    (sku: string, sua: (d: DongDraft) => DongDraft) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t0) => ({
        ...t0,
        lines: t0.lines.map((d) => (d.sku === sku ? sua(d) : d)),
      }));
    },
    [capNhat, tab],
  );

  const xoaDong = useCallback(
    (sku: string) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t0) => ({ ...t0, lines: t0.lines.filter((d) => d.sku !== sku) }));
    },
    [capNhat, tab],
  );

  // `EditableGrid` phát **chuỗi thô**; rỗng ⇒ 0 (giữ hành vi cũ).
  const suaCot = useCallback(
    (rowKey: string, col: string, raw: string) => {
      const so = Number(raw);
      if (Number.isNaN(so)) return;

      if (col === "quantity") suaDong(rowKey, (d) => ({ ...d, quantity: so }));
      else if (col === "unitPrice") suaDong(rowKey, (d) => ({ ...d, unitPrice: so }));
      else if (col === "discountAmount") suaDong(rowKey, (d) => ({ ...d, discountAmount: so }));
    },
    [suaDong],
  );

  // BR-13: đã có chiết khấu TỔNG ⇒ khoá ô CK dòng (chỉ 1 trong 2).
  const coCkBill = tab.discountAmount > 0;

  const gridLabels: EditableGridLabels = {
    caption: tg("caption"),
    rowNumber: tg("rowNumber"),
    actions: tg("actions"),
    addRow: tg("addRow"),
    deleteRow: (rowNumber) => tg("deleteRow", { row: rowNumber }),
    cell: (columnLabel, rowLabel) => tg("cell", { column: columnLabel, row: rowLabel }),
    cellInvalid: tg("cellInvalid"),
    totalRow: tg("totalRow"),
    minRowsHint: (minRows) => tg("minRowsHint", { min: minRows }),
    loading: tg("loading"),
    error: tg("error"),
    retry: tg("retry"),
  };

  const columns: EditableGridColumn<DongDraft>[] = [
    {
      key: "product",
      header: t("cart.product"),
      type: "custom",
      renderCell: (d) => (
        <span className="flex flex-col">
          <span className="font-medium">{d.productName ?? d.sku}</span>
          <span className="text-[10px] text-[var(--text-muted)]">
            <code>{d.sku}</code>
          </span>
        </span>
      ),
    },
    { key: "quantity", header: t("cart.quantity"), type: "quantity", width: 80 },
    { key: "unitPrice", header: t("cart.unitPrice"), type: "money", width: 110 },
    { key: "discountAmount", header: t("cart.lineDiscount"), type: "money", width: 90, readOnly: coCkBill },
    {
      key: "amount",
      header: t("cart.amount"),
      type: "custom",
      numeric: true,
      readOnly: true,
      formatCell: (_value, d) => money(d.quantity * d.unitPrice - d.discountAmount),
    },
  ];

  const tongTien = tab.lines.reduce((s, d) => s + d.quantity * d.unitPrice - d.discountAmount, 0);

  return (
    <>
      {tab.lines.length === 0 && (
        <p className="px-3 py-6 text-center text-[12px] text-[var(--text-muted-strong)]">{t("cart.empty")}</p>
      )}

      {coCkBill && (
        <p className="px-3 pb-2 text-[11px] text-[var(--text-muted-strong)]">{t("discount.billLocked")}</p>
      )}

      <EditableGrid<DongDraft>
        rows={tab.lines}
        columns={columns}
        labels={gridLabels}
        lineKey={(d) => d.sku}
        rowLabel={(d) => d.productName ?? d.sku}
        enterCreatesRow={false}
        minRows={0}
        showRowNumber={false}
        totals={{ amount: money(tongTien) }}
        onChange={suaCot}
        onDeleteRow={xoaDong}
        rowProps={(d) => ({ "data-pos-dong": d.sku })}
      />

      <Card padding="none" className="p-3! shadow-none! text-[11px] text-[var(--text-muted)]">
        {t.rich("shortcuts.hint", { b: (chunks) => <Kbd>{chunks}</Kbd> })}
      </Card>
    </>
  );
}
