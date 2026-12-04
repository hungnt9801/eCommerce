"use client";

import { useCallback, useState } from "react";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField, Label } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { docLoiApi } from "@/lib/api-error";
import { money } from "@/lib/format";
import type { CashSessionDto } from "@/lib/pos";

/** Khối mở ca / kết ca — sở hữu form + 2 thao tác ca; `Card` giữ trên container. */
export function CashSessionBar({
  session,
  moKetCa,
  warehouseId,
  onSessionChange,
  onDismiss,
  onNotice,
  onError,
}: {
  session: CashSessionDto | null;
  moKetCa: boolean;
  warehouseId: string;
  onSessionChange: (session: CashSessionDto) => void;
  onDismiss: () => void;
  onNotice: (message: string) => void;
  onError: (message: string) => void;
}) {
  const t = useTranslations("common.pos");
  const [tienBanGiao, setTienBanGiao] = useState(0);
  const [chiPhiKhac, setChiPhiKhac] = useState(0);
  const [tienDauCa, setTienDauCa] = useState(0);
  const [dangMoCa, setDangMoCa] = useState(false);

  const moCa = useCallback(async () => {
    setDangMoCa(true);
    try {
      const res = await fetch("/api/proxy/v1/pos/sessions/open", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ warehouseId, openingCash: tienDauCa }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        onError(failure.code ? `${failure.code} — ${failure.message}` : failure.message);
        return;
      }

      onSessionChange((await res.json()) as CashSessionDto);
      onNotice(t("session.opened", { amount: money(tienDauCa) }));
    } catch {
      onError(t("error.bff"));
    } finally {
      setDangMoCa(false);
    }
  }, [onError, onNotice, onSessionChange, t, tienDauCa, warehouseId]);

  const ketCa = useCallback(async () => {
    if (!session?.id) return;

    try {
      const res = await fetch(`/api/proxy/v1/pos/sessions/${session.id}/close`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ handoverCash: tienBanGiao, otherExpense: chiPhiKhac }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        onError(failure.code ? `${failure.code} — ${failure.message}` : failure.message);
        return;
      }

      const da = (await res.json()) as CashSessionDto;
      onSessionChange(da);
      onDismiss();
      onNotice(
        t("session.closed", {
          number: da.number ?? "",
          cash: money(da.expectedCash),
          variance: money(da.variance),
        }),
      );
    } catch {
      onError(t("error.bff"));
    }
  }, [chiPhiKhac, onDismiss, onError, onNotice, onSessionChange, session?.id, t, tienBanGiao]);

  if (!moKetCa && session) return null;

  return (
    <Card
      padding="none"
      data-testid="pos-cash-session"
      className="p-3! shadow-none! flex flex-wrap items-end gap-3"
    >
      {!session ? (
        <>
          <div className="text-[13px] font-medium">
            {t.rich("session.needTitle", { b: (chunks) => <b>{chunks}</b> })}
          </div>
          {/* 🔒 Label bọc trực tiếp input (implicit label) — giữ E2E `label:has-text("Tiền đầu ca") input`. */}
          <Label className="flex-col items-start gap-1 w-40 text-[12px]">
            {t("session.openingCash")}
            <Input
              type="number"
              min={0}
              className="tabular"
              value={tienDauCa}
              onChange={(e) => setTienDauCa(Number(e.target.value))}
            />
          </Label>
          <Button
            type="button"
            variant="primary"
            loading={dangMoCa}
            labels={{ loading: t("session.opening") }}
            onClick={() => void moCa()}
          >
            {t("session.open")}
          </Button>
        </>
      ) : (
        <>
          <div className="text-[13px] font-medium">
            {t.rich("session.closeTitle", {
              number: session.number ?? "",
              b: (chunks) => <b>{chunks}</b>,
            })}
          </div>
          <FormField label={t("session.handover")} className="w-40">
            <Input
              type="number"
              min={0}
              className="tabular"
              value={tienBanGiao}
              onChange={(e) => setTienBanGiao(Number(e.target.value))}
            />
          </FormField>
          <FormField label={t("session.otherExpense")} className="w-[150px]">
            <Input
              type="number"
              min={0}
              className="tabular"
              value={chiPhiKhac}
              onChange={(e) => setChiPhiKhac(Number(e.target.value))}
            />
          </FormField>
          <Button type="button" variant="primary" onClick={() => void ketCa()}>
            {t("session.closeConfirm")}
          </Button>
          <Button type="button" variant="secondary" onClick={onDismiss}>
            {t("session.dismiss")}
          </Button>
        </>
      )}
    </Card>
  );
}
