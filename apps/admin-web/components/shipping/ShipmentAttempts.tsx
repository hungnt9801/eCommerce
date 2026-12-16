"use client";

import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Timeline, type TimelineItem, type TimelineLabels, type TimelineTone } from "@ecommerce/ui/patterns/Timeline";

import { int } from "@/lib/format";
import { MaTraCuu } from "./MaTraCuu";
import type { ShipmentAttemptResult, ShipmentCreateAttemptDto } from "@/lib/shipping";

/** Màu theo kết quả — `DuplicateIgnored` (3) là `info` **riêng** để không bị đọc nhầm là lỗi (SRS §10). */
const TONE: Record<ShipmentAttemptResult, TimelineTone> = {
  0: "success", // Created
  1: "danger", // Rejected
  2: "warning", // TransientFailure
  3: "info", // DuplicateIgnored — KHÔNG phải lỗi
  4: "success", // Cancelled (hãng xác nhận huỷ)
};

/**
 * **"Lịch sử gọi hãng"** — timeline **CHỈ ĐỌC** (SRS §10): mọi `ShipmentCreateAttempt` (append-only) ⇒ **không** có
 * nút Sửa/Xoá. Mới nhất trước. Rỗng là empty, không phải error.
 */
export function ShipmentAttempts({ items }: { items: ShipmentCreateAttemptDto[] }) {
  const t = useTranslations("common.shipping");
  const tc = useTranslations("common");

  const sapXep = [...items].sort((a, b) => (b.attemptNo ?? 0) - (a.attemptNo ?? 0));

  const timeline: TimelineItem[] = sapXep.map((a) => {
    const ketQua = a.result ?? 0;
    return {
      id: a.id ?? `${a.attemptNo ?? 0}`,
      time: a.occurredAtUtc ?? "",
      tone: TONE[ketQua] ?? "info",
      title: (
        <span data-testid={`shipment-attempt-${ketQua}`}>
          {t("attempt.title", { no: String(a.attemptNo ?? 0), result: t(`attempt.result.${ketQua}`) })}
        </span>
      ),
      description: (
        <>
          {a.providerTrackingCode ? (
            <>
              {t("attempt.tracking")} <code>{a.providerTrackingCode}</code>
              {" · "}
            </>
          ) : null}
          {a.failureCode ? (
            <>
              <code>{a.failureCode}</code>
              {a.failureMessage ? ` ${a.failureMessage}` : ""}
              {" · "}
            </>
          ) : null}
          {t("attempt.duration", { ms: int(a.durationMs ?? 0) })}
          {a.correlationId ? (
            <>
              {" · "}
              {t("attempt.correlation")} <code>{a.correlationId}</code>
            </>
          ) : null}
          {ketQua === 3 ? (
            <span data-testid="shipment-attempt-duplicate-note" style={{ color: "var(--text-muted)" }}>
              {" · "}
              {t("attempt.duplicateNote")}
            </span>
          ) : null}
        </>
      ),
    };
  });

  const labels: TimelineLabels = {
    empty: t("attempt.empty"),
    loadMore: t("attempt.loadMore"),
    retry: tc("retry"),
    error: t("attempt.error"),
    loading: tc("loading"),
    tone: (tone) => t(`attempt.tone.${tone}`),
  };

  return (
    <div className="space-y-2" data-testid="shipment-attempts">
      <h3 className="text-[13px] font-semibold">{t("attempt.title2")}</h3>
      <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
        {t("attempt.readonly")}
      </p>
      <Timeline items={timeline} labels={labels} />
    </div>
  );
}

/** Lỗi tải riêng phần lịch sử gọi hãng — không làm sập khối vận đơn đã đọc được. */
export function ShipmentAttemptsError({ detail, correlationId = null }: { detail: string; correlationId?: string | null }) {
  const t = useTranslations("common.shipping");
  return (
    <Alert tone="danger" data-testid="shipment-attempts-error">
      {t("attempt.error")} {detail}
      <MaTraCuu
        label={correlationId ? t("errors.correlation", { id: correlationId }) : null}
        testId="shipment-attempts-error-correlation"
      />
    </Alert>
  );
}
