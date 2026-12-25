"use client";

import { useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";

import { useNhipRefresh } from "@/components/shipping/ShipmentActions";
import type { CollectionState, OrderReturnDto } from "@/lib/order-return";
import {
  availableReturnActions,
  describeReturnFailure,
  postReturnAction,
  type ReturnActionId,
  type ReturnFailure,
} from "@/lib/order-return-actions";
import { ReasonForm, ReceiptForm, RefundForm } from "./ReturnActionForms";

/** Hai thao tác không cần nhập gì, gửi ngay khi bấm. */
const DIRECT: ReturnActionId[] = ["approve", "close"];

type Notice = { done: ReturnActionId } | { failure: ReturnFailure; correlationId: string | null };

/**
 * Thao tác trên phiếu trả. Luôn được render để thông điệp kết quả còn lại sau khi tải lại phiếu làm nút biến mất.
 * Chống bấm lặp: một request tại một thời điểm (`useRef`) và khoá mọi nút.
 */
export function ReturnActions({
  phieu,
  granted,
  collection,
}: {
  phieu: OrderReturnDto;
  granted: string[];
  collection: CollectionState;
}) {
  const router = useRouter();
  const t = useTranslations("common.orderReturns.actions");
  const [panel, setPanel] = useState<ReturnActionId | null>(null);
  const [busy, setBusy] = useState<ReturnActionId | null>(null);
  const [notice, setNotice] = useState<Notice | null>(null);
  const inFlight = useRef(false);
  const nhipRefresh = useNhipRefresh();

  const actions = availableReturnActions(phieu, new Set(granted));
  if (actions.length === 0 && !notice) return null;

  function reload() {
    router.refresh();
    nhipRefresh();
  }

  async function submit(action: ReturnActionId, body?: unknown) {
    if (inFlight.current) return;
    inFlight.current = true;
    setBusy(action);
    setNotice(null);

    try {
      const result = await postReturnAction(phieu.id ?? "", action, body);
      if (result.ok) {
        setNotice({ done: action });
        setPanel(null);
        reload();
        return;
      }

      const failure = describeReturnFailure(result.error, action);
      setNotice({ failure, correlationId: result.correlationId });
      if (failure.reload) {
        setPanel(null);
        reload();
      }
    } finally {
      inFlight.current = false;
      setBusy(null);
    }
  }

  const open = panel && actions.includes(panel) ? panel : null;
  const form = {
    busy: busy !== null,
    onSubmit: (body: unknown) => open && submit(open, body),
    onDismiss: () => setPanel(null),
  };
  // Đổi phiên bản phiếu thì dựng lại form, không giữ số đã nhập theo dữ liệu cũ.
  const formKey = `${open}-${phieu.version}`;

  return (
    <Card as="section" className="space-y-3" data-testid="return-actions">
      <h2 className="font-semibold">{t("title")}</h2>

      {actions.length > 0 ? (
        <div className="flex flex-wrap gap-2">
          {actions.map((action) => (
            <Button
              key={action}
              type="button"
              variant={action === "approve" ? "primary" : "secondary"}
              disabled={busy !== null}
              loading={DIRECT.includes(action) && busy === action}
              labels={{ loading: t("sending") }}
              aria-expanded={DIRECT.includes(action) ? undefined : open === action}
              onClick={() => {
                if (DIRECT.includes(action)) {
                  setPanel(null);
                  void submit(action);
                } else {
                  setNotice(null);
                  setPanel(open === action ? null : action);
                }
              }}
              data-testid={`return-action-${action}`}
            >
              {t(action)}
            </Button>
          ))}
        </div>
      ) : null}

      {open === "reject" || open === "cancel" || open === "settle" ? (
        <ReasonForm key={formKey} action={open} {...form} />
      ) : null}
      {open === "receive" ? <ReceiptForm key={formKey} phieu={phieu} {...form} /> : null}
      {open === "refundManual" || open === "refundGateway" ? (
        <RefundForm
          key={formKey}
          phieu={phieu}
          gateway={open === "refundGateway"}
          collection={collection}
          {...form}
        />
      ) : null}

      {notice && "done" in notice ? (
        <Alert tone="success" data-testid="return-action-done">
          {t(`done.${notice.done}`)}
        </Alert>
      ) : null}

      {notice && "failure" in notice ? (
        <Alert tone={notice.failure.tone} data-testid="return-action-error">
          <div>{t(`errors.${notice.failure.key}`)}</div>
          {notice.failure.detail ? <div className="text-[12px]">{notice.failure.detail}</div> : null}
          {notice.failure.code ? (
            <div className="tabular text-[11px]">{t("code", { code: notice.failure.code })}</div>
          ) : null}
          {notice.correlationId ? (
            <div className="tabular text-[11px]">{t("correlation", { id: notice.correlationId })}</div>
          ) : null}
          {notice.failure.reload ? (
            <Button type="button" variant="secondary" onClick={reload} data-testid="return-reload">
              {t("reload")}
            </Button>
          ) : null}
        </Alert>
      ) : null}
    </Card>
  );
}
