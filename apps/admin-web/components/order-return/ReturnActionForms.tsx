"use client";

import { useState, type ReactNode } from "react";
import { useLocale, useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableHeader, TableRow } from "@ecommerce/ui/primitives/Table";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";
import { MoneyInput } from "@ecommerce/ui/patterns/MoneyInput";

import { int } from "@/lib/format";
import { DISPOSITIONS, enumLabel, returnMoney, type CollectionState, type OrderReturnDto } from "@/lib/order-return";
import {
  EVIDENCE_MAX,
  REASON_MAX,
  buildGatewayRefund,
  buildManualRefund,
  buildReasonInput,
  buildReceiptInput,
  buildSettleInput,
  nextAttemptNo,
  nextReceiptRevision,
  receiptDrafts,
  remainingRefund,
  type Built,
  type InputProblem,
  type ReceiptDraft,
} from "@/lib/order-return-actions";

type FormProps = {
  busy: boolean;
  onSubmit: (body: unknown) => void;
  onDismiss: () => void;
};

/** Khung chung: tiêu đề, lỗi nhập liệu, nút gửi/đóng. `build` chạy lúc bấm, trên phiếu đang hiển thị. */
function Panel({
  action,
  danger = false,
  busy,
  build,
  onSubmit,
  onDismiss,
  children,
}: FormProps & {
  action: "reject" | "cancel" | "settle" | "receive" | "refundManual" | "refundGateway";
  danger?: boolean;
  build: () => Built<unknown>;
  children: ReactNode;
}) {
  const t = useTranslations("common.orderReturns.actions");
  const [problem, setProblem] = useState<InputProblem | null>(null);

  function send() {
    const built = build();
    setProblem(built.ok ? null : built.problem);
    if (built.ok) onSubmit(built.body);
  }

  return (
    <div role="group" aria-label={t(action)} className="space-y-2" data-testid={`return-panel-${action}`}>
      <h3 className="text-[12px] font-semibold">{t(action)}</h3>
      {children}
      {problem ? (
        <Alert tone="danger" data-testid="return-input-problem">
          {t(`problems.${problem}`)}
        </Alert>
      ) : null}
      <div className="flex items-center gap-2">
        <Button
          type="button"
          variant={danger ? "danger" : "primary"}
          disabled={busy}
          loading={busy}
          labels={{ loading: t("sending") }}
          onClick={send}
          data-testid={`return-submit-${action}`}
        >
          {t(`submit.${action}`)}
        </Button>
        <Button type="button" variant="secondary" disabled={busy} onClick={onDismiss}>
          {t("dismiss")}
        </Button>
      </div>
    </div>
  );
}

/** Từ chối / huỷ / chốt tiền hoàn: một ô lý do bắt buộc. */
export function ReasonForm({ action, ...form }: FormProps & { action: "reject" | "cancel" | "settle" }) {
  const t = useTranslations("common.orderReturns.actions");
  const [reason, setReason] = useState("");

  return (
    <Panel
      action={action}
      danger={action !== "settle"}
      build={() => (action === "settle" ? buildSettleInput(reason) : buildReasonInput(reason))}
      {...form}
    >
      {action === "settle" ? <p className="text-[12px]">{t("settleHint")}</p> : null}
      <FormField label={t("reason")} htmlFor="return-reason">
        <Textarea id="return-reason" value={reason} maxLength={REASON_MAX} onChange={(e) => setReason(e.target.value)} />
      </FormField>
    </Panel>
  );
}

export function ReceiptForm({ phieu, ...form }: FormProps & { phieu: OrderReturnDto }) {
  const t = useTranslations("common.orderReturns");
  const [drafts, setDrafts] = useState(() => receiptDrafts(phieu.lines));

  const change = (id: string, patch: Partial<ReceiptDraft>) =>
    setDrafts((all) => all.map((d) => (d.returnLineId === id ? { ...d, ...patch } : d)));

  return (
    <Panel action="receive" build={() => buildReceiptInput(phieu, drafts)} {...form}>
      <p className="text-[12px]">{t("actions.receiveHint", { revision: String(nextReceiptRevision(phieu)) })}</p>
      <TableContainer>
        <Table aria-label={t("actions.receive")}>
          <TableHeader>
            <TableRow>
              <TableHead>{t("fields.sku")}</TableHead>
              <TableHead numeric>{t("fields.quantity")}</TableHead>
              <TableHead numeric>{t("fields.receivedQuantity")}</TableHead>
              <TableHead numeric>{t("actions.totalReceived")}</TableHead>
              <TableHead>{t("fields.disposition")}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {drafts.map((draft) => (
              <TableRow key={draft.returnLineId}>
                <TableCell>
                  <code>{draft.sku}</code>
                </TableCell>
                <TableCell numeric>{int(draft.quantity)}</TableCell>
                <TableCell numeric>{int(draft.received)}</TableCell>
                <TableCell numeric>
                  <Input
                    type="number"
                    inputMode="numeric"
                    min={draft.received}
                    max={draft.quantity}
                    step={1}
                    className="w-[90px]"
                    aria-label={`${t("actions.totalReceived")} ${draft.sku}`}
                    value={draft.count}
                    onChange={(e) => change(draft.returnLineId, { count: e.target.value })}
                  />
                </TableCell>
                <TableCell>
                  <Select
                    value={draft.disposition}
                    disabled={draft.locked !== null}
                    onValueChange={(disposition) => change(draft.returnLineId, { disposition })}
                  >
                    <SelectTrigger className="w-[180px]" aria-label={`${t("fields.disposition")} ${draft.sku}`}>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      {DISPOSITIONS.map((value) => (
                        <SelectItem key={value} value={value}>
                          {enumLabel(t, "disposition", DISPOSITIONS, value)}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    </Panel>
  );
}

/** Hoàn tay (kèm số chứng từ) hoặc hoàn qua cổng. Số tiền điền sẵn = số còn lại. */
export function RefundForm({
  phieu,
  gateway,
  collection,
  ...form
}: FormProps & { phieu: OrderReturnDto; gateway: boolean; collection: CollectionState }) {
  const t = useTranslations("common.orderReturns");
  const locale = useLocale();
  const remaining = remainingRefund(phieu);
  const [amount, setAmount] = useState<string | null>(String(remaining));
  const [evidence, setEvidence] = useState("");
  const money = (value: number | undefined) => returnMoney(value, phieu.refundCurrency);

  return (
    <Panel
      action={gateway ? "refundGateway" : "refundManual"}
      build={() => (gateway ? buildGatewayRefund(phieu, amount) : buildManualRefund(phieu, amount, evidence))}
      {...form}
    >
      <DescriptionList columns={2}>
        <DescriptionItem term={t("fields.refunded")} numeric>
          {money(phieu.refundedAmount)}
        </DescriptionItem>
        <DescriptionItem term={t("fields.proposed")} numeric>
          {money(phieu.refundProposedAmount)}
        </DescriptionItem>
        <DescriptionItem term={t("actions.remaining")} numeric>
          {money(remaining)}
        </DescriptionItem>
        <DescriptionItem term={t("fields.attempt")} numeric>
          {int(nextAttemptNo(phieu))}
        </DescriptionItem>
      </DescriptionList>
      {gateway ? <Alert tone="warning">{t("actions.gatewayAsync")}</Alert> : null}
      {!gateway && collection !== "collected" ? (
        <Alert tone="warning" data-testid="return-collection-warning">
          {t(`collection.warning.${collection}`)}
        </Alert>
      ) : null}
      <FormField label={t("actions.amount")} htmlFor="return-refund-amount">
        <MoneyInput
          id="return-refund-amount"
          value={amount}
          onValueChange={setAmount}
          locale={locale}
          allowZero={false}
          labels={{ invalidInteger: t("actions.amountInvalid"), tooLarge: t("actions.amountTooLarge") }}
          className="w-[180px]"
        />
      </FormField>
      {gateway ? null : (
        <>
          <FormField label={t("actions.evidence")} htmlFor="return-evidence">
            <Input
              id="return-evidence"
              value={evidence}
              maxLength={EVIDENCE_MAX}
              autoComplete="off"
              aria-describedby="return-evidence-hint"
              onChange={(e) => setEvidence(e.target.value)}
              className="w-full"
            />
          </FormField>
          <p id="return-evidence-hint" className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("actions.evidenceHint")} {t("actions.audited")}
          </p>
        </>
      )}
    </Panel>
  );
}
