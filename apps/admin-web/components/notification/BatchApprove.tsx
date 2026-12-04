"use client";

import { useRef, useState } from "react";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { AlertDialog } from "@ecommerce/ui/primitives/AlertDialog";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";

import { docLoiApi } from "@/lib/api-error";
import {
  type NotificationBatchDto,
  moTaLoiThongBao,
  nhanTrangThaiLo,
} from "@/lib/notification";

/**
 * **DUYỆT LÔ GỬI** — `NOT-001` (`ApproveBatchAsync`).
 *
 * 🔐 Chỉ hiện khi có quyền `Notification.Batches.Approve`. Duyệt lô là thao tác
 * **gửi ra người thật**; xác nhận qua `AlertDialog` (Vá A-06) — caller tự giữ
 * single-flight (`D-371` Q4), hộp **không** đóng khi lỗi.
 *
 * 🔒 D5/D6: giữ `POST /batches/{id}/approve` và luật người tạo không tự duyệt.
 */
export function BatchApprove({
  coQuyenDuyet,
  initialBatchId,
}: {
  business: string;
  coQuyenDuyet: boolean;
  initialBatchId: string;
}) {
  const t = useTranslations("common.notifications.batches");
  const te = useTranslations("common.notifications.enums");
  const [batchId, setBatchId] = useState(initialBatchId);
  const [hienXacNhan, setHienXacNhan] = useState(false);
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [ketQua, setKetQua] = useState<NotificationBatchDto | null>(null);
  const sendingRef = useRef(false);

  if (!coQuyenDuyet) {
    return <Alert tone="info">{t("approveDenied")}</Alert>;
  }

  async function duyet() {
    if (sendingRef.current) return;
    const id = batchId.trim();
    if (!id) {
      setLoi(t("approveIdEmpty"));
      return;
    }

    sendingRef.current = true;
    setDangGui(true);
    setLoi(null);
    setKetQua(null);

    try {
      const res = await fetch(
        `/api/proxy/v1/notifications/batches/${encodeURIComponent(id)}/approve`,
        { method: "POST", headers: { "Content-Type": "application/json" } },
      );

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(
          moTaLoiThongBao(failure.code) ??
            (failure.code ? `${failure.code} — ${failure.message}` : failure.message),
        );
        return;
      }

      setKetQua((await res.json()) as NotificationBatchDto);
      setHienXacNhan(false);
    } catch {
      setLoi(t("network"));
    } finally {
      setDangGui(false);
      sendingRef.current = false;
    }
  }

  function onDialogOpenChange(open: boolean) {
    if (!open) {
      if (sendingRef.current) return;
      setHienXacNhan(false);
      return;
    }
    setHienXacNhan(true);
  }

  function moXacNhan() {
    setLoi(null);
    setKetQua(null);
    if (!batchId.trim()) {
      setLoi(t("approveIdEmpty"));
      return;
    }
    setHienXacNhan(true);
  }

  return (
    <Card as="section" className="space-y-2">
      <h2 className="text-[13px] font-semibold">{t("approveSection")}</h2>

      <div className="flex flex-wrap items-end gap-2">
        <FormField label={t("approveId")} htmlFor="batch-approve-id">
          <Input
            id="batch-approve-id"
            className="w-[360px] font-mono"
            value={batchId}
            onChange={(event) => setBatchId(event.target.value)}
            placeholder={t("approveIdPlaceholder")}
          />
        </FormField>
        <Button
          type="button"
          variant="primary"
          onClick={moXacNhan}
          disabled={dangGui}
          loading={dangGui}
          labels={{ loading: t("approving") }}
        >
          {t("approveAction")}
        </Button>
      </div>

      {loi && !hienXacNhan ? <Alert tone="danger">{loi}</Alert> : null}

      {ketQua ? (
        <Alert tone="success">
          {t("approved", {
            code: ketQua.code ?? "",
            status: nhanTrangThaiLo(ketQua.status, te),
          })}
        </Alert>
      ) : null}

      <AlertDialog
        open={hienXacNhan}
        onOpenChange={onDialogOpenChange}
        title={t("confirmTitle")}
        description={
          <>
            {t("confirmDesc")}{" "}
            <span style={{ color: "var(--text-muted-strong)" }}>{t("confirmNote")}</span>
          </>
        }
        labels={{ confirm: t("confirm"), cancel: t("cancel") }}
        onConfirm={() => void duyet()}
      >
        {loi ? <Alert tone="danger">{loi}</Alert> : null}
      </AlertDialog>
    </Card>
  );
}
