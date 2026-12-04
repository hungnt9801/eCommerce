import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { PrintPreview } from "@ecommerce/ui/patterns/PrintPreview";
import { PrintTemplate, type PrintLineRow, type PrintTotalRow } from "@ecommerce/ui/patterns/PrintTemplate";

import { apiGetSafe } from "@/lib/api";
import { dateTime, money, qty } from "@/lib/format";
import { paymentLabel, type RetailBillDto } from "@/lib/pos";
import type { WarehouseDto } from "@/lib/stock";
import { PrintToolbar } from "@/components/print/PrintToolbar";

/**
 * **In hoá đơn bán lẻ** (`/{business}/print/bill/{id}`) — `WP-06`, chuyển lớp trình bày ở
 * `UI-49` §3.7 (`docs/ui/09-chuyen-dot-2.md`).
 *
 * 📌 Trang **in** tách khỏi màn POS: mở ở **cửa sổ mới** (`F10` → `window.open`) với khổ hẹp
 * (`PrintPreview width="receipt"` = 380px) để máy in bill nhiệt không phải cắt lại.
 * 🔒 **Mọi số tiền đọc từ DTO của server** — KHÔNG tính lại ở đây: hoá đơn đã in phải khớp đúng chứng từ.
 * 🔒 D5/D6: giữ `id`, `GET /api/v1/pos/bills/{id}`, `GET /api/app/warehouse`, `apiGetSafe` + fallback `null`
 *    ⇒ "Không mở được hoá đơn" + "Về danh sách". Nội dung in server-render (BR-17), 0 API mới.
 */
export default async function PrintBillPage({
  params,
}: {
  params: Promise<{ business: string; id: string }>;
}) {
  const { business, id } = await params;
  const t = await getTranslations("common");

  const hoaDon = await apiGetSafe<RetailBillDto | null>(`/api/v1/pos/bills/${id}`, null);
  const kho = await apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []);
  const tenKho = (warehouseId: string | null | undefined): string => {
    const k = kho.find((x) => x.id === warehouseId);
    return k ? `${k.code} — ${k.name}` : t("notAvailable");
  };

  if (!hoaDon) {
    return (
      <div className="p-6 space-y-2" data-testid="print-bill">
        <div className="text-[15px] font-semibold">{t("print.notFoundTitle")}</div>
        <p className="text-[13px]" style={{ color: "var(--danger)" }}>
          {t.rich("print.notFoundBody", {
            code: (chunks) => <code>{chunks}</code>,
          })}
        </p>
        <Button asChild variant="secondary" style={{ paddingInline: "14px" }}>
          <Link href={`/${business}/pos/bill/list`}>{t("print.backToList")}</Link>
        </Button>
      </div>
    );
  }

  const dong: PrintLineRow[] = (hoaDon.lines ?? []).map((d) => ({
    name: (
      <>
        {d.productName ?? d.sku}
        {Number(d.discountAmount ?? 0) > 0 ? (
          <div className="text-[10px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("print.lineDiscount", { amount: money(d.discountAmount) })}
          </div>
        ) : null}
      </>
    ),
    qty: qty(d.quantity),
    price: money(d.unitPrice),
    amount: money(d.amount),
  }));

  const tong: PrintTotalRow[] = [
    { label: t("print.subtotal"), value: money(hoaDon.subtotal) },
  ];
  if (Number(hoaDon.lineDiscountTotal ?? 0) > 0) {
    tong.push({
      label: t("print.lineDiscountTotal"),
      value: `−${money(hoaDon.lineDiscountTotal)}`,
    });
  }
  if (Number(hoaDon.discountTotal ?? 0) > 0) {
    tong.push({
      label: t("print.invoiceDiscountTotal"),
      value: `−${money(hoaDon.discountTotal)}`,
    });
  }
  if (Number(hoaDon.vatTotal ?? 0) > 0) {
    tong.push({ label: t("print.vat"), value: money(hoaDon.vatTotal) });
  }
  if (Number(hoaDon.pointsUsedAmount ?? 0) > 0) {
    tong.push({
      label: t("print.pointsUsed", { qty: qty(hoaDon.pointsUsed) }),
      value: `−${money(hoaDon.pointsUsedAmount)}`,
    });
  }

  tong.push({
    label: t("print.grandTotal"),
    value: `${money(hoaDon.totalPayment)} ₫`,
    strong: true,
  });

  (hoaDon.payments ?? []).forEach((p) => {
    tong.push({ label: paymentLabel(p.method), value: money(p.amount) });
  });

  if (Number(hoaDon.changeAmount ?? 0) > 0) {
    tong.push({ label: t("print.changeAmount"), value: money(hoaDon.changeAmount) });
  }
  if (Number(hoaDon.debtAmount ?? 0) > 0) {
    tong.push({
      label: t("print.debtAmount"),
      value: t("print.debtDue", {
        amount: money(hoaDon.debtAmount),
        date: dateTime(hoaDon.dueDateUtc),
      }),
    });
  }

  return (
    <PrintPreview
      className="p-4"
      width="receipt"
      actions={<PrintToolbar />}
      labels={{ toolbar: t("print.toolbar") }}
      data-testid="print-bill"
    >
      <PrintTemplate>
        <PrintTemplate.Header
          title={t("print.billTitle")}
          subtitle={hoaDon.number}
          compact
        />
        <PrintTemplate.Meta
          columns={2}
          items={[
            { label: t("print.date"), value: dateTime(hoaDon.creationTime) },
            { label: t("print.warehouse"), value: tenKho(hoaDon.warehouseId) },
          ]}
        />

        {hoaDon.status === "Voided" ? (
          <Alert tone="danger">
            <div className="text-center font-semibold">{t("print.voidedBanner")}</div>
            {hoaDon.voidReason ? (
              <div className="text-center">{hoaDon.voidReason}</div>
            ) : null}
          </Alert>
        ) : null}

        <PrintTemplate.Lines
          columns={[
            { key: "name", label: t("print.columns.name") },
            { key: "qty", label: t("print.columns.qty"), align: "right" },
            { key: "price", label: t("print.columns.price"), align: "right" },
            { key: "amount", label: t("print.columns.lineTotal"), align: "right" },
          ]}
          rows={dong}
          labels={{ empty: t("print.noLines") }}
        />

        <PrintTemplate.Totals rows={tong} />

        {hoaDon.note ? (
          <PrintTemplate.Note>
            <div>{t("print.note")}</div>
            <div className="whitespace-pre-wrap">{hoaDon.note}</div>
          </PrintTemplate.Note>
        ) : null}

        <PrintTemplate.Footer>{t("print.thanks")}</PrintTemplate.Footer>
      </PrintTemplate>
    </PrintPreview>
  );
}
