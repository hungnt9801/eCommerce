"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Timeline, type TimelineItem, type TimelineLabels } from "@ecommerce/ui/patterns/Timeline";

import { khoaSuKien, mocSuKien, sapXepSuKienMoiNhatTruoc, toneSuKien } from "@/lib/shipping-events";
import type { ShipmentEventDto } from "@/lib/shipping";
import { MaTraCuu } from "./MaTraCuu";

/**
 * **"Sự kiện từ hãng"** — timeline **CHỈ ĐỌC** của vận đơn (`SHP-002` §10, `D-537` (ii)): sổ `ShipmentEvent` append-only
 * ⇒ **không** có nút Sửa/Xoá. Mới nhất trước. Rỗng là empty (không phải error). Dòng `PendingConfirmation` (vàng, "chờ đối
 * soát xác nhận") và `IgnoredStale` (xanh dương, "tin cũ — bỏ qua") **khác màu**; `Rejected` kèm mã lỗi.
 */
export function ShipmentEvents({ items, coMaHang }: { items: ShipmentEventDto[]; coMaHang: boolean }) {
  const t = useTranslations("common.shipping");
  const tc = useTranslations("common");

  const timeline: TimelineItem[] = sapXepSuKienMoiNhatTruoc(items).map((e, i) => {
    const khoa = khoaSuKien(e.status);
    const trangThai = e.mappedStatus === null || e.mappedStatus === undefined ? null : t(`status.${e.mappedStatus}`);
    const tieuDe =
      khoa === "pendingConfirmation"
        ? trangThai
          ? t("events.kind.pendingConfirmation", { status: trangThai })
          : t("events.kind.pendingConfirmationNoStatus")
        : t(`events.kind.${khoa}`);
    return {
      id: e.id ?? `${i}`,
      time: mocSuKien(e),
      tone: toneSuKien(khoa),
      title: <span data-testid={`shipment-event-${khoa}`}>{tieuDe}</span>,
      description: (
        <>
          {khoa !== "pendingConfirmation" && trangThai ? <>{trangThai}</> : null}
          {e.providerStatusCode ? (
            <>
              {khoa !== "pendingConfirmation" && trangThai ? " · " : null}
              {t("events.providerCode")} <code>{e.providerStatusCode}</code>
            </>
          ) : null}
          {e.failureCode ? (
            <>
              {" · "}
              <code data-testid="shipment-event-failure-code">{e.failureCode}</code>
            </>
          ) : null}
          {khoa === "ignoredStale" ? (
            <span data-testid="shipment-event-stale-note" style={{ color: "var(--text-muted)" }}>
              {" · "}
              {t("events.staleNote")}
            </span>
          ) : null}
          {khoa === "pendingConfirmation" ? (
            <span data-testid="shipment-event-pending-note" style={{ color: "var(--text-muted)" }}>
              {" · "}
              {t("events.pendingNote")}
            </span>
          ) : null}
        </>
      ),
    };
  });

  const labels: TimelineLabels = {
    empty: coMaHang ? t("events.empty") : t("events.noTracking"),
    loadMore: t("events.loadMore"),
    retry: tc("retry"),
    error: t("events.error"),
    loading: tc("loading"),
    tone: (tone) => t(`attempt.tone.${tone}`),
  };

  return (
    <div className="space-y-2" data-testid="shipment-events">
      <h3 className="text-[13px] font-semibold">{t("events.title")}</h3>
      <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
        {t("events.readonly")}
      </p>
      <Timeline items={timeline} labels={labels} />
    </div>
  );
}

/** Lỗi tải riêng timeline sự kiện — không làm sập khối vận đơn đã đọc được; thử lại = tải lại trang (liên kết, không ghi). */
export function ShipmentEventsError({
  detail,
  correlationId = null,
  retryHref,
}: {
  detail: string;
  correlationId?: string | null;
  retryHref: string;
}) {
  const t = useTranslations("common.shipping");
  const tc = useTranslations("common");
  return (
    <Alert tone="danger" data-testid="shipment-events-error">
      {t("events.error")} {detail}
      <MaTraCuu
        label={correlationId ? t("errors.correlation", { id: correlationId }) : null}
        testId="shipment-events-error-correlation"
      />
      <div className="mt-2">
        <Button asChild variant="secondary">
          <Link href={retryHref} data-testid="shipment-events-retry">
            {tc("retry")}
          </Link>
        </Button>
      </div>
    </Alert>
  );
}
