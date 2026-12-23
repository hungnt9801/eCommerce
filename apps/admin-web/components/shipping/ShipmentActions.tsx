"use client";

import { useEffect, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Dialog } from "@ecommerce/ui/primitives/Dialog";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";

import { MaTraCuu } from "./MaTraCuu";
import { guiHuyVanDon, guiTaoVanDon, khoaLoiVanDon, type KetQuaVanDon } from "@/lib/shipping";

type Loi = Extract<KetQuaVanDon, { kieu: "loi" }>;
type Dich = ReturnType<typeof useTranslations>;

/** Thông điệp lỗi hiển thị: mã `0101…0113` → khoá i18n (nội suy từ `error.data`); `403` không mã → quyền; còn lại → chung. */
function thongDiepLoi(t: Dich, loi: Loi, dash: string): string {
  const khoa = khoaLoiVanDon(loi.maLoi);
  if (khoa) {
    const d = loi.duLieu;
    return t(`errors.${khoa}`, {
      provider: d.provider ?? dash,
      reason: d.reason ?? dash,
      n: d.n ?? dash,
      from: d.from ?? dash,
      to: d.to ?? dash,
    });
  }
  if (loi.status === 403) return t("errors.forbidden");
  return loi.thongDiep || t("errors.generic");
}

/** Hẹn re-render lành tính trong lúc `router.refresh()` còn pending — workaround React issue 37805 (xem `OrderActions`). */
export function useNhipRefresh() {
  const [, setNhip] = useState(0);
  const hen = useRef<ReturnType<typeof setTimeout>[]>([]);
  useEffect(
    () => () => {
      for (const id of hen.current) clearTimeout(id);
    },
    [],
  );
  return () => {
    for (const id of hen.current) clearTimeout(id);
    hen.current = [setTimeout(() => setNhip((n) => n + 1), 1000), setTimeout(() => setNhip((n) => n + 1), 2500)];
  };
}

function KhoiLoi({ t, loi, dash }: { t: Dich; loi: Loi; dash: string }) {
  return (
    <Alert tone="danger" data-testid="shipment-error">
      <div>{thongDiepLoi(t, loi, dash)}</div>
      {loi.maLoi && (
        <div className="tabular text-[11px]">
          {t("errors.withCode", { code: loi.maLoi })}
        </div>
      )}
      <MaTraCuu
        label={loi.correlationId ? t("errors.correlation", { id: loi.correlationId }) : null}
        testId="shipment-error-correlation"
      />
    </Alert>
  );
}

/**
 * **Nút "Tạo vận đơn"** (SRS §10) — vô hiệu khi đơn đã có `Shipment` hiệu lực (`daCoVanDon`, A5). Có thể chờ tới
 * p99 ~12 s (NFR-002) ⇒ spinner. 🔒 Chống bấm lặp 2 lớp: `disabled` + cờ single-flight (`useRef`) — hai lần bấm
 * liên tiếp chỉ đi **một** request; server vẫn idempotent (A5/unique index). Ẩn nút ≠ kiểm quyền (F6): server kiểm.
 */
export function CreateShipmentButton({ orderId, daCoVanDon }: { orderId: string; daCoVanDon: boolean }) {
  const router = useRouter();
  const t = useTranslations("common.shipping");
  const dash = useTranslations("common")("notAvailable");
  const [dangGoi, setDangGoi] = useState(false);
  const [loi, setLoi] = useState<Loi | null>(null);
  const baoDangGoi = useRef(false);
  const nhipRefresh = useNhipRefresh();

  async function tao() {
    if (baoDangGoi.current) return;
    baoDangGoi.current = true;
    setDangGoi(true);
    setLoi(null);

    try {
      const kq = await guiTaoVanDon(orderId);
      if (kq.kieu === "loi") {
        setLoi(kq);
        return;
      }
      router.refresh();
      nhipRefresh();
    } finally {
      baoDangGoi.current = false;
      setDangGoi(false);
    }
  }

  return (
    <div className="space-y-2">
      <Button
        type="button"
        variant="primary"
        disabled={daCoVanDon || dangGoi}
        loading={dangGoi}
        labels={{ loading: t("creating") }}
        onClick={tao}
        data-testid="shipment-create"
      >
        {t("create")}
      </Button>
      {dangGoi && (
        <p className="text-[11px]" style={{ color: "var(--text-muted)" }} data-testid="shipment-create-wait">
          {t("createWait")}
        </p>
      )}
      {daCoVanDon && (
        <p className="text-[11px]" style={{ color: "var(--text-muted)" }} data-testid="shipment-create-disabled-hint">
          {t("createDisabled")}
        </p>
      )}
      {loi && <KhoiLoi t={t} loi={loi} dash={dash} />}
    </div>
  );
}

/**
 * **Nút "Huỷ vận đơn"** + hộp thoại (SRS §10). `coTheHuy` = `ShipmentDto.canCancel` do **server** tính (D-520) — FE
 * **không** tự suy từ `status`; `false` ⇒ nút vô hiệu kèm giải thích (không để người dùng gặp `0105` khó hiểu). Cờ chỉ là
 * gợi ý lúc đọc: sự kiện hãng đến sau ⇒ server vẫn NÉM `0105` và hộp thoại hiện thông điệp đó. `reason` **bắt buộc**.
 */
export function CancelShipmentButton({ shipmentId, coTheHuy }: { shipmentId: string; coTheHuy: boolean }) {
  const router = useRouter();
  const t = useTranslations("common.shipping");
  const dash = useTranslations("common")("notAvailable");
  const [mo, setMo] = useState(false);
  const [lyDo, setLyDo] = useState("");
  const [daChamVaoLyDo, setDaCham] = useState(false);
  const [dangGoi, setDangGoi] = useState(false);
  const [loi, setLoi] = useState<Loi | null>(null);
  const baoDangGoi = useRef(false);
  const nhipRefresh = useNhipRefresh();

  const thieuLyDo = lyDo.trim().length === 0;

  function dong(open: boolean) {
    if (dangGoi) return;
    setMo(open);
    if (!open) {
      setLyDo("");
      setDaCham(false);
      setLoi(null);
    }
  }

  async function huy() {
    setDaCham(true);
    if (thieuLyDo || baoDangGoi.current) return;
    baoDangGoi.current = true;
    setDangGoi(true);
    setLoi(null);

    try {
      const kq = await guiHuyVanDon(shipmentId, lyDo);
      if (kq.kieu === "loi") {
        setLoi(kq);
        return;
      }
      setMo(false);
      setLyDo("");
      setDaCham(false);
      router.refresh();
      nhipRefresh();
    } finally {
      baoDangGoi.current = false;
      setDangGoi(false);
    }
  }

  return (
    <div className="space-y-2">
      <Button
        type="button"
        variant="secondary"
        disabled={!coTheHuy}
        onClick={() => setMo(true)}
        data-testid="shipment-cancel"
      >
        {t("cancel")}
      </Button>
      {!coTheHuy && (
        <p className="text-[11px]" style={{ color: "var(--text-muted)" }} data-testid="shipment-cancel-disabled-hint">
          {t("cancelDisabled")}
        </p>
      )}

      <Dialog
        open={mo}
        onOpenChange={dong}
        dismissible={!dangGoi}
        title={t("cancelTitle")}
        description={t("cancelDescription")}
        labels={{ close: t("close") }}
        size="sm"
        data-testid="shipment-cancel-dialog"
        footer={
          <>
            <Button type="button" variant="secondary" disabled={dangGoi} onClick={() => dong(false)}>
              {t("cancelDismiss")}
            </Button>
            <Button
              type="button"
              variant="danger"
              disabled={dangGoi}
              loading={dangGoi}
              labels={{ loading: t("cancelling") }}
              onClick={huy}
              data-testid="shipment-cancel-confirm"
            >
              {t("cancelConfirm")}
            </Button>
          </>
        }
      >
        <div className="space-y-2">
          <FormField
            label={t("cancelReason")}
            htmlFor="shipment-cancel-reason"
            error={daChamVaoLyDo && thieuLyDo ? t("cancelReasonRequired") : undefined}
          >
            <Textarea
              id="shipment-cancel-reason"
              value={lyDo}
              onChange={(e) => setLyDo(e.target.value)}
              invalid={daChamVaoLyDo && thieuLyDo}
              required
              maxLength={500}
              disabled={dangGoi}
              data-testid="shipment-cancel-reason"
            />
          </FormField>
          {loi && <KhoiLoi t={t} loi={loi} dash={dash} />}
        </div>
      </Dialog>
    </div>
  );
}
