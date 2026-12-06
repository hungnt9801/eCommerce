"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useLocale, useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Checkbox } from "@ecommerce/ui/primitives/Checkbox";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { MoneyInput } from "@ecommerce/ui/patterns/MoneyInput";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import { dieuHuongSauKhiTao } from "@/lib/navigation";
import { type CreatePromotionDto, moTaLoiPromotion } from "@/lib/promotion";

/**
 * **TẠO KHUYẾN MÃI** — `PRO-002` (`CreateAsync`).
 *
 * Ẩn `Kind = FlashSale` (`D-156`) và `DiscountKind = FreeShipping` (`D-158`).
 * Chống bấm lặp bằng `Button loading` + single-flight. Tiền nhập qua
 * `MoneyInput` (hiển thị `vi` dấu chấm — `D-347`, phát raw).
 *
 * 🔒 D5/D6: giữ validate client, payload `POST /api/v1/promotion` và
 * `router.push` sang chi tiết.
 */
export function PromotionForm({ business }: { business: string }) {
  const t = useTranslations("common.promotions.create");
  const router = useRouter();
  const locale = useLocale();
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [maxDiscountAmount, setMaxDiscountAmount] = useState<string | null>(null);
  const [minOrderAmount, setMinOrderAmount] = useState<string | null>(null);

  async function tao(form: FormData) {
    if (dangGui) return;

    const code = str(form, "code").trim();
    const name = str(form, "name").trim();
    const startsAtLocal = str(form, "startsAtLocal");
    const endsAtLocal = str(form, "endsAtLocal");

    if (!code || !name) {
      setLoi(t("codeNameRequired"));
      return;
    }
    if (!startsAtLocal) {
      setLoi(t("startRequired"));
      return;
    }
    if (endsAtLocal && new Date(endsAtLocal) <= new Date(startsAtLocal)) {
      setLoi(t("endBeforeStart"));
      return;
    }

    setDangGui(true);
    setLoi(null);

    const body: CreatePromotionDto = {
      code,
      name,
      // 0 Mã giảm giá · 1 Khuyến mãi tự động (KHÔNG có FlashSale — D-156).
      kind: Number(str(form, "kind") || "1") as CreatePromotionDto["kind"],
      isCumulative: form.get("isCumulative") != null,
      priority: Number(str(form, "priority") || "0"),
      channelScope: nullable(str(form, "channelScope")),
      startsAtUtc: new Date(startsAtLocal).toISOString(),
      endsAtUtc: endsAtLocal ? new Date(endsAtLocal).toISOString() : null,
      // 0 Phần trăm · 1 Số tiền cố định (KHÔNG có FreeShipping — D-158).
      discountKind: Number(str(form, "discountKind") || "1") as CreatePromotionDto["discountKind"],
      discountValue: Number(str(form, "discountValue") || "0"),
      maxDiscountAmount: numOrNull(maxDiscountAmount),
      minOrderAmount: numOrNull(minOrderAmount),
      currency: (str(form, "currency") || "VND").toUpperCase(),
      maxUsageTotal: intOrNull(str(form, "maxUsageTotal")),
      maxUsagePerCustomer: intOrNull(str(form, "maxUsagePerCustomer")),
    };

    try {
      const res = await fetch("/api/proxy/v1/promotion", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(moTaLoiPromotion(failure.code) ?? failure.message);
        return;
      }

      const created = (await res.json()) as { id?: string };
      if (!created?.id) {
        setLoi(t("noId"));
        return;
      }

      dieuHuongSauKhiTao(router, `/${business}/promotion/${created.id}`);
    } catch {
      setLoi(t("network"));
    } finally {
      setDangGui(false);
    }
  }

  return (
    <Card as="section" className="max-w-[860px]">
      <form className="space-y-3" action={(fd) => void tao(fd)}>
        <h2 className="text-[13px] font-semibold">{t("section")}</h2>

        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("code")} htmlFor="promotion-code" required>
            <Input
              id="promotion-code"
              name="code"
              required
              maxLength={64}
              placeholder={t("codePlaceholder")}
              className="w-[200px] font-mono"
            />
          </FormField>

          <FormField label={t("name")} htmlFor="promotion-name" required>
            <Input
              id="promotion-name"
              name="name"
              required
              maxLength={256}
              placeholder={t("namePlaceholder")}
              className="w-[320px]"
            />
          </FormField>
        </div>

        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("kind")} htmlFor="promotion-kind">
            <Select name="kind" defaultValue="1">
              <SelectTrigger id="promotion-kind" className="w-[200px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="0">{t("kindVoucher")}</SelectItem>
                <SelectItem value="1">{t("kindDiscount")}</SelectItem>
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("discountKind")} htmlFor="promotion-discount-kind">
            <Select name="discountKind" defaultValue="1">
              <SelectTrigger id="promotion-discount-kind" className="w-[180px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="0">{t("discountPercent")}</SelectItem>
                <SelectItem value="1">{t("discountFixed")}</SelectItem>
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("discountValue")} htmlFor="promotion-discount-value" required>
            <Input
              id="promotion-discount-value"
              name="discountValue"
              type="number"
              min={0}
              step="0.01"
              required
              defaultValue={0}
              className="w-[160px]"
            />
          </FormField>

          <FormField label={t("currency")} htmlFor="promotion-currency">
            <Input
              id="promotion-currency"
              name="currency"
              defaultValue="VND"
              maxLength={3}
              className="w-[90px] font-mono"
            />
          </FormField>
        </div>

        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("maxDiscountAmount")} htmlFor="promotion-max-discount">
            <MoneyInput
              id="promotion-max-discount"
              value={maxDiscountAmount}
              onValueChange={setMaxDiscountAmount}
              locale={locale}
              min={0}
              className="w-[180px]"
            />
          </FormField>

          <FormField label={t("minOrderAmount")} htmlFor="promotion-min-order">
            <MoneyInput
              id="promotion-min-order"
              value={minOrderAmount}
              onValueChange={setMinOrderAmount}
              locale={locale}
              min={0}
              className="w-[180px]"
            />
          </FormField>

          <FormField label={t("priority")} htmlFor="promotion-priority">
            <Input
              id="promotion-priority"
              name="priority"
              type="number"
              step="1"
              defaultValue={0}
              className="w-[120px]"
            />
          </FormField>

          <FormField label={t("channelScope")} htmlFor="promotion-channel-scope">
            <Input
              id="promotion-channel-scope"
              name="channelScope"
              maxLength={64}
              placeholder={t("channelScopePlaceholder")}
              className="w-[160px]"
            />
          </FormField>
        </div>

        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("startsAt")} htmlFor="promotion-starts-at" required>
            <Input
              id="promotion-starts-at"
              name="startsAtLocal"
              type="datetime-local"
              required
              className="w-[210px]"
            />
          </FormField>

          <FormField label={t("endsAt")} htmlFor="promotion-ends-at">
            <Input
              id="promotion-ends-at"
              name="endsAtLocal"
              type="datetime-local"
              className="w-[210px]"
            />
          </FormField>

          <FormField label={t("maxUsageTotal")} htmlFor="promotion-max-usage-total">
            <Input
              id="promotion-max-usage-total"
              name="maxUsageTotal"
              type="number"
              min={1}
              step="1"
              placeholder={t("maxDiscountPlaceholder")}
              className="w-[170px]"
            />
          </FormField>

          <FormField label={t("maxUsagePerCustomer")} htmlFor="promotion-max-usage-customer">
            <Input
              id="promotion-max-usage-customer"
              name="maxUsagePerCustomer"
              type="number"
              min={1}
              step="1"
              placeholder={t("maxDiscountPlaceholder")}
              className="w-[170px]"
            />
          </FormField>

          <span className="flex items-center gap-1.5 self-end pb-1.5 text-[12px]">
            <Checkbox name="isCumulative" value="on" aria-label={t("cumulative")} />
            <span>{t("cumulative")}</span>
          </span>
        </div>

        <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("note")}
        </p>

        {loi ? <Alert tone="danger">{loi}</Alert> : null}

        <div className="flex items-center gap-2">
          <Button
            type="submit"
            variant="primary"
            loading={dangGui}
            labels={{ loading: t("submitting") }}
          >
            {t("submit")}
          </Button>
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("noteAfter")}
          </span>
        </div>
      </form>
    </Card>
  );
}

function str(form: FormData, key: string): string {
  const v = form.get(key);
  return typeof v === "string" ? v : "";
}

function nullable(s: string): string | null {
  const t = s.trim();
  return t === "" ? null : t;
}

function numOrNull(s: string | null): number | null {
  const t = (s ?? "").trim();
  if (t === "") return null;
  const n = Number(t);
  return Number.isFinite(n) ? n : null;
}

function intOrNull(s: string): number | null {
  const t = s.trim();
  if (t === "") return null;
  const n = Number.parseInt(t, 10);
  return Number.isFinite(n) ? n : null;
}
