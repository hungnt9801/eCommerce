"use client";

import { useCallback, useEffect, useRef, useState, type RefObject } from "react";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField, Label } from "@ecommerce/ui/primitives/Label";
import { IconButton } from "@ecommerce/ui/primitives/IconButton";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";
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

/** Nhãn phương thức thanh toán: `value` (hợp đồng dữ liệu) → khoá i18n `common.pos.payment.*`. */
const KHOA_PHUONG_THUC: Record<number, string> = {
  1: "payment.cash",
  2: "payment.bankTransfer",
  3: "payment.card",
  4: "payment.points",
  5: "payment.installment",
  20: "payment.other",
};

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
  const t = useTranslations("common.pos");
  const { oKhach, oChietKhau, oTienMat } = refs;
  const [chuKhach, setChuKhach] = useState("");
  const [khachTim, setKhachTim] = useState<Khach[]>([]);
  const hopKhach = useRef<HTMLElement | null>(null);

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

      capNhat(tab.clientBillId, (t0) => ({
        ...t0,
        payments: [...t0.payments, { method, amount }],
      }));
    },
    [capNhat, tab],
  );

  const suaThanhToan = useCallback(
    (chiSo: number, sua: (p: ThanhToanDraft) => ThanhToanDraft) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t0) => ({
        ...t0,
        payments: t0.payments.map((p, i) => (i === chiSo ? sua(p) : p)),
      }));
    },
    [capNhat, tab],
  );

  const xoaThanhToan = useCallback(
    (chiSo: number) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t0) => ({ ...t0, payments: t0.payments.filter((_, i) => i !== chiSo) }));
    },
    [capNhat, tab],
  );

  const conNo = tong.conNo > 0;
  const dangLuu = tab.trangThai === "saving";
  // BR-13: đã có chiết khấu DÒNG ⇒ khoá ô chiết khấu TỔNG + giải thích (chỉ 1 trong 2).
  const coCkDong = tab.lines.some((d) => d.discountAmount > 0);
  const donVi = t("currency");

  const nhanPhuongThuc = (value: number) => t(KHOA_PHUONG_THUC[value] ?? "payment.other");

  return (
    <>
      <Card ref={hopKhach} className="space-y-2">
        <Label className="block text-[12px] font-medium">
          <span className="mb-1 block">{t("customer.title")}</span>
          <Input
            ref={oKhach}
            className="w-full"
            placeholder={t("customer.placeholder")}
            value={tab.customerName ?? chuKhach}
            onChange={(e) => {
              setChuKhach(e.target.value);
              capNhat(tab.clientBillId, (t0) => ({ ...t0, customerId: null, customerName: null }));
            }}
            onKeyDown={(e) => {
              if (e.key === "Escape") {
                e.preventDefault();
                setKhachTim([]);
              }
            }}
          />
        </Label>

        {khachTim.length > 0 && (
          <Card padding="none" className="max-h-[160px] overflow-auto">
            {khachTim.map((k) => (
              <Button
                key={k.id}
                type="button"
                variant="ghost"
                className="w-full text-left px-2 py-1.5 text-[12px] hover:bg-[var(--surface-row-hover)] border-b border-[var(--border)] last:border-b-0"
                style={{ height: "auto", padding: "6px 8px", justifyContent: "flex-start", whiteSpace: "normal" }}
                onClick={() => {
                  capNhat(tab.clientBillId, (t0) => ({ ...t0, customerId: k.id, customerName: k.name }));
                  setKhachTim([]);
                  setChuKhach("");
                }}
              >
                {k.name}
              </Button>
            ))}
          </Card>
        )}

        <div className="text-[11px] text-[var(--text-muted)]">
          {tab.customerId ? (
            t.rich("customer.chosen", {
              b: (chunks) => <b>{chunks}</b>,
              name: tab.customerName ?? "",
              clear: () => (
                <Button
                  type="button"
                  variant="link"
                  className="underline"
                  onClick={() =>
                    capNhat(tab.clientBillId, (t0) => ({ ...t0, customerId: null, customerName: null }))
                  }
                >
                  {t("customer.clear")}
                </Button>
              ),
            })
          ) : (
            t("customer.walkIn")
          )}
        </div>
      </Card>

      <Card className="space-y-2 text-[12px]">
        <Row nhan={t("totals.goods")} giaTri={`${money(tong.tienHang)} ${donVi}`} />
        <Row nhan={t("totals.vat")} giaTri={`${money(tong.tienVat)} ${donVi}`} />

        <div className="flex items-center justify-between gap-2">
          <Label htmlFor="pos-chiet-khau-tong" className="text-[var(--text-muted)]">
            {t("totals.discount")}
          </Label>
          <Input
            id="pos-chiet-khau-tong"
            ref={oChietKhau}
            className="tabular text-right"
            type="number"
            min={0}
            disabled={coCkDong}
            value={tab.discountAmount}
            onChange={(e) =>
              capNhat(tab.clientBillId, (t0) => ({ ...t0, discountAmount: Number(e.target.value) }))
            }
            style={{ width: 120 }}
          />
        </div>
        {coCkDong && (
          <p className="text-[11px] text-[var(--text-muted)]">{t("discount.lineLocked")}</p>
        )}

        <div className="flex items-center justify-between gap-2">
          <Label htmlFor="pos-diem-tieu" className="text-[var(--text-muted)]">
            {t("totals.points", { rate: TY_LE_DIEM })}
          </Label>
          <Input
            id="pos-diem-tieu"
            className="tabular text-right"
            type="number"
            min={0}
            value={tab.pointsUsed}
            onChange={(e) =>
              capNhat(tab.clientBillId, (t0) => ({ ...t0, pointsUsed: Number(e.target.value) }))
            }
            style={{ width: 120 }}
          />
        </div>

        <div className="border-t border-[var(--border)] pt-2 flex items-center justify-between">
          <b>{t("totals.due")}</b>
          <b className="tabular text-[18px]">{`${money(tong.phaiTra)} ${donVi}`}</b>
        </div>

        <div className="flex items-center justify-between gap-2">
          <Label htmlFor="pos-tien-khach-dua" className="text-[var(--text-muted)]">
            {t("totals.given")}
          </Label>
          <Input
            id="pos-tien-khach-dua"
            className="tabular text-right"
            type="number"
            min={0}
            value={tab.customerGivenAmount}
            onChange={(e) =>
              capNhat(tab.clientBillId, (t0) => ({ ...t0, customerGivenAmount: Number(e.target.value) }))
            }
            style={{ width: 120 }}
          />
        </div>

        <Row nhan={t("totals.paid")} giaTri={`${money(tong.daTra)} ${donVi}`} />
        {tong.tienThua > 0 && <Row nhan={t("totals.change")} giaTri={`${money(tong.tienThua)} ${donVi}`} manh />}
        {conNo && <Row nhan={t("totals.debt")} giaTri={`${money(tong.conNo)} ${donVi}`} manh />}

        {conNo && (
          <FormField label={t("totals.dueDate")}>
            <Input
              className="w-full"
              type="date"
              value={tab.dueDate ?? ""}
              onChange={(e) => capNhat(tab.clientBillId, (t0) => ({ ...t0, dueDate: e.target.value || null }))}
            />
          </FormField>
        )}
      </Card>

      <Card className="space-y-2">
        <div className="text-[12px] font-medium">{t("payment.title", { count: tab.payments.length })}</div>

        {tab.payments.map((p, i) => (
          <div key={i} className="flex items-center gap-1">
            <Select
              value={String(p.method)}
              onValueChange={(value) =>
                suaThanhToan(i, (x) => ({ ...x, method: Number(value) as RetailPaymentMethod }))
              }
            >
              <SelectTrigger
                aria-label={t("payment.method", { n: i + 1 })}
                style={{ width: 130, paddingInline: "10px", borderColor: "var(--border)" }}
              >
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {PAYMENT_OPTIONS.map((o) => (
                  <SelectItem key={o.value} value={String(o.value)}>
                    {o.icon} {nhanPhuongThuc(o.value)}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>

            <Input
              className="tabular text-right"
              aria-label={t("payment.amount", { n: i + 1 })}
              type="number"
              min={0}
              value={p.amount}
              onChange={(e) => suaThanhToan(i, (x) => ({ ...x, amount: Number(e.target.value) }))}
              style={{ width: 110 }}
            />

            <IconButton
              type="button"
              variant="ghost"
              aria-label={t("payment.delete", { n: i + 1 })}
              onClick={() => xoaThanhToan(i)}
              className="text-[var(--danger)]"
              style={{ color: "var(--danger)" }}
            >
              ✕
            </IconButton>
          </div>
        ))}

        <div className="flex flex-wrap gap-1">
          {PAYMENT_OPTIONS.filter((o) => o.value !== 4).map((o) => (
            <Button
              key={o.value}
              type="button"
              variant="secondary"
              size="sm"
              title={t("payment.add", { method: nhanPhuongThuc(o.value) })}
              onClick={() => themThanhToan(o.value, Math.max(0, tong.phaiTra - tong.daTra))}
            >
              {o.icon} {nhanPhuongThuc(o.value)}
            </Button>
          ))}
        </div>

        <Input
          ref={oTienMat}
          className="w-full"
          placeholder={t("payment.cashInput")}
          aria-label={t("payment.cashInput")}
          aria-keyshortcuts="F8"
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
          <Alert tone="danger" role="alert">
            {tab.loi}
          </Alert>
        )}

        <div className="flex gap-2 pt-1">
          <Button
            type="button"
            variant="primary"
            className="flex-1"
            title="F9"
            aria-keyshortcuts="F9 Control+Enter"
            loading={dangLuu}
            disabled={dangLuu}
            onClick={() => onSave(false)}
          >
            {t("save")}
          </Button>
          <Button
            type="button"
            variant="secondary"
            className="flex-1"
            title="F10"
            aria-keyshortcuts="F10 Control+Shift+Enter"
            loading={dangLuu}
            disabled={dangLuu}
            onClick={() => onSave(true)}
          >
            {t("savePrint")}
          </Button>
        </div>

        <div className="text-[10px] text-[var(--text-muted)]">
          {t("idempotency", { key: tab.clientBillId.slice(0, 8) })}
        </div>
      </Card>
    </>
  );
}

function Row({ nhan, giaTri, manh }: { nhan: string; giaTri: string; manh?: boolean }) {
  return (
    <div className="flex items-center justify-between">
      <span className="text-[var(--text-muted)]">{nhan}</span>
      <span className={manh ? "tabular font-semibold" : "tabular"}>{giaTri}</span>
    </div>
  );
}
