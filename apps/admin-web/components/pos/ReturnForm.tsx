"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { EditableGrid, type EditableGridColumn, type EditableGridLabels } from "@ecommerce/ui/patterns/EditableGrid";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";
import { docLoiApi } from "@/lib/api-error";
import { money, qty } from "@/lib/format";
import {
  PAYMENT_OPTIONS,
  type RetailBillDto,
  type RetailPaymentMethod,
  type RetailReturnDto,
} from "@/lib/pos";

type DongTra = { sku: string; quantity: number; toiDa: number; donGia: number };

/** Dòng hiển thị cho `EditableGrid`: ghép dòng hoá đơn gốc + số lượng đang trả. */
type DongTraHienThi = {
  sku: string;
  productName: string | null;
  purchased: number;
  returned: number;
  returnable: number;
  quantity: number;
  unitPrice: number;
};

/** `value` (hợp đồng dữ liệu) → khoá i18n `common.pos.payment.*`. */
const KHOA_PHUONG_THUC: Record<number, string> = {
  1: "payment.cash",
  2: "payment.bankTransfer",
  3: "payment.card",
  4: "payment.points",
  5: "payment.installment",
  20: "payment.other",
};

/** Tên enum trả về của DTO → số hợp đồng (`RetailPaymentMethod`). */
function soPhuongThuc(ten: string | null | undefined): number {
  switch (ten) {
    case "Cash":
      return 1;
    case "BankTransfer":
      return 2;
    case "Card":
      return 3;
    case "Points":
      return 4;
    case "Installment":
      return 5;
    default:
      return 20;
  }
}

/**
 * **Màn #14 — Trả hàng** (`04 §5` màn #14 · `nhanh-pos-module-map.md` §5.4).
 *
 * 🚨 **LUẬT TIỀN ĐƯỢC SERVER QUYẾT ĐỊNH** (`RetailReturn.TinhTien`): `hàng trả − phí` ⇒ **trừ công nợ trước**
 * ⇒ còn lại mới hoàn tiền. UI **hiện** ước tính để thu ngân nói trước với khách, nhưng số **lưu** là số
 * server trả về — hai bên lệch thì hiện số server (và nêu rõ ở dòng Kết quả).
 *
 * 📌 **P0 chỉ trả TỪ HOÁ ĐƠN** (`D-42`): trả không hoá đơn không đảo được công nợ (không biết trả cho hoá đơn
 * nào) ⇒ ghi ở `handover-n7` §5.
 *
 * 🔒 D6: endpoint/query/`maxResultCount=20`, payload, công thức ước tính, clamp `toiDa`, `router.refresh()`
 *    giữ nguyên; chỉ đổi lớp trình bày + i18n (`common.pos.*`).
 */
export function ReturnForm({ business }: { business: string }) {
  const router = useRouter();
  const t = useTranslations("common.pos");
  const tg = useTranslations("common.pos.cart.grid");

  const [tuKhoa, setTuKhoa] = useState("");
  const [dsHoaDon, setDsHoaDon] = useState<RetailBillDto[]>([]);
  const [chonId, setChonId] = useState("");
  const [hoaDon, setHoaDon] = useState<RetailBillDto | null>(null);
  const [dongTra, setDongTra] = useState<DongTra[]>([]);
  const [phi, setPhi] = useState(0);
  const [phuongThuc, setPhuongThuc] = useState<RetailPaymentMethod>(1);
  const [ghiChu, setGhiChu] = useState("");
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [khongThay, setKhongThay] = useState(false);
  const [ketQua, setKetQua] = useState<RetailReturnDto | null>(null);

  // Nhãn phương thức: số hợp đồng → `common.pos.payment.*` (giữ `PAYMENT_OPTIONS` làm nguồn icon).
  const nhanPhuongThuc = (value: number) => t(KHOA_PHUONG_THUC[value] ?? "payment.other");
  const nhanTheoChuoi = (ten: string | null | undefined) => nhanPhuongThuc(soPhuongThuc(ten));

  async function timHoaDon() {
    setLoi(null);
    setKetQua(null);
    setKhongThay(false);

    try {
      const res = await fetch(`/api/proxy/v1/pos/bills?q=${encodeURIComponent(tuKhoa.trim())}&maxResultCount=20`);

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(t("return.findError", { code: failure.code ?? res.status, message: failure.message }));
        return;
      }

      const body = (await res.json()) as { items?: RetailBillDto[] | null };
      setDsHoaDon(body.items ?? []);
      setHoaDon(null);
      setChonId("");
      setDongTra([]);

      if ((body.items ?? []).length === 0) {
        setKhongThay(true);
      }
    } catch {
      setLoi(t("return.network"));
    }
  }

  async function chonHoaDon(id: string) {
    setLoi(null);
    setKetQua(null);
    setKhongThay(false);

    try {
      const res = await fetch(`/api/proxy/v1/pos/bills/${id}`);

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(t("return.openError", { code: failure.code ?? res.status, message: failure.message }));
        return;
      }

      const bill = (await res.json()) as RetailBillDto;
      setHoaDon(bill);

      // 📌 Mỗi dòng chỉ trả được `quantity − returnedQuantity` (server có CHECK y hệt ở DB).
      setDongTra(
        (bill.lines ?? []).map((d) => ({
          sku: d.sku ?? "",
          quantity: 0,
          toiDa: Number(d.quantity ?? 0) - Number(d.returnedQuantity ?? 0),
          donGia: Number(d.unitPrice ?? 0),
        })),
      );
    } catch {
      setLoi(t("return.network"));
    }
  }

  const tienHangTra = dongTra.reduce((tong, d) => tong + d.quantity * d.donGia, 0);
  const conNo = Number(hoaDon?.debtAmount ?? 0);
  const sauPhi = Math.max(0, tienHangTra - phi);
  const giamNo = Math.min(sauPhi, conNo);
  const hoanTien = sauPhi - giamNo;

  async function gui() {
    if (!hoaDon) return;

    const lines = dongTra.filter((d) => d.quantity > 0).map((d) => ({ sku: d.sku, quantity: d.quantity }));

    if (lines.length === 0) {
      setLoi(t("return.noLines"));
      return;
    }

    setDangGui(true);
    setLoi(null);

    try {
      const res = await fetch("/api/proxy/v1/pos/returns", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          retailBillId: hoaDon.id,
          returnFeeAmount: phi,
          refundMethod: phuongThuc,
          note: ghiChu || null,
          lines,
        }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(t("return.saveError", { code: failure.code ?? res.status, message: failure.message }));
        return;
      }

      const dt = (await res.json()) as RetailReturnDto;
      setKetQua(dt);
      setDongTra((cu) => cu.map((d) => ({ ...d, quantity: 0 })));
      router.refresh();
    } catch {
      setLoi(t("return.network"));
    } finally {
      setDangGui(false);
    }
  }

  const dongHienThi: DongTraHienThi[] = (hoaDon?.lines ?? []).map((d) => {
    const dong = dongTra.find((x) => x.sku === d.sku);

    return {
      sku: d.sku ?? "",
      productName: d.productName ?? null,
      purchased: Number(d.quantity ?? 0),
      returned: Number(d.returnedQuantity ?? 0),
      returnable: dong?.toiDa ?? 0,
      quantity: dong?.quantity ?? 0,
      unitPrice: Number(d.unitPrice ?? 0),
    };
  });

  // `EditableGrid` phát **chuỗi thô**; clamp `toiDa` trong `onChange` (D-390: không có prop `max`).
  function suaCot(rowKey: string, col: string, raw: string) {
    if (col !== "quantity") return;

    const so = Number(raw);
    const gt = Number.isFinite(so) ? so : 0;

    setDongTra((cu) =>
      cu.map((x) => (x.sku === rowKey ? { ...x, quantity: Math.max(0, Math.min(gt, x.toiDa)) } : x)),
    );
  }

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

  const columns: EditableGridColumn<DongTraHienThi>[] = [
    {
      key: "product",
      header: t("return.columns.product"),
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
    {
      key: "purchased",
      header: t("return.columns.purchased"),
      numeric: true,
      readOnly: true,
      formatCell: (_value, d) => qty(d.purchased),
    },
    {
      key: "returned",
      header: t("return.columns.returned"),
      numeric: true,
      readOnly: true,
      formatCell: (_value, d) => qty(d.returned),
    },
    {
      key: "returnable",
      header: t("return.columns.returnable"),
      numeric: true,
      readOnly: true,
      formatCell: (_value, d) => qty(d.returnable),
    },
    {
      key: "unitPrice",
      header: t("return.columns.unitPrice"),
      type: "money",
      readOnly: true,
      formatCell: (_value, d) => money(d.unitPrice),
    },
    {
      key: "quantity",
      header: t("return.columns.quantity"),
      type: "quantity",
      width: 90,
      invalid: (value, d) => Number(value) > d.returnable,
      formatCell: (value, d) => String(Math.max(0, Math.min(Number(value) || 0, d.returnable))),
    },
    {
      key: "amount",
      header: t("return.columns.amount"),
      type: "custom",
      numeric: true,
      readOnly: true,
      formatCell: (_value, d) => money(d.quantity * d.unitPrice),
    },
  ];

  const donVi = t("currency");

  return (
    <div className="space-y-3" data-testid="pos-return-form" data-business={business}>
      <Card className="flex flex-wrap items-end gap-2 text-[12px]">
        <FormField label={t("return.find")} className="w-[260px]">
          <Input
            value={tuKhoa}
            onChange={(e) => setTuKhoa(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === "Enter") {
                e.preventDefault();
                void timHoaDon();
              }
            }}
            placeholder="POS-20261104-0001"
          />
        </FormField>

        <Button type="button" variant="secondary" onClick={() => void timHoaDon()}>
          {t("return.search")}
        </Button>

        {dsHoaDon.length > 0 && (
          <FormField
            label={t("return.pick", { count: dsHoaDon.length })}
            htmlFor="pos-return-bill"
            className="w-[320px]"
          >
            <Select
              value={chonId}
              onValueChange={(id) => {
                setChonId(id);
                void chonHoaDon(id);
              }}
            >
              <SelectTrigger id="pos-return-bill" className="w-full">
                <SelectValue placeholder={t("return.selectPlaceholder")} />
              </SelectTrigger>
              <SelectContent>
                {dsHoaDon.map((h) =>
                  h.id ? (
                    <SelectItem key={h.id} value={h.id}>
                      {h.number} · {money(h.totalPayment)} {donVi} ·{" "}
                      {h.status === "Voided" ? t("status.voided") : t("status.completed")}
                    </SelectItem>
                  ) : null,
                )}
              </SelectContent>
            </Select>
          </FormField>
        )}
      </Card>

      {loi && (
        <Alert tone="danger" role="alert">
          {loi}
        </Alert>
      )}

      {khongThay && <Alert tone="info">{t("return.notFound")}</Alert>}

      {ketQua && (
        <Alert tone="success" role="status">
          {t.rich("return.saved", {
            number: ketQua.number ?? "",
            goods: money(ketQua.goodsAmount ?? 0),
            debt: money(ketQua.debtReductionAmount ?? 0),
            refund: money(ketQua.refundAmount ?? 0),
            method: nhanTheoChuoi(ketQua.refundMethod),
            b: (chunks) => <b>{chunks}</b>,
          })}
        </Alert>
      )}

      {hoaDon && (
        <>
          <Card className="text-[12px]">
            <DescriptionList columns={3}>
              <DescriptionItem term={t("return.summary.invoice")}>{hoaDon.number}</DescriptionItem>
              <DescriptionItem term={t("totals.due")} numeric>
                {money(hoaDon.totalPayment)} {donVi}
              </DescriptionItem>
              <DescriptionItem term={t("totals.paid")} numeric>
                {money(hoaDon.paidAmount)} {donVi}
              </DescriptionItem>
              <DescriptionItem term={t("totals.debt")} numeric>
                <span className={conNo > 0 ? "text-[var(--danger)]" : undefined}>
                  {money(conNo)} {donVi}
                </span>
              </DescriptionItem>
            </DescriptionList>
          </Card>

          <EditableGrid<DongTraHienThi>
            rows={dongHienThi}
            columns={columns}
            labels={gridLabels}
            lineKey={(d) => d.sku}
            rowLabel={(d) => d.productName ?? d.sku}
            minRows={0}
            showRowNumber={false}
            enterCreatesRow={false}
            totals={{ amount: money(tienHangTra) }}
            onChange={suaCot}
          />

          <div className="grid grid-cols-1 lg:grid-cols-[1fr_340px] gap-3">
            <Card className="space-y-2 text-[12px]">
              <FormField label={t("return.fee")}>
                <Input
                  className="tabular"
                  type="number"
                  min={0}
                  value={phi}
                  onChange={(e) => setPhi(Number(e.target.value))}
                  style={{ width: 160 }}
                />
              </FormField>

              <FormField label={t("return.refundMethod")} htmlFor="pos-return-method">
                <Select
                  value={String(phuongThuc)}
                  onValueChange={(value) => setPhuongThuc(Number(value) as RetailPaymentMethod)}
                >
                  <SelectTrigger id="pos-return-method" className="w-[220px]">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    {PAYMENT_OPTIONS.filter((o) => o.value !== 4).map((o) => (
                      <SelectItem key={o.value} value={String(o.value)}>
                        {o.icon} {nhanPhuongThuc(o.value)}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </FormField>

              <FormField label={t("return.note")}>
                <Input
                  className="w-full"
                  value={ghiChu}
                  onChange={(e) => setGhiChu(e.target.value)}
                  placeholder={t("return.notePlaceholder")}
                />
              </FormField>
            </Card>

            <Card className="space-y-2 text-[12px]">
              <Row nhan={t("return.goods")} gt={`${money(tienHangTra)} ${donVi}`} />
              <Row nhan={t("return.fee")} gt={`−${money(phi)} ${donVi}`} />
              <Row nhan={t("return.debtFirst")} gt={`${money(giamNo)} ${donVi}`} manh />
              <div className="border-t pt-2" style={{ borderColor: "var(--border)" }} />
              <Row nhan={t("return.refund")} gt={`${money(hoanTien)} ${donVi}`} manh />

              <Button
                type="button"
                variant="primary"
                className="w-full"
                loading={dangGui}
                disabled={dangGui}
                onClick={() => void gui()}
              >
                {dangGui ? t("return.saving") : t("return.save")}
              </Button>

              <div className="text-[10px] text-[var(--text-muted)]">{t("return.serverWins")}</div>
            </Card>
          </div>
        </>
      )}
    </div>
  );
}

function Row({ nhan, gt, manh }: { nhan: string; gt: string; manh?: boolean }) {
  return (
    <div className="flex justify-between">
      <span style={{ color: "var(--text-muted)" }}>{nhan}</span>
      <span className="tabular" style={{ fontWeight: manh ? 600 : 400 }}>
        {gt}
      </span>
    </div>
  );
}
