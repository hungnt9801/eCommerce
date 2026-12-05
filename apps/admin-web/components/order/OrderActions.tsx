"use client";

import { useEffect, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import {
  CANCEL_OPTIONS,
  REASON_OPTIONS,
  sortTransitions,
  type FulfillmentStatus,
  type OrderReasonCode,
  type OrderStatusDto,
} from "@/lib/order";

type KetQua = { ok: boolean; text: string; code?: string | null; canhBao?: string | null };

/**
 * **Đổi trạng thái + huỷ đơn** trên màn chi tiết (`04 §5` màn #11).
 *
 * 🚨 **BA ĐIỀU UI PHẢI TÔN TRỌNG (nếu không, người dùng mất niềm tin):**
 * 1. **Chỉ hiện bước ĐI TIẾP ĐƯỢC** — `allowedTransitions` do **server** trả (suy từ bảng cạnh state machine)
 *    ⇒ không có nút nào bấm vào rồi nhận `eCommerce:Order:0001`.
 * 2. **Gửi `expectedVersion`** — hai người cùng mở một đơn, người sau nhận **`0003`** và phải tải lại;
 *    UI hiện **mã** chứ không nói "lỗi 403" (xem `lib/api-error.ts`).
 * 3. **Huỷ là cửa RIÊNG** (quyền `Orders.Cancel`) và phải nêu **ai huỷ** + **lý do**; hàng đã rời kho thì
 *    API trả `0001` — UI nói rõ *"phải Trả hàng, không phải Huỷ"* thay vì để người dùng bấm lại.
 *
 * 📌 Kết quả trả về nói rõ **tác động kho** (`stockEffect`/`stockAffectedLines`): *"đã chốt 2 lượt giữ chỗ"* —
 * đây là câu trả lời cho *"tồn kho có đổi không"* mà không phải mở màn kho.
 *
 * 🔒 `UI-49`/`U49-2` (`09-chuyen-dot-2.md` §3.4, BR-08): **chỉ đổi lớp trình bày** sang `Card`/`Button`/
 *    `FormField`/`Select`/`Input`/`Alert` + token; giữ nguyên `goi()` + 2 endpoint, payload, single-flight
 *    `dangChay`, `sortTransitions`, `canCancel`/`isCancelled`.
 */
export function OrderActions({
  orderId,
  fulfillmentVersion,
  closureVersion,
  allowedTransitions,
  canCancel,
  isCancelled,
}: {
  orderId: string;
  fulfillmentVersion: number;
  closureVersion: number;
  allowedTransitions: readonly FulfillmentStatus[] | null | undefined;
  canCancel: boolean;
  isCancelled: boolean;
}) {
  const router = useRouter();
  const t = useTranslations("common.orders.actions");
  const te = useTranslations("common.orders.enums");
  const [dangChay, setDangChay] = useState<string | null>(null);
  const [ketQua, setKetQua] = useState<KetQua | null>(null);
  const [hienHuy, setHienHuy] = useState(false);
  const triggerHuyRef = useRef<HTMLButtonElement>(null);
  const panelHuyRef = useRef<HTMLDivElement>(null);
  const daMoPanelHuy = useRef(false);
  const [aiHuy, setAiHuy] = useState<FulfillmentStatus>(14);
  const [lyDo, setLyDo] = useState<OrderReasonCode | "">(1);
  const [ghiChu, setGhiChu] = useState("");

  // ⚠️ WORKAROUND — React issue 37805: "Transition never commits (RootSuspendedWithDelay)".
  //    Triệu chứng: sau một mutation, `router.refresh()` phát request RSC đã về 200 `text/x-component`
  //    nhưng transition KHÔNG commit — DOM đứng yên vô hạn (trace CI `47436595759`: từ 20,15 s đến 35 s
  //    không đổi, server không lỗi). `net::ERR_ABORTED` trên request RSC là red herring: nó xuất hiện ở
  //    cả lượt commit lẫn lượt kẹt.
  //    Vì sao cần tick MUỘN: state update ngay sau `router.refresh()` (chính là `setDangChay(null)` ở
  //    `finally`) chạy trước khi payload RSC về và render suspend, nên KHÔNG cứu được. Workaround reporter
  //    xác nhận là "bất kỳ state update lành tính nào trong lúc navigation còn pending sẽ cứu nó" — nên
  //    hẹn giờ ~1 s và ~2,5 s để phát một re-render đúng lúc transition còn treo.
  //    Giá trị `nhipRefresh` không được đọc; chỉ dùng để kích hoạt re-render. Xoá state/2 timer này khi
  //    React issue 37805 được vá ở bản Next/React dùng trong repo.
  const [, setNhipRefresh] = useState(0);
  const henGioRefresh = useRef<ReturnType<typeof setTimeout>[]>([]);

  // Dọn timer khi unmount để không setState sau unmount.
  useEffect(
    () => () => {
      for (const id of henGioRefresh.current) clearTimeout(id);
      henGioRefresh.current = [];
    },
    [],
  );

  /** Hẹn 2 nhịp re-render lành tính trong lúc transition `router.refresh()` còn pending (React issue 37805). */
  function nhipChoRefreshCommit() {
    for (const id of henGioRefresh.current) clearTimeout(id);
    henGioRefresh.current = [
      setTimeout(() => setNhipRefresh((n) => n + 1), 1000),
      setTimeout(() => setNhipRefresh((n) => n + 1), 2500),
    ];
  }

  // BR-08/§4.1: disclosure giữ trigger luôn hiện. Mở ⇒ đưa focus vào phần tử đầu panel
  // để trình đọc màn hình đọc đúng ngữ cảnh; đóng ⇒ trả focus về trigger (không rơi khỏi control).
  useEffect(() => {
    if (hienHuy) {
      const dauTien = panelHuyRef.current?.querySelector<HTMLElement>(
        "button, [href], input, select, textarea, [tabindex]:not([tabindex='-1'])",
      );
      (dauTien ?? panelHuyRef.current)?.focus();
    } else if (daMoPanelHuy.current) {
      triggerHuyRef.current?.focus();
    }
    daMoPanelHuy.current = hienHuy;
  }, [hienHuy]);

  const buoc = sortTransitions(allowedTransitions);

  async function goi(path: string, body: unknown, key: string, fallbackLabel: string) {
    setDangChay(key);
    setKetQua(null);

    try {
      const res = await fetch(`/api/proxy${path}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      const raw = await res.text();
      let du: unknown = null;
      try {
        du = raw.length > 0 ? JSON.parse(raw) : null;
      } catch {
        du = null;
      }

      if (!res.ok) {
        const loi = docLoiApi(du, res.status);
        setKetQua({ ok: false, text: loi.message, code: loi.code });
        return;
      }

      const kq = du as OrderStatusDto | null;
      const nhanMoi =
        kq && kq.fulfillmentStatus !== null && kq.fulfillmentStatus !== undefined
          ? te(`fulfillment.${kq.fulfillmentStatus}`)
          : fallbackLabel;
      const kho =
        kq && kq.stockEffect === "ChotGiuCho"
          ? ` ${t("stockChot", { count: String(kq.stockAffectedLines ?? 0) })}`
          : kq && kq.stockEffect === "NhapHangHoan"
            ? ` ${t("stockHoan", { count: String(kq.stockAffectedLines ?? 0) })}`
            : "";

      setKetQua({
        ok: true,
        text: t("done", { status: nhanMoi || fallbackLabel, stock: kho }),
        canhBao: kq?.warning ?? null,
      });

      setHienHuy(false);
      router.refresh();
      nhipChoRefreshCommit(); // React issue 37805 — xem chú thích ở khai báo state `setNhipRefresh`.
    } catch {
      setKetQua({ ok: false, text: t("bffError") });
    } finally {
      setDangChay(null);
    }
  }

  if (isCancelled) {
    return (
      <Alert tone="danger">
        {t.rich("cancelled", { b: (chunks) => <b>{chunks}</b> })}
      </Alert>
    );
  }

  return (
    <Card className="space-y-3">
      <div className="flex items-center justify-between">
        <h2 className="text-[13px] font-semibold">{t("title")}</h2>
        <span className="text-[11px] tabular" style={{ color: "var(--text-muted)" }}>
          {t("version", { version: String(fulfillmentVersion) })}
        </span>
      </div>

      {buoc.length === 0 ? (
        <p className="text-[12px]" style={{ color: "var(--text-muted)" }}>
          {t("noStep")}
        </p>
      ) : (
        <div className="flex flex-wrap gap-2">
          {buoc.map((den) => {
            const nhan = te(`fulfillment.${den}`);
            const laXuatKho = den === 1; // `Confirmed` ⇒ chốt giữ chỗ ⇒ xuất kho
            const laNhapKho = den === 8; // `Returned` ⇒ nhập hàng hoàn

            return (
              <Button
                key={den}
                type="button"
                variant={laXuatKho ? "primary" : "secondary"}
                disabled={dangChay !== null}
                loading={dangChay === String(den)}
                labels={{ loading: t("transitioning") }}
                onClick={() =>
                  goi(
                    `/v1/orders/${orderId}/transitions`,
                    {
                      toStatus: den,
                      expectedVersion: fulfillmentVersion,
                      reasonCode: `Chuyen_${den}`,
                      reasonText: laXuatKho
                        ? t("reasonConfirmed")
                        : laNhapKho
                          ? t("reasonReturned")
                          : null,
                    },
                    String(den),
                    nhan,
                  )
                }
              >
                {`→ ${nhan}`}
              </Button>
            );
          })}
        </div>
      )}

      {buoc.length > 0 && (
        <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
          {t.rich("hint", {
            b: (chunks) => <b>{chunks}</b>,
            code: (chunks) => <code>{chunks}</code>,
          })}
        </p>
      )}

      <div className="border-t pt-3" style={{ borderColor: "var(--border)" }}>
        {!canCancel ? (
          <p className="text-[12px]" style={{ color: "var(--text-muted)" }}>
            {t.rich("cannotCancel", { b: (chunks) => <b>{chunks}</b> })}
          </p>
        ) : (
          <>
            <Button
              ref={triggerHuyRef}
              type="button"
              variant="secondary"
              aria-expanded={hienHuy}
              aria-controls="order-cancel-panel"
              onClick={() => setHienHuy((dangMo) => !dangMo)}
              disabled={dangChay !== null}
            >
              {t("cancel")}
            </Button>

            {hienHuy && (
              <div
                ref={panelHuyRef}
                id="order-cancel-panel"
                role="group"
                aria-labelledby="order-cancel-title"
                tabIndex={-1}
                className="space-y-2 mt-2"
              >
                <h3 id="order-cancel-title" className="text-[12px] font-semibold">
                  {t("cancelPanelTitle")}
                </h3>

                <div className="grid grid-cols-2 gap-2">
                  <FormField label={t("cancelBy")} htmlFor="order-cancel-by">
                    <Select
                      value={String(aiHuy)}
                      onValueChange={(value) => setAiHuy(Number(value) as FulfillmentStatus)}
                    >
                      <SelectTrigger id="order-cancel-by" className="w-full">
                        <SelectValue />
                      </SelectTrigger>
                      <SelectContent>
                        {CANCEL_OPTIONS.map((o) => (
                          <SelectItem key={o.value} value={String(o.value)}>
                            {te(`fulfillment.${o.value}`)}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  </FormField>

                  <FormField label={t("cancelReason")} htmlFor="order-cancel-reason">
                    <Select
                      value={lyDo === "" ? "none" : String(lyDo)}
                      onValueChange={(value) =>
                        setLyDo(value === "none" ? "" : (Number(value) as OrderReasonCode))
                      }
                    >
                      <SelectTrigger id="order-cancel-reason" className="w-full">
                        <SelectValue />
                      </SelectTrigger>
                      <SelectContent>
                        <SelectItem value="none">{t("cancelNone")}</SelectItem>
                        {REASON_OPTIONS.map((o) => (
                          <SelectItem key={o.value} value={String(o.value)}>
                            {te(`reason.${o.value}`)}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  </FormField>
                </div>

                <FormField label={t("cancelNote")} htmlFor="order-cancel-note">
                  <Input
                    id="order-cancel-note"
                    value={ghiChu}
                    onChange={(e) => setGhiChu(e.target.value)}
                    className="w-full"
                  />
                </FormField>

                <div className="flex items-center gap-2">
                  <Button
                    type="button"
                    variant="danger"
                    disabled={dangChay !== null}
                    loading={dangChay === "cancel"}
                    labels={{ loading: t("cancelling") }}
                    onClick={() =>
                      goi(
                        `/v1/orders/${orderId}/cancel`,
                        {
                          cancelledBy: aiHuy,
                          expectedVersion: closureVersion,
                          reasonCode: "HuyTheoTrangThai",
                          businessReason: lyDo === "" ? null : lyDo,
                          reasonText: ghiChu || null,
                        },
                        "cancel",
                        t("cancel"),
                      )
                    }
                  >
                    {t("cancelConfirm")}
                  </Button>
                  <Button
                    type="button"
                    variant="secondary"
                    onClick={() => setHienHuy(false)}
                    disabled={dangChay !== null}
                  >
                    {t("cancelDismiss")}
                  </Button>
                </div>

                <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
                  {t.rich("cancelHint", { b: (chunks) => <b>{chunks}</b> })}
                </p>
              </div>
            )}
          </>
        )}
      </div>

      {ketQua && (
        <Alert tone={ketQua.ok ? "success" : "danger"}>
          <div>{ketQua.text}</div>
          {ketQua.canhBao && (
            <div className="text-[11px]" style={{ color: "var(--warning-on-soft)" }}>
              ⚠ {ketQua.canhBao}
            </div>
          )}
          {ketQua.code && (
            <div className="tabular text-[11px]">
              {t("codeLabel")} <code>{ketQua.code}</code>
            </div>
          )}
        </Alert>
      )}
    </Card>
  );
}

export default OrderActions;
