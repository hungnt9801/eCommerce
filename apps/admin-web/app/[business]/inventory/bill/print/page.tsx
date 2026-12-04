import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { PrintPreview } from "@ecommerce/ui/patterns/PrintPreview";
import { PrintTemplate, type PrintLineColumn, type PrintLineRow } from "@ecommerce/ui/patterns/PrintTemplate";

import { apiGet, apiGetSafe } from "@/lib/api";
import { amount, dateTime, qty } from "@/lib/format";
import {
  COUNTERPARTY_LABEL,
  DIRECTION_LABEL,
  TYPE_LABEL,
  modeLabel,
  sumQuantity,
  toBill,
  toLine,
  type Bill,
  type BillLine,
  type StockDocumentDto,
  type StockDocumentLineDto,
  type WarehouseDto,
} from "@/lib/stock";
import { PrintToolbar } from "@/components/print/PrintToolbar";

/** Trần số phiếu in một lần — chặn URL dài và 50 request liên tiếp từ một thao tác. */
const TOI_DA_PHIEU = 20;

type BanIn = { phieu: Bill; dong: BillLine[] };

/**
 * **Trang in phiếu kho** (`/{business}/inventory/bill/print?ids=a,b,c`) — chuyển lớp trình bày ở
 * `UI-49` §3.8 (`docs/ui/09-chuyen-dot-2.md`).
 *
 * 📌 Nhanh có `In các phiếu XNK đã chọn` trong `Thao tác ▾`; đây là **mẫu cố định** đủ để giao
 * hàng/ký nội bộ: `PrintTemplate` A4 (210×297mm, `break-after: page`) + `PrintPreview` khung giấy.
 * 🔒 In **dữ liệu đã ghi sổ hay còn Nháp đều được** — nhưng **ghi rõ trạng thái** trên giấy, nếu
 * không người nhận sẽ tưởng phiếu Nháp đã có hiệu lực.
 * 🔒 D5/D6: giữ `?ids=` (tối đa 20), `GET /api/v1/stock/bills/{id}` + `/lines`, `/api/app/warehouse`,
 * `data-testid="bill-print"`, xử lý 1 phiếu hỏng không sập bản in. Nội dung in server-render (BR-17).
 */
export default async function PrintBillsPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common");

  const raw = typeof sp.ids === "string" ? sp.ids : "";
  const ids = raw
    .split(",")
    .map((x) => x.trim())
    .filter((x) => x.length > 0)
    .slice(0, TOI_DA_PHIEU);

  const khoRaw = await apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []);
  const khoTheoId = new Map(khoRaw.map((k) => [k.id, k]));

  const banIn: BanIn[] = [];

  for (const id of ids) {
    try {
      const phieu = toBill(await apiGet<StockDocumentDto>(`/api/v1/stock/bills/${id}`));
      const dong = (await apiGetSafe<StockDocumentLineDto[]>(`/api/v1/stock/bills/${id}/lines`, [])).map(toLine);
      banIn.push({ phieu, dong });
    } catch {
      // Một phiếu hỏng/không quyền ⇒ in các phiếu còn lại, có ghi chú thiếu — không làm sập cả bản in.
    }
  }

  const tenKho = (id: string | null): string => {
    if (!id) return t("notAvailable");
    const kho = khoTheoId.get(id);
    return kho ? `${kho.code} — ${kho.name}` : `${id.slice(0, 8)}…`;
  };

  if (banIn.length === 0) {
    return (
      <Card
        padding="none"
        className="p-6! shadow-none! space-y-2 max-w-[640px]"
        data-testid="bill-print"
      >
        <div className="text-[15px] font-semibold">{t("print.emptyTitle")}</div>
        <p className="text-[13px]" style={{ color: "var(--text-muted)" }}>
          {t.rich("print.emptyBody", {
            b: (chunks) => <b>{chunks}</b>,
            code: (chunks) => <code>{chunks}</code>,
          })}
        </p>
        <Button asChild variant="secondary" style={{ paddingInline: "14px" }}>
          <Link href={`/${business}/inventory/bill`}>{t("print.backToList")}</Link>
        </Button>
      </Card>
    );
  }

  const cot: PrintLineColumn[] = [
    { key: "index", label: t("print.columns.index"), align: "right" },
    { key: "sku", label: t("print.columns.sku") },
    { key: "quantity", label: t("print.columns.quantity"), align: "right" },
    { key: "unitPrice", label: t("print.columns.unitPrice"), align: "right" },
    { key: "vatPercent", label: t("print.columns.vatPercent"), align: "right" },
    { key: "amount", label: t("print.columns.amount"), align: "right" },
    { key: "imeiSerials", label: t("print.columns.imeiSerials") },
  ];

  const trangThai = (status: string): string =>
    status === "Draft"
      ? t("print.draft")
      : status === "Posted"
        ? t("print.posted")
        : t("print.voided");

  return (
    <PrintPreview
      className="p-4"
      width="a4"
      actions={<PrintToolbar />}
      labels={{ toolbar: t("print.toolbar") }}
      data-testid="bill-print"
    >
      {banIn.map(({ phieu, dong }) => {
        const rows: PrintLineRow[] = dong.map((d, i) => ({
          index: i + 1,
          sku: d.sku,
          quantity: qty(d.quantity),
          unitPrice: amount(d.unitPrice),
          vatPercent: d.vatPercent === null ? t("notAvailable") : qty(d.vatPercent),
          amount: amount(d.amount),
          imeiSerials: d.imeiSerials ?? t("notAvailable"),
        }));

        const footerRows: PrintLineRow[] = [
          {
            index: "",
            sku: t("print.total"),
            quantity: qty(sumQuantity(dong)),
            unitPrice: "",
            vatPercent: "",
            amount: amount(phieu.totalAmount),
            imeiSerials: "",
          },
          {
            index: "",
            sku: "",
            quantity: "",
            unitPrice: t("print.vatTotal"),
            vatPercent: amount(phieu.totalVat),
            amount: "",
            imeiSerials: "",
          },
          {
            index: "",
            sku: "",
            quantity: "",
            unitPrice: t("print.paymentTotal"),
            vatPercent: amount(phieu.totalPayment),
            amount: "",
            imeiSerials: "",
          },
        ];

        const loaiPhieu = TYPE_LABEL[phieu.type] ?? t("print.unknownType");

        return (
          <PrintTemplate key={phieu.id} width="a4">
            <PrintTemplate.Header
              title={t("print.stockTitle", { type: loaiPhieu.toUpperCase() })}
              subtitle={t("print.headerMeta", {
                number: phieu.number,
                date: dateTime(phieu.occurredAtUtc),
                status: trangThai(phieu.status),
              })}
            />

            <PrintTemplate.Meta
              columns={2}
              items={[
                { label: t("print.warehouse"), value: tenKho(phieu.warehouseId) },
                {
                  label: t("print.direction"),
                  value: phieu.direction
                    ? (DIRECTION_LABEL[phieu.direction] ?? phieu.direction)
                    : t("print.noDirection"),
                },
                {
                  label: t("print.toWarehouse"),
                  value: phieu.toWarehouseId ? tenKho(phieu.toWarehouseId) : t("notAvailable"),
                },
                { label: t("print.mode"), value: modeLabel(phieu.mode) },
                {
                  label: t("print.counterparty"),
                  value: phieu.counterpartyType
                    ? (COUNTERPARTY_LABEL[phieu.counterpartyType] ?? phieu.counterpartyType)
                    : t("notAvailable"),
                },
                { label: t("print.note"), value: phieu.note ?? t("notAvailable") },
              ]}
            />

            <PrintTemplate.Lines
              columns={cot}
              rows={rows}
              footerRows={footerRows}
              labels={{ empty: t("print.noLines") }}
            />

            <PrintTemplate.Signatures
              roles={[
                t("print.signaturePreparer"),
                t("print.signatureDeliverer"),
                t("print.signatureStorekeeper"),
              ]}
            />

            <PrintTemplate.Footer>
              {t.rich("print.stockFooter", {
                b: (chunks) => <b>{chunks}</b>,
              })}
            </PrintTemplate.Footer>
          </PrintTemplate>
        );
      })}
    </PrintPreview>
  );
}
