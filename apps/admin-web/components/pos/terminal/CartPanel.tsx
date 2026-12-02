"use client";

import { useCallback } from "react";
import { money } from "@/lib/format";
import type { DongDraft, TabHoaDon } from "@/lib/pos";

/** Bảng giỏ + 3 ô SL/Đơn giá/CK + dải gợi ý phím — giữ `tr[data-pos-dong]`. */
export function CartPanel({
  tab,
  capNhat,
}: {
  tab: TabHoaDon;
  capNhat: (id: string, sua: (t: TabHoaDon) => TabHoaDon) => void;
}) {
  const suaDong = useCallback(
    (sku: string, sua: (d: DongDraft) => DongDraft) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t) => ({
        ...t,
        lines: t.lines.map((d) => (d.sku === sku ? sua(d) : d)),
      }));
    },
    [capNhat, tab],
  );

  const xoaDong = useCallback(
    (sku: string) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t) => ({ ...t, lines: t.lines.filter((d) => d.sku !== sku) }));
    },
    [capNhat, tab],
  );

  return (
    <>
      <div className="nh-card overflow-x-auto">
        <table className="w-full text-[12px]">
          <thead>
            <tr style={{ color: "var(--text-muted)" }}>
              <th className="text-left px-3 py-2 font-medium">Sản phẩm</th>
              <th className="text-right px-2 py-2 font-medium" style={{ width: 90 }}>
                SL
              </th>
              <th className="text-right px-2 py-2 font-medium">Đơn giá</th>
              <th className="text-right px-2 py-2 font-medium">CK dòng</th>
              <th className="text-right px-2 py-2 font-medium">Thành tiền</th>
              <th className="px-2 py-2" />
            </tr>
          </thead>
          <tbody>
            {tab.lines.length === 0 && (
              <tr>
                <td colSpan={6} className="px-3 py-6 text-center" style={{ color: "var(--text-muted)" }}>
                  Chưa có món nào — quét mã vạch hoặc gõ tên sản phẩm.
                </td>
              </tr>
            )}

            {tab.lines.map((d) => (
              <tr
                key={d.sku}
                data-pos-dong={d.sku}
                className="border-t"
                style={{ borderColor: "var(--border)" }}
              >
                <td className="px-3 py-2">
                  <div className="font-medium">{d.productName ?? d.sku}</div>
                  <div className="text-[10px]" style={{ color: "var(--text-muted)" }}>
                    <code>{d.sku}</code>
                  </div>
                </td>
                <td className="px-2 py-2 text-right">
                  <input
                    className="nh-input tabular text-right"
                    type="number"
                    min={0.001}
                    step="0.001"
                    value={d.quantity}
                    onChange={(e) => suaDong(d.sku, (x) => ({ ...x, quantity: Number(e.target.value) }))}
                    style={{ width: 80 }}
                  />
                </td>
                <td className="px-2 py-2 text-right">
                  <input
                    className="nh-input tabular text-right"
                    type="number"
                    min={0}
                    value={d.unitPrice}
                    onChange={(e) => suaDong(d.sku, (x) => ({ ...x, unitPrice: Number(e.target.value) }))}
                    style={{ width: 110 }}
                  />
                </td>
                <td className="px-2 py-2 text-right">
                  <input
                    className="nh-input tabular text-right"
                    type="number"
                    min={0}
                    value={d.discountAmount}
                    onChange={(e) =>
                      suaDong(d.sku, (x) => ({ ...x, discountAmount: Number(e.target.value) }))
                    }
                    style={{ width: 90 }}
                  />
                </td>
                <td className="px-2 py-2 text-right tabular font-medium">
                  {money(d.quantity * d.unitPrice - d.discountAmount)}
                </td>
                <td className="px-2 py-2 text-right">
                  <button
                    type="button"
                    aria-label={`Xoá ${d.sku}`}
                    onClick={() => xoaDong(d.sku)}
                    style={{ color: "var(--danger)" }}
                  >
                    ✕
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="nh-card p-3 text-[11px]" style={{ color: "var(--text-muted)" }}>
        <b>F1</b> hoá đơn mới · <b>F3</b> tìm SP · <b>F4</b> khách hàng · <b>F6</b> chiết khấu tổng ·{' '}
        <b>F8</b> tiền mặt · <b>F9</b> lưu · <b>F10</b> lưu + in. Quét 2 lần = SL 2.
      </div>
    </>
  );
}
