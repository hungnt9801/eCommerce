import { Suspense } from "react";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { Skeleton } from "@ecommerce/ui/primitives/Skeleton";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import { dateTime, int, money } from "@/lib/format";
import {
  DUONG_DAN_API_VAN_DON,
  QUYEN_VAN_DON,
  chenhLechPhi,
  chonVanDonHienHanh,
  coVanDonHieuLuc,
  type ShipmentCreateAttemptDto,
  type ShipmentDto,
  type ShipmentEventDto,
  type ShipmentStatus,
  type ShippingPage,
} from "@/lib/shipping";
import { khoaNguonTrangThai } from "@/lib/shipping-events";
import { CodPanel, CodPanelSkeleton } from "./CodPanel";
import { MaTraCuu } from "./MaTraCuu";
import { CancelShipmentButton, CreateShipmentButton } from "./ShipmentActions";
import { ShipmentAttempts, ShipmentAttemptsError } from "./ShipmentAttempts";
import { ShipmentEvents, ShipmentEventsError } from "./ShipmentEvents";

type BadgeTone = "neutral" | "success" | "warning" | "danger" | "info" | "primary";

/** Màu chỉ để phân biệt nhanh — nghĩa nằm ở **chữ** của nhãn (không dựa vào màu). */
const TONE: Record<ShipmentStatus, BadgeTone> = {
  0: "primary", // Created
  1: "primary", // PickedUp
  2: "primary", // InTransit
  3: "primary", // OutForDelivery
  4: "warning", // DeliveryFailed
  5: "warning", // Redelivery
  6: "warning", // Returning
  7: "success", // Delivered
  8: "neutral", // Returned
  9: "neutral", // Cancelled
  10: "neutral", // Draft
  11: "info", // Submitting
  12: "danger", // SubmitFailed
};

/** Skeleton **loading** của tab Vận đơn (`<Suspense fallback>` ở trang chi tiết). Không phải empty, không phải error. */
export function ShipmentPanelSkeleton({ label }: { label: string }) {
  return (
    <Card className="space-y-3" role="status" aria-label={label} data-testid="shipment-loading">
      <Skeleton width="30%" height={16} />
      <Skeleton width="100%" height={14} />
      <Skeleton width="80%" height={14} />
      <Skeleton width="60%" height={14} />
    </Card>
  );
}

function moTaLoi(e: unknown, fallback: string): { text: string; code: string | null; correlationId: string | null } {
  if (e instanceof ApiError) {
    return { text: e.message, code: e.code ?? `HTTP ${e.status}`, correlationId: e.correlationId };
  }
  return { text: fallback, code: null, correlationId: null };
}

/**
 * **Khối vận đơn của đơn** (SRS `SHP-001` §10) — server component: đọc `ShipmentDto` + `ShipmentCreateAttemptDto`
 * qua BFF (token server-side), quyền theo `getGrantedPermissions` (F6: ẩn nút ≠ kiểm quyền — server vẫn kiểm).
 *
 * 📌 Ba trạng thái: loading = `ShipmentPanelSkeleton` · **empty** (chưa từng tạo) = hướng dẫn kiểm tra cấu hình hãng,
 * KHÔNG phải bảng trống · error = `ErrorState` + mã + nút thử lại.
 * 🚨 Ô COD trong khối này **chỉ đọc** (đổi COD ở khối Tiền thu hộ — `CodPanel`, `SHP-003`); phí hãng báo **không** bị tự sửa (E8: hiện cả hai + badge vàng).
 */
export async function OrderShipmentPanel({ orderId, retryHref }: { orderId: string; retryHref: string }) {
  const t = await getTranslations("common.shipping");
  const tc = await getTranslations("common");
  const dash = tc("notAvailable");

  const granted = await getGrantedPermissions(Object.values(QUYEN_VAN_DON));

  if (!granted.has(QUYEN_VAN_DON.view)) {
    return (
      <Alert tone="info" data-testid="shipment-view-denied">
        {t("viewDenied")}
      </Alert>
    );
  }

  let danhSach: ShipmentDto[] = [];
  try {
    const trang = await apiGet<ShippingPage<ShipmentDto>>(
      `${DUONG_DAN_API_VAN_DON}/shipments?OrderId=${encodeURIComponent(orderId)}&MaxResultCount=50`,
    );
    danhSach = trang.items ?? [];
  } catch (e) {
    const loi = moTaLoi(e, t("network"));
    return (
      <div className="space-y-2" data-testid="shipment-error">
        <ErrorState title={t("loadError")} description={loi.text} code={loi.code ?? undefined} />
        <MaTraCuu
          label={loi.correlationId ? t("errors.correlation", { id: loi.correlationId }) : null}
          testId="shipment-error-correlation"
        />
        <Button asChild variant="secondary">
          <Link href={retryHref} data-testid="shipment-retry">
            {tc("retry")}
          </Link>
        </Button>
      </div>
    );
  }

  const hienHanh = chonVanDonHienHanh(danhSach);
  const coQuyenTao = granted.has(QUYEN_VAN_DON.create);

  // ── EMPTY: chưa từng tạo — thường là lỗi CẤU HÌNH hãng, không phải "chưa có đơn" ──────────────────────
  if (hienHanh === null) {
    return (
      <Card className="space-y-2" data-testid="shipment-empty">
        <EmptyState
          title={t("empty.title")}
          description={t("empty.description")}
          action={coQuyenTao ? <CreateShipmentButton orderId={orderId} daCoVanDon={false} /> : undefined}
        />
        <ul className="list-disc pl-8 text-[12px]" data-testid="shipment-empty-checklist">
          <li>{t("empty.checkEnabled")}</li>
          <li>{t("empty.checkConfigKey")}</li>
          <li>{t("empty.checkLive")}</li>
        </ul>
      </Card>
    );
  }

  // ── Lịch sử gọi hãng (append-only) — lỗi riêng không làm sập cả khối ─────────────────────────────────
  let lanGoi: ShipmentCreateAttemptDto[] = [];
  let loiLanGoi: string | null = null;
  let maTraCuuLanGoi: string | null = null;
  try {
    const trang = await apiGet<ShippingPage<ShipmentCreateAttemptDto>>(
      `${DUONG_DAN_API_VAN_DON}/shipments/${encodeURIComponent(hienHanh.id ?? "")}/create-attempts`,
    );
    lanGoi = trang.items ?? [];
  } catch (e) {
    const m = moTaLoi(e, t("network"));
    loiLanGoi = m.code ?? t("network");
    maTraCuuLanGoi = m.correlationId;
  }

  // ── Sự kiện từ hãng (SHP-002, D-537 (ii)) — chỉ đọc; chưa có mã hãng ⇒ KHÔNG gọi API; lỗi riêng không sập panel ──
  const coMaHang = Boolean(hienHanh.providerTrackingCode);
  let suKien: ShipmentEventDto[] = [];
  let loiSuKien: string | null = null;
  let maTraCuuSuKien: string | null = null;
  if (coMaHang) {
    try {
      const trang = await apiGet<ShippingPage<ShipmentEventDto>>(
        `${DUONG_DAN_API_VAN_DON}/shipments/${encodeURIComponent(hienHanh.id ?? "")}/events?MaxResultCount=100`,
      );
      suKien = trang.items ?? [];
    } catch (e) {
      const m = moTaLoi(e, t("network"));
      loiSuKien = m.code ?? t("network");
      maTraCuuSuKien = m.correlationId;
    }
  }

  const chenh = chenhLechPhi(hienHanh.shippingFee, hienHanh.estimatedShippingFee);
  const tien = (so: number | null | undefined, donVi: string | null | undefined) =>
    so === null || so === undefined ? dash : `${money(so)}${donVi ? ` ${donVi}` : ""}`;
  const trangThai = hienHanh.status ?? 0;

  return (
    <div className="space-y-3" data-testid="shipment-panel">
      <Card className="space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="flex items-center gap-2 text-[13px] font-semibold">
            {t("title")}
            <Badge tone={TONE[trangThai] ?? "neutral"} data-testid="shipment-status">
              {t(`status.${trangThai}`)}
            </Badge>
          </h2>
          <span className="text-[11px] tabular" style={{ color: "var(--text-muted)" }}>
            {t("generation", { n: String(hienHanh.generation ?? 1), total: String(danhSach.length) })}
          </span>
        </div>

        <DescriptionList columns={2}>
          <DescriptionItem term={t("fields.tracking")}>
            <span data-testid="shipment-tracking">{hienHanh.providerTrackingCode ?? dash}</span>
          </DescriptionItem>
          <DescriptionItem term={t("fields.carrier")}>{hienHanh.providerCode ?? dash}</DescriptionItem>
          <DescriptionItem term={t("fields.statusSource")}>
            <span data-testid="shipment-status-source">{t(`source.${khoaNguonTrangThai(hienHanh.statusSource)}`)}</span>
          </DescriptionItem>
          <DescriptionItem term={t("fields.weight")} numeric>
            {hienHanh.totalWeightGrams === null || hienHanh.totalWeightGrams === undefined
              ? dash
              : t("weightGram", { value: int(hienHanh.totalWeightGrams) })}
          </DescriptionItem>
          <DescriptionItem term={t("fields.createdAt")}>{dateTime(hienHanh.createdAtUtc ?? null)}</DescriptionItem>

          <DescriptionItem term={t("fields.fee")} numeric>
            <div className="flex flex-wrap items-center gap-2" data-testid="shipment-fee">
              {hienHanh.shippingFee !== null && hienHanh.shippingFee !== undefined ? (
                <span data-testid="shipment-fee-actual">
                  {t("fee.actual", { amount: tien(hienHanh.shippingFee, hienHanh.shippingFeeCurrency) })}
                </span>
              ) : null}
              {chenh || hienHanh.shippingFee === null || hienHanh.shippingFee === undefined ? (
                <span data-testid="shipment-fee-estimated" style={{ color: "var(--text-muted-strong)" }}>
                  {t("fee.estimated", { amount: tien(hienHanh.estimatedShippingFee, hienHanh.shippingFeeCurrency) })}
                </span>
              ) : null}
              {chenh ? (
                <Badge tone="warning" data-testid="shipment-fee-diff">
                  {t(chenh.huong === "cao" ? "fee.higher" : "fee.lower", { amount: money(chenh.soTien) })}
                </Badge>
              ) : null}
            </div>
            <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
              {t("fee.estimateNote")}
            </div>
          </DescriptionItem>

          <DescriptionItem term={t("fields.cod")} numeric>
            <span data-testid="shipment-cod">{tien(hienHanh.codAmount, hienHanh.codCurrency)}</span>
            <div className="text-[11px]" style={{ color: "var(--text-muted)" }} data-testid="shipment-cod-note">
              {t("codNote")}
            </div>
          </DescriptionItem>
        </DescriptionList>

        {hienHanh.failureCode || hienHanh.failureReason ? (
          <Alert tone="warning" data-testid="shipment-failure">
            {hienHanh.failureReason ?? ""} {hienHanh.failureCode ? <code>{hienHanh.failureCode}</code> : null}
          </Alert>
        ) : null}

        <div className="flex flex-wrap items-start gap-4 border-t pt-3" style={{ borderColor: "var(--border)" }}>
          {coQuyenTao ? (
            <CreateShipmentButton orderId={orderId} daCoVanDon={coVanDonHieuLuc(hienHanh)} />
          ) : null}
          {granted.has(QUYEN_VAN_DON.cancel) && coVanDonHieuLuc(hienHanh) ? (
            <CancelShipmentButton shipmentId={hienHanh.id ?? ""} coTheHuy={hienHanh.canCancel === true} />
          ) : null}
        </div>
      </Card>

      <Suspense fallback={<CodPanelSkeleton label={tc("loading")} />}>
        <CodPanel shipmentId={hienHanh.id ?? ""} coMaHang={coMaHang} retryHref={retryHref} />
      </Suspense>

      <Card>
        {loiLanGoi !== null ? (
          <ShipmentAttemptsError detail={loiLanGoi} correlationId={maTraCuuLanGoi} />
        ) : (
          <ShipmentAttempts items={lanGoi} />
        )}
      </Card>

      <Card>
        {loiSuKien !== null ? (
          <ShipmentEventsError detail={loiSuKien} correlationId={maTraCuuSuKien} retryHref={retryHref} />
        ) : (
          <ShipmentEvents items={suKien} coMaHang={coMaHang} />
        )}
      </Card>
    </div>
  );
}
