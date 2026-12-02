"use client";

import { useCallback, useEffect, useRef, useState, type RefObject } from "react";
import { money } from "@/lib/format";
import {
  PAYMENT_OPTIONS,
  TY_LE_DIEM,
  type RetailPaymentMethod,
  type TabHoaDon,
  type ThanhToanDraft,
  type TongTamTinh,
} from "@/lib/pos";

type Khach = { id: string; name: string };

/** Khối khách + tổng tiền + thanh toán + Lưu/Lưu+in; `Row` cục bộ ở lại tệp này. */
export function PaymentPanel({
  tab,
  tong,
  capNhat,
  refs,
  onSave,
}: {
  tab: TabHoaDon;
  tong: TongTamTinh;
  capNhat: (id: string, sua: (t: TabHoaDon) => TabHoaDon) => void;
  refs: {
    oKhach: RefObject<HTMLInputElement | null>;
    oChietKhau: RefObject<HTMLInputElement | null>;
    oTienMat: RefObject<HTMLInputElement | null>;
  };
  onSave: (inAn: boolean) => void;
}) {
  const { oKhach, oChietKhau, oTienMat } = refs;
  const [chuKhach, setChuKhach] = useState("");
  const [khachTim, setKhachTim] = useState<Khach[]>([]);
  const hopKhach = useRef<HTMLDivElement | null>(null);

  // ── Khách hàng (bắt buộc khi ghi nợ) ───────────────────────────────────────────────────────────
  useEffect(() => {
    const tu = chuKhach.trim();

    if (tu.length < 2) {
      setKhachTim([]);
      return;
    }

    const hen = setTimeout(async () => {
      try {
        const res = await fetch(
          `/api/proxy/app/customer/danh-sach-phan-trang?keyword=${encodeURIComponent(tu)}&maxResultCount=6`,
        );

        if (!res.ok) {
          setKhachTim([]);
          return;
        }

        const body = (await res.json()) as { items?: Array<{ id?: string; name?: string }> | null };

        setKhachTim(
          (body.items ?? [])
            .filter((x): x is { id: string; name?: string } => typeof x.id === "string")
            .map((x) => ({ id: x.id, name: x.name ?? x.id.slice(0, 8) })),
        );
      } catch {
        setKhachTim([]);
      }
    }, 300);

    return () => clearTimeout(hen);
  }, [chuKhach]);

  // Bấm ra ngoài khối khách thì đóng danh sách gợi ý.
  useEffect(() => {
    function xuLy(e: MouseEvent) {
      if (hopKhach.current && !hopKhach.current.contains(e.target as Node)) {
        setKhachTim([]);
      }
    }

    document.addEventListener("mousedown", xuLy);
    return () => document.removeEventListener("mousedown", xuLy);
  }, []);

  // ── Thanh toán ────────────────────────────────────────────────────────────────────────────────
  const themThanhToan = useCallback(
    (method: RetailPaymentMethod, amount: number) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t) => ({
        ...t,
        payments: [...t.payments, { method, amount }],
      }));
    },
    [capNhat, tab],
  );

  const suaThanhToan = useCallback(
    (chiSo: number, sua: (p: ThanhToanDraft) => ThanhToanDraft) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t) => ({
        ...t,
        payments: t.payments.map((p, i) => (i === chiSo ? sua(p) : p)),
      }));
    },
    [capNhat, tab],
  );

  const xoaThanhToan = useCallback(
    (chiSo: number) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t) => ({ ...t, payments: t.payments.filter((_, i) => i !== chiSo) }));
    },
    [capNhat, tab],
  );

  const conNo = tong.conNo > 0;

  return (
    <>
      <div ref={hopKhach} className="nh-card p-3 space-y-2">
        <div className="text-[12px] font-medium">Khách hàng (F4)</div>
        <input
          ref={oKhach}
          className="nh-input w-full"
          placeholder="Tên / SĐT / email…"
          value={tab.customerName ?? chuKhach}
          onChange={(e) => {
            setChuKhach(e.target.value);
            capNhat(tab.clientBillId, (t) => ({ ...t, customerId: null, customerName: null }));
          }}
        />

        {khachTim.length > 0 && (
          <div className="nh-card max-h-[160px] overflow-auto">
            {khachTim.map((k) => (
              <button
                key={k.id}
                type="button"
                className="w-full text-left px-2 py-1.5 text-[12px] hover:bg-[#f8fafc] border-b last:border-b-0"
                style={{ borderColor: "var(--border)" }}
                onClick={() => {
                  capNhat(tab.clientBillId, (t) => ({ ...t, customerId: k.id, customerName: k.name }));
                  setKhachTim([]);
                  setChuKhach("");
                }}
              >
                {k.name}
              </button>
            ))}
          </div>
        )}

        <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
          {tab.customerId ? (
            <>
              Đã chọn: <b>{tab.customerName}</b>{" "}
              <button
                type="button"
                className="underline"
                onClick={() => capNhat(tab.clientBillId, (t) => ({ ...t, customerId: null, customerName: null }))}
              >
                bỏ
              </button>
            </>
          ) : (
            "Khách vãng lai (bắt buộc chọn khách nếu ghi nợ)."
          )}
        </div>
      </div>

      <div className="nh-card p-3 space-y-2 text-[12px]">
        <Row nhan="Tiền hàng" giaTri={`${money(tong.tienHang)} đ`} />
        <Row nhan="VAT" giaTri={`${money(tong.tienVat)} đ`} />

        <div className="flex items-center justify-between gap-2">
          <span style={{ color: "var(--text-muted)" }}>Chiết khấu tổng (F6)</span>
          <input
            ref={oChietKhau}
            className="nh-input tabular text-right"
            type="number"
            min={0}
            value={tab.discountAmount}
            onChange={(e) => capNhat(tab.clientBillId, (t) => ({ ...t, discountAmount: Number(e.target.value) }))}
            style={{ width: 120 }}
          />
        </div>

        <div className="flex items-center justify-between gap-2">
          <span style={{ color: "var(--text-muted)" }}>Điểm tiêu ({TY_LE_DIEM}đ/điểm)</span>
          <input
            className="nh-input tabular text-right"
            type="number"
            min={0}
            value={tab.pointsUsed}
            onChange={(e) => capNhat(tab.clientBillId, (t) => ({ ...t, pointsUsed: Number(e.target.value) }))}
            style={{ width: 120 }}
          />
        </div>

        <div className="border-t pt-2 flex items-center justify-between" style={{ borderColor: "var(--border)" }}>
          <b>Phải trả</b>
          <b className="tabular text-[18px]">{money(tong.phaiTra)} đ</b>
        </div>

        <div className="flex items-center justify-between gap-2">
          <span style={{ color: "var(--text-muted)" }}>Tiền khách đưa</span>
          <input
            className="nh-input tabular text-right"
            type="number"
            min={0}
            value={tab.customerGivenAmount}
            onChange={(e) =>
              capNhat(tab.clientBillId, (t) => ({ ...t, customerGivenAmount: Number(e.target.value) }))
            }
            style={{ width: 120 }}
          />
        </div>

        <Row nhan="Đã thu" giaTri={`${money(tong.daTra)} đ`} />
        {tong.tienThua > 0 && <Row nhan="Tiền thối" giaTri={`${money(tong.tienThua)} đ`} manh />}
        {conNo && <Row nhan="Còn nợ" giaTri={`${money(tong.conNo)} đ`} manh />}

        {conNo && (
          <label className="block">
            <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
              Hạn thanh toán (bắt buộc khi ghi nợ)
            </div>
            <input
              className="nh-input w-full"
              type="date"
              value={tab.dueDate ?? ""}
              onChange={(e) => capNhat(tab.clientBillId, (t) => ({ ...t, dueDate: e.target.value || null }))}
            />
          </label>
        )}
      </div>

      <div className="nh-card p-3 space-y-2">
        <div className="text-[12px] font-medium">Thanh toán ({tab.payments.length} phương thức)</div>

        {tab.payments.map((p, i) => (
          <div key={i} className="flex items-center gap-1">
            <select
              className="nh-input"
              value={p.method}
              onChange={(e) =>
                suaThanhToan(i, (x) => ({ ...x, method: Number(e.target.value) as RetailPaymentMethod }))
              }
              style={{ width: 130 }}
            >
              {PAYMENT_OPTIONS.map((o) => (
                <option key={o.value} value={o.value}>
                  {o.icon} {o.label}
                </option>
              ))}
            </select>

            <input
              className="nh-input tabular text-right"
              type="number"
              min={0}
              value={p.amount}
              onChange={(e) => suaThanhToan(i, (x) => ({ ...x, amount: Number(e.target.value) }))}
              style={{ width: 110 }}
            />

            <button type="button" onClick={() => xoaThanhToan(i)} style={{ color: "var(--danger)" }}>
              ✕
            </button>
          </div>
        ))}

        <div className="flex flex-wrap gap-1">
          {PAYMENT_OPTIONS.filter((o) => o.value !== 4).map((o) => (
            <button
              key={o.value}
              type="button"
              className="nh-btn"
              onClick={() => themThanhToan(o.value, Math.max(0, tong.phaiTra - tong.daTra))}
              title={`Thêm ${o.label} với số còn lại`}
            >
              {o.icon} {o.label}
            </button>
          ))}
        </div>

        <input
          ref={oTienMat}
          className="nh-input w-full"
          placeholder="F8: số tiền mặt khách đưa (Enter = thêm)"
          type="number"
          min={0}
          onKeyDown={(e) => {
            if (e.key === "Enter") {
              e.preventDefault();
              themThanhToan(1, Number((e.target as HTMLInputElement).value));
              (e.target as HTMLInputElement).value = "";
            }
          }}
        />

        {tab.loi && (
          <div className="text-[11px]" style={{ color: "var(--danger)" }}>
            {tab.loi}
          </div>
        )}

        <div className="flex gap-2 pt-1">
          <button type="button" className="nh-btn flex-1" onClick={() => void onSave(false)} title="F9">
            Lưu (F9)
          </button>
          <button type="button" className="nh-btn flex-1" onClick={() => void onSave(true)} title="F10">
            Lưu + in (F10)
          </button>
        </div>

        <div className="text-[10px]" style={{ color: "var(--text-muted)" }}>
          Khoá chống trùng: <code>{tab.clientBillId.slice(0, 8)}…</code>
        </div>
      </div>
    </>
  );
}

function Row({ nhan, giaTri, manh }: { nhan: string; giaTri: string; manh?: boolean }) {
  return (
    <div className="flex items-center justify-between">
      <span style={{ color: "var(--text-muted)" }}>{nhan}</span>
      <span className="tabular" style={{ fontWeight: manh ? 600 : 400 }}>
        {giaTri}
      </span>
    </div>
  );
}
