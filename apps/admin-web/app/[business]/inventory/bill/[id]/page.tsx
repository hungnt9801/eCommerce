import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { DetailLayout } from "@ecommerce/ui/patterns/DetailLayout";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, apiGetSafe } from "@/lib/api";
import { amount, dateTime, qty } from "@/lib/format";
import {
  COUNTERPARTY_LABEL,
  DIRECTION_LABEL,
  STATUS_LABEL,
  TYPE_LABEL,
  balanceQueryString,
  modeLabel,
  toBalance,
  toBill,
  toLine,
  toPage,
  type Balance,
  type Bill,
  type StockBalanceDto,
  type StockDocumentDto,
  type StockDocumentLineDto,
  type WarehouseDto,
} from "@/lib/stock";
import {
  BalancesTable,
  BillLinesTable,
  type BillLineStock,
} from "@/components/inventory/BalancesTable";
import { BillActions } from "@/components/inventory/BillActions";

/** Số phiếu có thể có rất nhiều dòng — chặn trần truy vấn tồn để trang không bắn hàng trăm request. */
const TOI_DA_SKU_TON = 20;

const TRANG_THAI_TONE: Record<string, "neutral" | "success" | "danger"> = {
  Draft: "neutral",
  Posted: "success",
  Cancelled: "danger",
};

/**
 * **Màn #9 — Chi tiết phiếu kho** (`/{business}/inventory/bill/[id]`) — thân màn dùng pattern T2
 * (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 3, BR-11/BR-12/BR-15/BR-20):
 * `Breadcrumb` (qua `PageHeader`) + `PageHeader` + `DetailLayout` + `DescriptionList` +
 * `DataTable` (dòng hàng + tồn kho qua `BillLinesTable`/`BalancesTable`) + `BillActions` (T3 ở app) +
 * `Badge` (trạng thái/chiều) + `Alert` (trạng thái phiếu).
 *
 * 🔒 D5/D6: heading = **số phiếu**, nút **"Ghi sổ phiếu"**, `data-testid` cũ và **mọi lời gọi API**
 *    (`/stock/bills/{id}`, `/stock/bills/{id}/lines`, `/stock/balances`) **giữ nguyên**; chỉ đổi lớp
 *    trình bày. Trang **không có query** ⇒ URL/tham số không đổi. Thêm `data-testid="bill-detail"`.
 * 🔒 Chuỗi qua `next-intl` (`common.inventoryBillDetail`); `vi` giữ nguyên văn (0 pixel ngoài §7.2).
 */
export default async function StockBillDetailPage({
  params,
}: {
  params: Promise<{ business: string; id: string }>;
}) {
  const { business, id } = await params;
  const t = await getTranslations("common.inventoryBillDetail");

  let loi: string | null = null;
  let phieu: Bill | null = null;

  try {
    phieu = toBill(await apiGet<StockDocumentDto>(`/api/v1/stock/bills/${id}`));
  } catch (e) {
    loi =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : t("loadError.unknown");
  }

  if (!phieu) {
    return (
      <div className="space-y-3" data-testid="bill-detail">
        <PageHeader
          title={t("page.breadcrumbCurrent")}
          breadcrumb={[
            { label: t("page.breadcrumbList"), href: `/${business}/inventory/bill` },
            { label: t("page.breadcrumbCurrent") },
          ]}
          labels={{ breadcrumb: t("page.breadcrumbAria"), back: t("page.back") }}
        />

        <ErrorState
          title={t("loadError.title")}
          description={t("loadError.description", { reason: loi ?? t("loadError.unknown") })}
        />

        <Button asChild variant="secondary" style={{ paddingInline: "14px" }}>
          <Link href={`/${business}/inventory/bill`}>{t("loadError.back")}</Link>
        </Button>
      </div>
    );
  }

  const [dsDongRaw, khoRaw] = await Promise.all([
    apiGetSafe<StockDocumentLineDto[]>(`/api/v1/stock/bills/${id}/lines`, []),
    apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []),
  ]);

  const dong = dsDongRaw.map(toLine);
  const khoTheoId = new Map(khoRaw.map((k) => [k.id, k]));
  const tenKho = (warehouseId: string | null): string => {
    if (!warehouseId) return "—";
    const kho = khoTheoId.get(warehouseId);
    return kho ? `${kho.code} — ${kho.name}` : `${warehouseId.slice(0, 8)}…`;
  };

  // Tồn hiện tại của từng SKU trong phiếu — **một request / SKU** (API lọc theo `sku`), có trần.
  const skus = Array.from(new Set(dong.map((d) => d.sku))).slice(0, TOI_DA_SKU_TON);
  const tonTheoDong = await Promise.all(
    skus.map((sku) =>
      apiGetSafe<{ items?: StockBalanceDto[] | null }>(`/api/v1/stock/balances?${balanceQueryString({ sku, pageSize: 50 })}`, {
        items: [],
      }),
    ),
  );

  const tonTatCa: Balance[] = tonTheoDong.flatMap((trang) => toPage<StockBalanceDto>(trang).items.map(toBalance));

  // `Record` (không phải `Map`) để qua được biên server → client của `BillLinesTable`.
  const tonTheoKhoVaSku: Record<string, BillLineStock> = Object.fromEntries(
    tonTatCa.map((row) => [
      `${row.warehouseId}|${row.sku}`,
      { onHand: row.onHand, reserved: row.reserved, available: row.available },
    ]),
  );

  const hanhDong =
    phieu.status === "Draft"
      ? t("status.draft")
      : phieu.status === "Posted"
        ? t("status.posted")
        : t("status.cancelled");

  const statusTone = TRANG_THAI_TONE[phieu.status] ?? "neutral";
  const directionTone: "neutral" | "success" | "warning" = !phieu.direction
    ? "neutral"
    : phieu.direction === "In"
      ? "success"
      : "warning";
  const directionText = phieu.direction
    ? (DIRECTION_LABEL[phieu.direction] ?? phieu.direction)
    : t("direction.none");
  const alertTone = phieu.status === "Posted" ? "success" : phieu.status === "Cancelled" ? "danger" : "info";

  return (
    <div className="space-y-3" data-testid="bill-detail">
      <PageHeader
        title={phieu.number}
        breadcrumb={[
          { label: t("page.breadcrumbList"), href: `/${business}/inventory/bill` },
          { label: phieu.number },
        ]}
        description={
          <span className="flex items-center gap-2">
            <Badge tone={statusTone}>{STATUS_LABEL[phieu.status] ?? phieu.status}</Badge>
            <Badge tone={directionTone}>{directionText}</Badge>
          </span>
        }
        labels={{ breadcrumb: t("page.breadcrumbAria"), back: t("page.back") }}
      />

      <Alert tone={alertTone}>{hanhDong}</Alert>

      <DetailLayout
        main={
          <Card className="space-y-3">
            <h2 className="text-[15px] font-semibold">{t("info.title")}</h2>

            <DescriptionList columns={2}>
              <DescriptionItem term={t("info.type")}>{TYPE_LABEL[phieu.type] ?? phieu.type}</DescriptionItem>
              <DescriptionItem term={t("info.mode")}>{modeLabel(phieu.mode)}</DescriptionItem>
              <DescriptionItem term={t("info.warehouse")}>{tenKho(phieu.warehouseId)}</DescriptionItem>
              <DescriptionItem term={t("info.targetWarehouse")}>
                {phieu.toWarehouseId ? tenKho(phieu.toWarehouseId) : "—"}
              </DescriptionItem>
              <DescriptionItem term={t("info.date")}>{dateTime(phieu.occurredAtUtc)}</DescriptionItem>
              <DescriptionItem term={t("info.counterparty")}>
                {phieu.counterpartyType
                  ? (COUNTERPARTY_LABEL[phieu.counterpartyType] ?? phieu.counterpartyType)
                  : "—"}
              </DescriptionItem>
              <DescriptionItem term={t("info.source")}>
                {phieu.refType ? `${phieu.refType} · ${phieu.refId ?? ""}` : "—"}
              </DescriptionItem>
              <DescriptionItem term={t("info.idempotency")}>
                <span className="tabular text-[12px]" style={{ color: "var(--text-muted)" }}>
                  {phieu.idempotencyKey ?? "—"}
                </span>
              </DescriptionItem>
              <DescriptionItem term={t("info.discount")}>
                {phieu.discountAmount === null ? "—" : `${qty(phieu.discountAmount)} đ`}
              </DescriptionItem>
              <DescriptionItem term={t("info.paid")}>
                {phieu.paidAmount === null ? "—" : `${qty(phieu.paidAmount)} đ`}
              </DescriptionItem>
            </DescriptionList>

            {/* 💰 Tiền của phiếu — số do **server** tính (`TinhTienChungTu`), UI chỉ hiển thị. */}
            <div
              className="mt-3 grid grid-cols-3 gap-3 border-t pt-3 text-[13px]"
              style={{ borderColor: "var(--border)" }}
            >
              <div>
                <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
                  {t("money.total")}
                </div>
                <div className="tabular font-semibold">{amount(phieu.totalAmount)}</div>
              </div>
              <div>
                <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
                  {t("money.vat")}
                </div>
                <div className="tabular">{amount(phieu.totalVat)}</div>
              </div>
              <div>
                <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
                  {t("money.payment")}
                </div>
                <div className="tabular font-semibold">{amount(phieu.totalPayment)}</div>
              </div>
            </div>

            {phieu.totalAmount === null && (
              <p className="mt-2 text-[11px]" style={{ color: "var(--text-muted)" }}>
                {t("money.missingPrice")}
              </p>
            )}

            {phieu.note && (
              <div className="mt-3 text-[13px] px-3 py-2 rounded" style={{ background: "var(--bg-subtle)" }}>
                <span style={{ color: "var(--text-muted)" }}>{t("info.notePrefix")}</span>
                {phieu.note}
              </div>
            )}
          </Card>
        }
        rail={
          <Card className="space-y-2">
            <h2 className="text-[15px] font-semibold">{t("rail.title")}</h2>
            <BillActions billId={phieu.id} status={phieu.status} onDoneHref={`/${business}/inventory/bill`} />
            <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
              {t("rail.note")}
            </p>
          </Card>
        }
      />

      {/* ── Dòng phiếu ─────────────────────────────────────────────────────────────────────────── */}
      <BillLinesTable warehouseId={phieu.warehouseId} lines={dong} stock={tonTheoKhoVaSku} />

      <section className="space-y-2">
        <div className="flex items-baseline justify-between">
          <h2 className="text-[15px] font-semibold">{t("balances.title")}</h2>
          <span className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("balances.source")}
          </span>
        </div>

        <BalancesTable rows={tonTatCa} emptyText={t("balances.empty")} />
      </section>
    </div>
  );
}
