"use client";

import { useMemo, useRef, useState } from "react";
import { useLocale, useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { QuantityInput } from "@ecommerce/ui/patterns/QuantityInput";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import {
  type NotificationBatchDto,
  type NotificationTemplateDto,
  canhBaoThieuTrang,
  duocDuyetLo,
  hopLeTotalItems,
  locTemplateTheoMucDich,
  moTaLoiThongBao,
  nhanTrangThaiLo,
  templateChuaPublish,
  TOTAL_ITEMS_MAX,
  TOTAL_ITEMS_MIN,
} from "@/lib/notification";

const KHONG_CHON = "__none__";

/**
 * **TẠO LÔ GỬI** — `NOT-001` (`CreateBatchAsync`).
 *
 * Chỉ template `Marketing` (`D-198`); template chưa publish chặn tạo lô. Chống
 * trùng: `IdempotencyKey` sinh một lần, giữ nguyên khi bấm lại; `Button loading`
 * + single-flight. Người tạo không tự duyệt.
 *
 * 🔒 D5/D6: giữ payload, idempotency, `correlationId` và `shareUrl`.
 */
export function BatchForm({
  business,
  templates,
  total,
  currentUserId,
}: {
  business: string;
  templates: NotificationTemplateDto[];
  total: number;
  currentUserId: string | null;
}) {
  const t = useTranslations("common.notifications.batches");
  const te = useTranslations("common.notifications.enums");
  const locale = useLocale();

  const marketing = useMemo(() => locTemplateTheoMucDich(templates, 1), [templates]);
  const thieuTrang = canhBaoThieuTrang(total, templates.length);

  const [templateId, setTemplateId] = useState("");
  const [code, setCode] = useState("");
  const [totalItems, setTotalItems] = useState("1");
  const [correlationId, setCorrelationId] = useState("");
  const idemKeyRef = useRef<string>("");

  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [ketQua, setKetQua] = useState<NotificationBatchDto | null>(null);
  const [shareUrl, setShareUrl] = useState<string | null>(null);
  const [daSaoChep, setDaSaoChep] = useState(false);

  const daChon = marketing.find((row) => row.id === templateId) ?? null;
  const chuaPublish = daChon ? templateChuaPublish(daChon) : false;
  const soLuong = Number(totalItems);
  const soLuongHopLe = hopLeTotalItems(soLuong);

  async function tao() {
    if (dangGui) return;
    setLoi(null);
    setKetQua(null);
    setShareUrl(null);
    setDaSaoChep(false);

    if (!daChon || !daChon.id) {
      setLoi(t("pickTemplate"));
      return;
    }
    if (chuaPublish) {
      setLoi(t("templateNotPublished"));
      return;
    }
    if (!soLuongHopLe) {
      setLoi(t("badTotal", { min: TOTAL_ITEMS_MIN, max: TOTAL_ITEMS_MAX }));
      return;
    }
    if (!code.trim()) {
      setLoi(t("codeRequired"));
      return;
    }

    // IdempotencyKey: sinh 1 lần, GIỮ NGUYÊN khi bấm lại (retry).
    if (!idemKeyRef.current) {
      idemKeyRef.current = crypto.randomUUID();
    }
    let corr = correlationId.trim();
    if (!corr) {
      corr = crypto.randomUUID();
      setCorrelationId(corr);
    }

    setDangGui(true);
    try {
      const res = await fetch("/api/proxy/v1/notifications/batches", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          code: code.trim(),
          templateId: daChon.id,
          templateVersionId: daChon.currentPublishedVersionId,
          idempotencyKey: idemKeyRef.current,
          totalItems: soLuong,
          correlationId: corr,
        }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(
          moTaLoiThongBao(failure.code) ??
            (failure.code ? `${failure.code} — ${failure.message}` : failure.message),
        );
        return;
      }

      const batch = (await res.json()) as NotificationBatchDto;
      setKetQua(batch);
      if (batch?.id) {
        setShareUrl(`${window.location.origin}/${business}/notifications/batches?batchId=${batch.id}`);
      }
      idemKeyRef.current = "";
    } catch {
      setLoi(t("network"));
    } finally {
      setDangGui(false);
    }
  }

  const taoLaNguoiTao = ketQua ? !duocDuyetLo(ketQua, currentUserId) : false;

  return (
    <Card as="section" className="space-y-3">
      <h2 className="text-[13px] font-semibold">{t("createSection")}</h2>

      {thieuTrang ? (
        <Alert tone="warning">
          {t("truncated", {
            loaded: templates.length,
            total,
            remaining: total - templates.length,
          })}
        </Alert>
      ) : null}

      {marketing.length === 0 ? (
        <Alert tone="warning">{t("noMarketingTemplate")}</Alert>
      ) : (
        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("code")} htmlFor="batch-code" required>
            <Input
              id="batch-code"
              value={code}
              onChange={(event) => setCode(event.target.value)}
              maxLength={64}
              placeholder={t("codePlaceholder")}
              className="w-[200px]"
            />
          </FormField>

          <FormField label={t("template")} htmlFor="batch-template" required>
            <Select
              value={templateId || KHONG_CHON}
              onValueChange={(value) => setTemplateId(value === KHONG_CHON ? "" : value)}
            >
              <SelectTrigger id="batch-template" className="w-[260px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={KHONG_CHON}>{t("templatePlaceholder")}</SelectItem>
                {marketing.map((row) => (
                  <SelectItem key={row.id} value={row.id ?? ""}>
                    {row.code} — {row.name}
                    {templateChuaPublish(row) ? ` ${t("templateNotPublishedSuffix")}` : ""}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("totalItems")} htmlFor="batch-total" required>
            <QuantityInput
              id="batch-total"
              value={totalItems || null}
              onValueChange={(raw) => setTotalItems(raw ?? "")}
              locale={locale}
              min={TOTAL_ITEMS_MIN}
              max={TOTAL_ITEMS_MAX}
              className="w-[140px]"
            />
          </FormField>

          <FormField label={t("correlationId")} htmlFor="batch-correlation">
            <Input
              id="batch-correlation"
              value={correlationId}
              onChange={(event) => setCorrelationId(event.target.value)}
              placeholder={t("correlationPlaceholder")}
              className="w-[260px] font-mono"
            />
          </FormField>
        </div>
      )}

      {daChon && chuaPublish ? (
        <Alert tone="warning">
          {t("templateNotPublishedWarn", { code: daChon.code ?? "" })}
        </Alert>
      ) : null}

      {loi ? <Alert tone="danger">{loi}</Alert> : null}

      {marketing.length > 0 ? (
        <div className="flex items-center gap-2">
          <Button
            type="button"
            variant="primary"
            onClick={() => void tao()}
            disabled={dangGui || !daChon || chuaPublish || !soLuongHopLe || !code.trim()}
            loading={dangGui}
            labels={{ loading: t("creating") }}
          >
            {t("create")}
          </Button>
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("createNote")}
          </span>
        </div>
      ) : null}

      {ketQua ? (
        <div className="border-t pt-2 space-y-1" style={{ borderColor: "var(--border)" }}>
          <Alert tone="success">
            {t("created", {
              code: ketQua.code ?? "",
              status: nhanTrangThaiLo(ketQua.status, te),
              total: ketQua.totalItems ?? 0,
            })}
          </Alert>

          {taoLaNguoiTao ? (
            <Alert tone="warning">{t("creatorCannotApprove")}</Alert>
          ) : (
            <p className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("useApproveCard")}
            </p>
          )}

          {shareUrl ? (
            <div className="space-y-1">
              <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
                {t("shareLink")}
              </div>
              <div className="flex items-center gap-2">
                <Input
                  className="w-[520px] font-mono text-[12px]"
                  value={shareUrl}
                  readOnly
                />
                <Button
                  type="button"
                  variant="secondary"
                  onClick={async () => {
                    try {
                      await navigator.clipboard.writeText(shareUrl);
                      setDaSaoChep(true);
                    } catch {
                      setDaSaoChep(false);
                    }
                  }}
                >
                  {daSaoChep ? t("copied") : t("copy")}
                </Button>
              </div>
            </div>
          ) : null}
        </div>
      ) : null}
    </Card>
  );
}
