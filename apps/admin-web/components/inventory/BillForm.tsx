"use client";

import { useMemo, useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DetailLayout } from "@ecommerce/ui/patterns/DetailLayout";
import { EditableGrid, type EditableGridColumn, type EditableGridLabels } from "@ecommerce/ui/patterns/EditableGrid";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { MoneyInput } from "@ecommerce/ui/patterns/MoneyInput";
import { QuantityInput } from "@ecommerce/ui/patterns/QuantityInput";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";
import { docLoiApi } from "@/lib/api-error";
import { amount, int, qty, vnDateToUtcIso } from "@/lib/format";
import { dieuHuongSauKhiTao } from "@/lib/navigation";
import {
  BILL_KINDS,
  DIRECTION_LABEL,
  findKind,
  modeLabelByValue,
  sumQuantity,
  suggestNumber,
  thanhTienDong,
  tongTienPhieu,
  withPrefix,
  type CreateStockDocumentDto,
  type WarehouseDto,
} from "@/lib/stock";
import { ProductPicker, type PickedProduct } from "./ProductPicker";

/** Sentinels cho `Select` Radix: item không được `value=""` (spec Radix). */
const NONE = "__none__";

type DongNhap = {
  key: number;
  sku: string;
  /** Chuỗi (không phải number) để người dùng gõ được `1,5` / `1.5` / `1,` mà không bị nuốt ký tự. */
  quantity: string;
  vatPercent: string;
  /** Đơn giá (chuỗi chữ số thô do `MoneyInput` phát ra) — rỗng = **chưa khai giá** (`null`). */
  unitPrice: string;
  imeiSerials: string;
  /** Tên sản phẩm đã chọn — chỉ để hiển thị, KHÔNG gửi lên API (API chỉ nhận `sku`). */
  tenSanPham?: string;
};

let demDong = 1;

function dongRong(): DongNhap {
  return { key: demDong++, sku: "", quantity: "1", vatPercent: "", unitPrice: "", imeiSerials: "" };
}

/**
 * Đọc số người dùng gõ: `1,5` (vi-VN) · `1.5` (bàn phím số) · `1.234,5` (có phân cách nghìn) ⇒ `1.5`/`1234.5`.
 * ✅ Có dấu phẩy ⇒ dấu phẩy là **thập phân**, dấu chấm là phân cách nghìn.
 * ✅ Không có dấu phẩy và chỉ **một** dấu chấm ⇒ dấu chấm là **thập phân**.
 */
function soTuChuoi(chuoi: string): number {
  const t = chuoi.trim();
  if (t.length === 0) return NaN;

  if (t.includes(",")) {
    return Number(t.replace(/\./g, "").replace(",", "."));
  }

  const soDauCham = (t.match(/\./g) ?? []).length;
  return soDauCham <= 1 ? Number(t) : Number(t.replace(/\./g, ""));
}

/**
 * **Form tạo phiếu kho** (04 §5 màn #8, `POST /api/v1/stock/bills`) — thân màn dùng pattern T2/T3
 * (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 2, BR-11/BR-12/BR-15/BR-20):
 * `FormField` + `MoneyInput`/`QuantityInput` + `EditableGrid` (nhãn ô — vá A-04) + `DetailLayout`
 * (main + rail 320 sticky) + `EmptyState`/`Alert`.
 *
 * 🔒 D5/D6: URL/tham số (`?kind=`), heading/nút/Link cũ, idempotency key ở client và lời gọi API **giữ nguyên**;
 * chỉ đổi lớp trình bày. `ProductPicker` giữ T3, ruột dùng `Combobox` (vá A-12).
 * 🔒 Chuỗi qua `next-intl` (`common.inventoryBillNew`); `vi` giữ nguyên văn.
 *
 * 🚨 **"CHỌN KIỂU → FORM ĐỘNG"** không phải trang trí: `StockDocument.ChuanHoaMode` **NÉM** khi
 * `Transfer`/`Stocktake` đi với sai `Type`, và `GoodsIssue` **bắt buộc** có `Mode` (`eCommerce:Inventory:0036`).
 * ⇒ Form chỉ cho chọn **9 tổ hợp hợp lệ** (`BILL_KINDS`) nên người dùng không thể gửi tổ hợp sai.
 *
 * 🚨 **`IdempotencyKey` sinh Ở CLIENT, giữ nguyên khi retry** (D-29): bấm Lưu 2 lần (hoặc mạng chập chờn)
 * ⇒ lần hai nhận `eCommerce:Inventory:0035`, **không** tạo phiếu thứ hai.
 */
export function BillForm({
  business,
  warehouses,
  defaultNumber,
  defaultDate,
  initialKind,
}: {
  business: string;
  warehouses: WarehouseDto[];
  defaultNumber: string;
  defaultDate: string;
  /** Kiểu giao dịch chọn sẵn (từ `?kind=` — mỗi loại phiếu của Nhanh có route riêng). */
  initialKind?: string;
}) {
  const t = useTranslations("common.inventoryBillNew");
  const router = useRouter();

  const khoHoatDong = useMemo(() => warehouses.filter((k) => k.isActive), [warehouses]);
  const [kindKey, setKindKey] = useState(initialKind ?? BILL_KINDS[0].key);
  const kind = findKind(kindKey);

  const [number, setNumber] = useState(defaultNumber);
  const [numberDaSua, setNumberDaSua] = useState(false);
  const [ngay, setNgay] = useState(defaultDate);
  const [warehouseId, setWarehouseId] = useState(khoHoatDong[0]?.id ?? "");
  const [toWarehouseId, setToWarehouseId] = useState("");
  const [note, setNote] = useState("");
  const [chietKhau, setChietKhau] = useState("");
  const [daTra, setDaTra] = useState("");
  const [dong, setDong] = useState<DongNhap[]>([dongRong()]);
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<{ text: string; code: string | null } | null>(null);

  // 🔑 Khoá chống trùng: sinh **một lần** cho cả vòng đời form (retry dùng lại ⇒ API chặn tạo phiếu 2).
  const idempotencyKey = useRef<string | null>(null);
  function layKhoa(): string {
    idempotencyKey.current ??= crypto.randomUUID();
    return idempotencyKey.current;
  }

  const soDongHopLe = dong.filter((d) => d.sku.trim().length > 0).length;
  const tongSoLuong = sumQuantity(dong.map((d) => ({ quantity: soTuChuoi(d.quantity) || 0 })));

  // 💰 **Dự phóng** trước khi lưu — sau khi lưu, số chính thức là của server (`TinhTienChungTu`).
  const chietKhauSo = chietKhau.trim().length > 0 ? soTuChuoi(chietKhau) : 0;
  const tien = tongTienPhieu(
    dong
      .filter((d) => d.sku.trim().length > 0)
      .map((d) => ({
        quantity: soTuChuoi(d.quantity) || 0,
        unitPrice: d.unitPrice.trim().length > 0 ? soTuChuoi(d.unitPrice) : null,
        vatPercent: d.vatPercent.trim().length > 0 ? soTuChuoi(d.vatPercent) : null,
      })),
    Number.isFinite(chietKhauSo) ? chietKhauSo : 0,
  );

  function doiKieuGiaoDich(key: string) {
    const moi = findKind(key);
    setKindKey(key);
    setNumber((hienTai) => (numberDaSua ? withPrefix(hienTai, moi.prefix) : suggestNumber(moi.prefix)));
    if (!moi.needsTargetWarehouse) {
      setToWarehouseId("");
    }
  }

  function capNhatDong(key: number, thayDoi: Partial<DongNhap>) {
    setDong((ds) => ds.map((d) => (d.key === key ? { ...d, ...thayDoi } : d)));
  }

  /** Chọn từ ProductPicker: điền vào dòng **trống SKU** đầu tiên, hết thì thêm dòng mới. */
  function chonSanPham(product: PickedProduct) {
    setDong((ds) => {
      const trong = ds.find((d) => d.sku.trim().length === 0);
      if (trong) {
        return ds.map((d) => (d.key === trong.key ? { ...d, sku: product.sku, tenSanPham: product.name } : d));
      }
      return [...ds, { ...dongRong(), sku: product.sku, tenSanPham: product.name }];
    });
  }

  async function gui() {
    setLoi(null);

    if (!warehouseId) {
      setLoi({ text: t("validation.chooseWarehouse"), code: null });
      return;
    }

    if (kind.needsTargetWarehouse) {
      if (!toWarehouseId) {
        setLoi({ text: t("validation.chooseTarget"), code: null });
        return;
      }
      if (toWarehouseId === warehouseId) {
        setLoi({ text: t("validation.targetSame"), code: null });
        return;
      }
    }

    const lines = dong
      .filter((d) => d.sku.trim().length > 0)
      .map((d) => {
        const sl = soTuChuoi(d.quantity);
        const vat = d.vatPercent.trim().length > 0 ? soTuChuoi(d.vatPercent) : null;

        const gia = d.unitPrice.trim().length > 0 ? soTuChuoi(d.unitPrice) : null;

        return {
          sku: d.sku.trim(),
          quantity: sl,
          vatPercent: vat !== null && Number.isFinite(vat) ? vat : null,
          unitPrice: gia !== null && Number.isFinite(gia) ? gia : null,
          imeiSerials: d.imeiSerials.trim().length > 0 ? d.imeiSerials.trim() : null,
        };
      });

    if (lines.length === 0) {
      setLoi({ text: t("validation.needLine"), code: null });
      return;
    }

    const dongLoi = lines.find((d) => !Number.isFinite(d.quantity) || d.quantity < 1);
    if (dongLoi) {
      setLoi({ text: t("validation.quantityMin", { sku: dongLoi.sku }), code: null });
      return;
    }

    const body: CreateStockDocumentDto = {
      number: number.trim(),
      type: kind.type,
      warehouseId,
      occurredAtUtc: vnDateToUtcIso(ngay) ?? undefined,
      idempotencyKey: layKhoa(),
      lines,
    };

    if (kind.mode !== null) body.mode = kind.mode;
    if (kind.needsTargetWarehouse) body.toWarehouseId = toWarehouseId;
    if (kind.counterpartyType !== null) body.counterpartyType = kind.counterpartyType;
    if (note.trim().length > 0) body.note = note.trim();
    if (Number.isFinite(chietKhauSo) && chietKhauSo > 0) body.discountAmount = chietKhauSo;
    if (daTra.trim().length > 0 && Number.isFinite(soTuChuoi(daTra))) body.paidAmount = soTuChuoi(daTra);

    setDangGui(true);

    try {
      const res = await fetch("/api/proxy/v1/stock/bills", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      const raw = await res.text();
      let ketQua: unknown = null;
      try {
        ketQua = raw.length > 0 ? JSON.parse(raw) : null;
      } catch {
        ketQua = null;
      }

      if (!res.ok) {
        const failure = docLoiApi(ketQua, res.status);
        setLoi({ text: failure.message, code: failure.code });
        return;
      }

      const id =
        ketQua && typeof ketQua === "object" && "id" in ketQua ? String((ketQua as { id?: string }).id ?? "") : "";

      dieuHuongSauKhiTao(router, `/${business}/inventory/bill/${id}`);
    } catch {
      setLoi({ text: t("validation.proxyError"), code: null });
    } finally {
      setDangGui(false);
    }
  }

  // ── Nhãn cho pattern (chuỗi qua next-intl) ────────────────────────────────────────────────────────
  const moneyLabels = { invalidInteger: t("money.invalidInteger"), tooLarge: t("money.tooLarge") };
  const qtyLabels = { tooManyDecimals: t("quantity.tooManyDecimals"), invalid: t("quantity.invalid") };
  const cellLabel = (column: string, row: DongNhap) =>
    t("lines.grid.cell", { column, row: row.sku.trim() || String(row.key) });

  const gridLabels: EditableGridLabels = {
    caption: t("lines.grid.caption"),
    rowNumber: t("lines.grid.rowNumber"),
    actions: t("lines.grid.actions"),
    addRow: t("lines.grid.addRow"),
    deleteRow: (rowNumber) => t("lines.grid.deleteRow", { row: rowNumber }),
    cell: (columnLabel, rowLabel) => t("lines.grid.cell", { column: columnLabel, row: rowLabel }),
    cellInvalid: t("lines.grid.cellInvalid"),
    totalRow: t("lines.grid.totalRow"),
    minRowsHint: (minRows) => t("lines.grid.minRowsHint", { min: minRows }),
    loading: t("lines.grid.loading"),
    error: t("lines.grid.error"),
    retry: t("lines.grid.retry"),
  };

  const columns: EditableGridColumn<DongNhap>[] = [
    {
      key: "sku",
      header: t("lines.columns.sku"),
      width: 150,
      renderCell: (row) => (
        <div>
          <Input
            className="ui-editable-grid__input"
            value={row.sku}
            onChange={(e) => capNhatDong(row.key, { sku: e.target.value })}
            placeholder={t("lines.skuPlaceholder")}
            maxLength={64}
            aria-label={cellLabel(t("lines.columns.sku"), row)}
          />
          {row.tenSanPham ? (
            <div className="text-[11px] mt-1" style={{ color: "var(--text-muted)" }}>
              {row.tenSanPham}
            </div>
          ) : null}
        </div>
      ),
    },
    {
      key: "quantity",
      header: t("lines.columns.quantity"),
      numeric: true,
      width: 110,
      renderCell: (row) => (
        <QuantityInput
          value={row.quantity.trim().length > 0 ? row.quantity.trim() : null}
          onValueChange={(raw) => capNhatDong(row.key, { quantity: raw ?? "" })}
          className="ui-editable-grid__input"
          aria-label={cellLabel(t("lines.columns.quantity"), row)}
          labels={qtyLabels}
        />
      ),
    },
    {
      key: "unitPrice",
      header: t("lines.columns.unitPrice"),
      numeric: true,
      width: 120,
      renderCell: (row) => (
        <MoneyInput
          value={row.unitPrice.trim().length > 0 ? row.unitPrice.trim() : null}
          onValueChange={(raw) => capNhatDong(row.key, { unitPrice: raw ?? "" })}
          className="ui-editable-grid__input"
          placeholder="—"
          aria-label={cellLabel(t("lines.columns.unitPrice"), row)}
          labels={moneyLabels}
        />
      ),
    },
    {
      key: "vatPercent",
      header: t("lines.columns.vatPercent"),
      type: "number",
      width: 90,
    },
    {
      key: "thanhTien",
      header: t("lines.columns.amount"),
      numeric: true,
      width: 120,
      readOnly: true,
      formatCell: (_value, row) =>
        amount(
          thanhTienDong(
            soTuChuoi(row.quantity) || 0,
            row.unitPrice.trim().length > 0 ? soTuChuoi(row.unitPrice) : null,
          ),
        ),
    },
    {
      key: "imeiSerials",
      header: t("lines.columns.serial"),
      width: 180,
    },
  ];

  if (warehouses.length === 0) {
    return (
      <EmptyState
        title={t("empty.title")}
        description={t("empty.description", { api: "POST /api/app/warehouse" })}
      />
    );
  }

  const info = (
    <Card as="section">
      <div className="flex items-baseline justify-between">
        <h2 className="text-[15px] font-semibold">{t("info.title")}</h2>
        <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
          {t("info.draftHint")}
        </span>
      </div>

      <div className="grid grid-cols-2 gap-3 mt-3">
        <div className="col-span-2">
          <FormField label={t("info.kind")} htmlFor="bill-kind">
            <Select value={kindKey} onValueChange={(value) => doiKieuGiaoDich(value)}>
              <SelectTrigger id="bill-kind" style={{ paddingInline: "10px", borderColor: "var(--border)" }}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {BILL_KINDS.map((k) => (
                  <SelectItem key={k.key} value={k.key}>
                    {k.label}
                    {k.mode !== null ? ` · ${modeLabelByValue(k.mode)}` : ""}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
        </div>

        <FormField label={t("info.number")}>
          <Input
            value={number}
            onChange={(e) => {
              setNumberDaSua(true);
              setNumber(e.target.value);
            }}
            maxLength={64}
          />
        </FormField>

        <FormField label={t("info.date")}>
          <Input type="date" value={ngay} onChange={(e) => setNgay(e.target.value)} />
        </FormField>

        <FormField
          label={kind.needsTargetWarehouse ? t("info.warehouseSource") : t("info.warehouse")}
          htmlFor="bill-warehouse"
        >
          <Select
            value={warehouseId || NONE}
            onValueChange={(value) => setWarehouseId(value === NONE ? "" : value)}
          >
            <SelectTrigger id="bill-warehouse" style={{ paddingInline: "10px", borderColor: "var(--border)" }}>
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={NONE}>{t("info.warehousePlaceholder")}</SelectItem>
              {warehouses.map((k) => (
                <SelectItem key={k.id} value={k.id ?? ""} disabled={!k.isActive}>
                  {k.code} — {k.name}
                  {k.isActive ? "" : ` ${t("info.warehouseInactive")}`}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </FormField>

        {kind.needsTargetWarehouse ? (
          <FormField label={t("info.warehouseTarget")} htmlFor="bill-warehouse-target">
            <Select
              value={toWarehouseId || NONE}
              onValueChange={(value) => setToWarehouseId(value === NONE ? "" : value)}
            >
              <SelectTrigger
                id="bill-warehouse-target"
                style={{ paddingInline: "10px", borderColor: "var(--border)" }}
              >
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={NONE}>{t("info.warehouseTargetPlaceholder")}</SelectItem>
                {warehouses.map((k) => (
                  <SelectItem key={k.id} value={k.id ?? ""} disabled={!k.isActive}>
                    {k.code} — {k.name}
                    {k.isActive ? "" : ` ${t("info.warehouseInactive")}`}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
        ) : (
          <FormField
            label={
              kind.counterpartyType === null
                ? `${t("info.party")}${t("info.partyNotApplicable")}`
                : t("info.party")
            }
          >
            <Input
              value={
                kind.counterpartyType === null
                  ? "—"
                  : kind.counterpartyType === 2
                    ? t("info.partySupplier")
                    : kind.counterpartyType === 1
                      ? t("info.partyCustomer")
                      : t("info.partyOther")
              }
              readOnly
              disabled
            />
          </FormField>
        )}

        <div className="col-span-2">
          <FormField label={t("info.note")}>
            <Input
              value={note}
              onChange={(e) => setNote(e.target.value)}
              maxLength={2048}
              placeholder={t("info.notePlaceholder")}
            />
          </FormField>
        </div>
      </div>

      {kind.hint ? (
        <p className="text-[11px] px-3 py-2 rounded mt-3" style={{ background: "var(--bg-subtle)", color: "var(--text-muted)" }}>
          {kind.hint}
        </p>
      ) : null}
    </Card>
  );

  const lines = (
    <div className="space-y-3">
      <h2 className="text-[15px] font-semibold">{t("lines.title", { count: dong.length })}</h2>

      <ProductPicker onPick={chonSanPham} />

      <EditableGrid<DongNhap>
        rows={dong}
        columns={columns}
        labels={gridLabels}
        lineKey={(row) => String(row.key)}
        rowLabel={(row) => row.sku.trim() || String(row.key)}
        minRows={1}
        onChange={(rowKey, columnKey, rawValue) => {
          const keySo = Number(rowKey);
          if (columnKey === "vatPercent") capNhatDong(keySo, { vatPercent: rawValue });
          else if (columnKey === "imeiSerials") capNhatDong(keySo, { imeiSerials: rawValue });
        }}
        onAddRow={() => setDong((ds) => [...ds, dongRong()])}
        onDeleteRow={(rowKey) => setDong((ds) => ds.filter((d) => String(d.key) !== rowKey))}
      />

      <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
        {t("lines.hint")}
      </p>
    </div>
  );

  const rail = (
    <Card>
      <h2 className="text-[15px] font-semibold">{t("summary.title")}</h2>

      <dl className="text-[13px] space-y-2 mt-3">
        <div className="flex justify-between gap-2">
          <dt style={{ color: "var(--text-muted)" }}>{t("summary.kind")}</dt>
          <dd className="text-right font-medium">{kind.label}</dd>
        </div>
        <div className="flex justify-between gap-2">
          <dt style={{ color: "var(--text-muted)" }}>{t("summary.direction")}</dt>
          <dd className="text-right">
            {kind.direction ? DIRECTION_LABEL[kind.direction] : t("summary.noDirection")}
          </dd>
        </div>
        <div className="flex justify-between gap-2">
          <dt style={{ color: "var(--text-muted)" }}>{t("summary.validLines")}</dt>
          <dd className="text-right tabular">
            {int(soDongHopLe)} / {int(dong.length)}
          </dd>
        </div>
        <div className="flex justify-between gap-2">
          <dt style={{ color: "var(--text-muted)" }}>{t("summary.totalQuantity")}</dt>
          <dd className="text-right tabular font-semibold">{qty(tongSoLuong)}</dd>
        </div>
      </dl>

      <div className="border-t pt-3 mt-3 space-y-2" style={{ borderColor: "var(--border)" }}>
        <FormField label={t("summary.discount")}>
          <MoneyInput
            value={chietKhau.trim().length > 0 ? chietKhau : null}
            onValueChange={(raw) => setChietKhau(raw ?? "")}
            className="text-right tabular"
            placeholder={t("summary.discountPlaceholder")}
            labels={moneyLabels}
          />
        </FormField>

        <FormField label={t("summary.paid")}>
          <MoneyInput
            value={daTra.trim().length > 0 ? daTra : null}
            onValueChange={(raw) => setDaTra(raw ?? "")}
            className="text-right tabular"
            placeholder={t("summary.paidPlaceholder")}
            labels={moneyLabels}
          />
        </FormField>
      </div>

      <dl className="text-[13px] space-y-2 border-t pt-3 mt-3" style={{ borderColor: "var(--border)" }}>
        <div className="flex justify-between gap-2">
          <dt style={{ color: "var(--text-muted)" }}>{t("summary.merchandise")}</dt>
          <dd className="text-right tabular">{amount(tien.tienHang)}</dd>
        </div>
        <div className="flex justify-between gap-2">
          <dt style={{ color: "var(--text-muted)" }}>{t("summary.vat")}</dt>
          <dd className="text-right tabular">{amount(tien.vat)}</dd>
        </div>
        <div className="flex justify-between gap-2">
          <dt style={{ color: "var(--text-muted)" }}>{t("summary.payment")}</dt>
          <dd className="text-right tabular font-semibold">{amount(tien.thanhToan)}</dd>
        </div>
      </dl>

      <p className="text-[11px] mt-3" style={{ color: "var(--text-muted)" }}>
        {t("summary.note")}
      </p>

      {loi ? (
        <div className="mt-3">
          <Alert tone="danger">
            <div>{loi.text}</div>
            {loi.code ? (
              <div className="mt-0.5 tabular" style={{ fontSize: 11 }}>
                {t("summary.errorCode", { code: loi.code })}
              </div>
            ) : null}
          </Alert>
        </div>
      ) : null}

      <Button
        type="button"
        variant="primary"
        className="w-full justify-center mt-3"
        disabled={dangGui}
        onClick={gui}
      >
        {dangGui ? t("summary.saving") : t("summary.save")}
      </Button>

      <Button asChild variant="secondary" style={{ paddingInline: "14px" }}>
        <Link href={`/${business}/inventory/bill`} className="w-full justify-center mt-2">
          {t("summary.cancel")}
        </Link>
      </Button>
    </Card>
  );

  return (
    <div data-testid="bill-form">
      <DetailLayout
        main={
          <div className="space-y-3">
            {info}
            {lines}
          </div>
        }
        rail={rail}
      />
    </div>
  );
}
