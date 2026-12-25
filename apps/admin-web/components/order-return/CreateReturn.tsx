"use client";

import { useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";
import { Table, TableBody, TableCell, TableContainer, TableHead, TableHeader, TableRow } from "@ecommerce/ui/primitives/Table";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";

import { useNhipRefresh } from "@/components/shipping/ShipmentActions";
import { int } from "@/lib/format";
import type { OrderLineItemDto } from "@/lib/order";
import { RETURN_REASONS, RETURN_REASON_OTHER, returnReasonText } from "@/lib/order-return";
import {
  REASON_TEXT_MAX,
  buildCreateReturn,
  describeCreateFailure,
  openCreateForm,
  postCreateReturn,
  type CreateFailure,
  type CreateForm,
  type CreateProblem,
  type WarehouseMissing,
  type WarehouseOption,
} from "@/lib/order-return-create";

type Notice =
  | { created: { id: string; number: string; alreadyExists: boolean } }
  | { failure: CreateFailure; correlationId: string | null };

/**
 * Nút tạo phiếu trả + form. Luôn được render ở cùng vị trí để form (và khoá chống trùng) còn nguyên khi trang tải
 * lại. Chống bấm lặp: một request tại một thời điểm (`useRef`) và khoá nút.
 */
export function CreateReturn({
  business,
  orderId,
  orderWarehouseId,
  lines,
  warehouses,
  warehouseMissing,
  canCreate,
}: {
  business: string;
  orderId: string;
  orderWarehouseId: string | null;
  lines: OrderLineItemDto[];
  warehouses: WarehouseOption[];
  warehouseMissing: WarehouseMissing | null;
  canCreate: boolean;
}) {
  const router = useRouter();
  const t = useTranslations("common.orderReturns");
  const [form, setForm] = useState<CreateForm | null>(null);
  const [problem, setProblem] = useState<CreateProblem | null>(null);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [busy, setBusy] = useState(false);
  const inFlight = useRef(false);
  const nhipRefresh = useNhipRefresh();

  if (!canCreate && !form && !notice) return null;

  function reload() {
    router.refresh();
    nhipRefresh();
  }

  function openForm() {
    setProblem(null);
    setNotice(null);
    setForm(openCreateForm(lines, warehouses, orderWarehouseId, () => crypto.randomUUID()));
  }

  async function submit() {
    if (!form || inFlight.current) return;

    const built = buildCreateReturn(orderId, form);
    setProblem(built.ok ? null : built.problem);
    if (!built.ok) return;

    inFlight.current = true;
    setBusy(true);
    setNotice(null);

    try {
      const result = await postCreateReturn(built.body);
      if (result.ok) {
        setNotice({ created: { id: result.id, number: result.returnNumber, alreadyExists: result.alreadyExists } });
        setForm(null);
        reload();
        return;
      }

      const failure = describeCreateFailure(result.error);
      setNotice({ failure, correlationId: result.correlationId });
      if (failure.close) {
        setForm(null);
        reload();
      }
    } finally {
      inFlight.current = false;
      setBusy(false);
    }
  }

  const patch = (change: Partial<CreateForm>) => setForm((f) => (f ? { ...f, ...change } : f));
  const changeQuantity = (orderLineId: string, quantity: string) =>
    setForm((f) =>
      f ? { ...f, lines: f.lines.map((l) => (l.orderLineId === orderLineId ? { ...l, quantity } : l)) } : f,
    );

  return (
    <div className="space-y-3">
      {!form && canCreate && !(notice && "created" in notice) ? (
        warehouses.length > 0 ? (
          <Button type="button" variant="secondary" onClick={openForm} data-testid="order-return-create">
            {t("create.open")}
          </Button>
        ) : (
          <Alert tone="warning" data-testid="order-return-no-warehouse">
            <div>{t(`create.noWarehouse.${warehouseMissing ?? "unreadable"}`)}</div>
            <Button type="button" variant="secondary" onClick={reload}>
              {t("actions.reload")}
            </Button>
          </Alert>
        )
      ) : null}

      {form ? (
        <div role="group" aria-label={t("create.title")} className="space-y-3" data-testid="order-return-form">
          <h3 className="text-[12px] font-semibold">{t("create.title")}</h3>

          <TableContainer>
            <Table aria-label={t("create.lines")}>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("fields.sku")}</TableHead>
                  <TableHead numeric>{t("fields.orderQuantity")}</TableHead>
                  <TableHead numeric>{t("create.alreadyReturned")}</TableHead>
                  <TableHead numeric>{t("create.returnable")}</TableHead>
                  <TableHead numeric>{t("fields.quantity")}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {form.lines.map((line) => (
                  <TableRow key={line.orderLineId}>
                    <TableCell>
                      <code>{line.sku}</code>
                    </TableCell>
                    <TableCell numeric>{int(line.purchased)}</TableCell>
                    <TableCell numeric>{int(line.returned)}</TableCell>
                    <TableCell numeric>{int(line.returnable)}</TableCell>
                    <TableCell numeric>
                      <Input
                        type="number"
                        inputMode="numeric"
                        min={0}
                        max={line.returnable}
                        step={1}
                        className="w-[90px]"
                        aria-label={`${t("fields.quantity")} ${line.sku}`}
                        value={line.quantity}
                        disabled={busy}
                        onChange={(e) => changeQuantity(line.orderLineId, e.target.value)}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>

          <FormField label={t("create.warehouse")} htmlFor="return-create-warehouse">
            <Select value={form.warehouseId} disabled={busy} onValueChange={(warehouseId) => patch({ warehouseId })}>
              <SelectTrigger id="return-create-warehouse" className="w-[260px]">
                <SelectValue placeholder={t("create.choose")} />
              </SelectTrigger>
              <SelectContent>
                {form.warehouses.map((w) => (
                  <SelectItem key={w.id} value={w.id}>
                    {w.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("create.reason")} htmlFor="return-create-reason">
            <Select value={form.reasonCode} disabled={busy} onValueChange={(reasonCode) => patch({ reasonCode })}>
              <SelectTrigger id="return-create-reason" className="w-[260px]">
                <SelectValue placeholder={t("create.choose")} />
              </SelectTrigger>
              <SelectContent>
                {RETURN_REASONS.map(({ code }) => (
                  <SelectItem key={code} value={code}>
                    {returnReasonText(t, code)}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <FormField
            label={t(form.reasonCode === RETURN_REASON_OTHER ? "create.reasonTextRequired" : "fields.reasonText")}
            htmlFor="return-create-note"
          >
            <Textarea
              id="return-create-note"
              value={form.reasonText}
              maxLength={REASON_TEXT_MAX}
              disabled={busy}
              aria-required={form.reasonCode === RETURN_REASON_OTHER}
              aria-describedby="return-create-note-hint"
              onChange={(e) => patch({ reasonText: e.target.value })}
            />
          </FormField>
          <p id="return-create-note-hint" className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("create.reasonTextHint")}
          </p>

          {problem ? (
            <Alert tone="danger" data-testid="order-return-problem">
              {t(`create.problems.${problem}`)}
            </Alert>
          ) : null}

          <div className="flex items-center gap-2">
            <Button
              type="button"
              variant="primary"
              disabled={busy}
              loading={busy}
              labels={{ loading: t("actions.sending") }}
              onClick={() => void submit()}
              data-testid="order-return-submit"
            >
              {t("create.submit")}
            </Button>
            <Button type="button" variant="secondary" disabled={busy} onClick={() => setForm(null)}>
              {t("actions.dismiss")}
            </Button>
          </div>
        </div>
      ) : null}

      {notice && "created" in notice ? (
        <Alert tone={notice.created.alreadyExists ? "info" : "success"} data-testid="order-return-created">
          <div>
            {t(notice.created.alreadyExists ? "create.alreadyExists" : "create.created", {
              number: notice.created.number,
            })}
          </div>
          <Link href={`/${business}/order/returns/${notice.created.id}`} style={{ color: "var(--link-text)" }}>
            {t("create.openReturn")}
          </Link>
        </Alert>
      ) : null}

      {notice && "failure" in notice ? (
        <Alert tone={notice.failure.tone} data-testid="order-return-error">
          <div>{t(`create.errors.${notice.failure.key}`)}</div>
          {notice.failure.detail ? <div className="text-[12px]">{notice.failure.detail}</div> : null}
          {notice.failure.code ? (
            <div className="tabular text-[11px]">{t("actions.code", { code: notice.failure.code })}</div>
          ) : null}
          {notice.correlationId ? (
            <div className="tabular text-[11px]">{t("actions.correlation", { id: notice.correlationId })}</div>
          ) : null}
          <Button type="button" variant="secondary" disabled={busy} onClick={reload}>
            {t("actions.reload")}
          </Button>
        </Alert>
      ) : null}
    </div>
  );
}
