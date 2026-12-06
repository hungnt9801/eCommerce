"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";

import { docLoiApi } from "@/lib/api-error";
import { CARE_TYPE_OPTIONS } from "@/lib/customer";

/**
 * **GHI MỘT LẦN CHĂM SÓC** — `WP-07` (tab "Chăm sóc"), quyền `eCommerce.Customers.Manage`.
 *
 * 📌 Biên bản là **append-only**: không có nút sửa/xoá (sửa biên bản = làm lại lịch sử). Đính chính thì
 * ghi thêm một dòng mới — lịch sử vẫn đọc được **cả hai**.
 * 🔑 `OccurredAtUtc` cho phép nhập **lùi ngày** (nhập lại cuộc gọi hôm qua) — nếu server lấy `now` thì mọi
 * lần nhập bù đều rơi vào hôm nay và báo cáo *"chăm sóc tuần này"* sai.
 *
 * 🔒 D5/D6 (UI-48): giữ `POST /customers/{id}/care`, payload và chuyển UTC như cũ; chỉ đổi trình bày.
 * A-10: lỗi `role="alert"`, thành công `role="status"` (do `Alert` đảm bảo).
 */
export function CareForm({ customerId }: { customerId: string }) {
  const t = useTranslations("common.customers.care");
  const tCare = useTranslations("common.customers.enums.care");
  const router = useRouter();
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [thanhCong, setThanhCong] = useState(false);

  async function luu(form: FormData) {
    if (dangGui) return;
    setDangGui(true);
    setLoi(null);
    setThanhCong(false);

    const occurredAt = (form.get("occurredAt") as string) || "";
    const nextFollowUp = (form.get("nextFollowUp") as string) || "";

    const body = {
      type: Number(form.get("type") ?? 0),
      content: ((form.get("content") as string) || "").trim(),
      occurredAtUtc: occurredAt ? new Date(`${occurredAt}T12:00:00+07:00`).toISOString() : null,
      staffId: null,
      nextFollowUpAtUtc: nextFollowUp ? new Date(`${nextFollowUp}T09:00:00+07:00`).toISOString() : null,
    };

    if (body.content.length === 0) {
      setLoi(t("contentRequired"));
      setDangGui(false);
      return;
    }

    try {
      const res = await fetch(`/api/proxy/v1/customers/${customerId}/care`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(failure.code ? `${failure.code} — ${failure.message}` : failure.message);
        return;
      }

      setThanhCong(true);
      router.refresh();
    } catch {
      setLoi(t("network"));
    } finally {
      setDangGui(false);
    }
  }

  return (
    <Card as="section">
      <form className="space-y-3" action={(fd) => void luu(fd)}>
        <h2 className="text-[13px] font-semibold">{t("title")}</h2>

        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("type")} htmlFor="customer-care-type">
            <Select name="type" defaultValue="0">
              <SelectTrigger id="customer-care-type" className="w-[160px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {CARE_TYPE_OPTIONS.map((o) => (
                  <SelectItem key={o.value} value={String(o.value)}>
                    {tCare(o.name.toLowerCase())}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("date")} htmlFor="customer-care-date">
            <Input id="customer-care-date" type="date" name="occurredAt" className="w-[180px]" />
          </FormField>

          <FormField label={t("followUp")} htmlFor="customer-care-follow-up">
            <Input id="customer-care-follow-up" type="date" name="nextFollowUp" className="w-[180px]" />
          </FormField>
        </div>

        <FormField label={t("content")} htmlFor="customer-care-content" required>
          <Textarea id="customer-care-content" name="content" rows={2} />
        </FormField>

        <Button
          type="submit"
          variant="primary"
          loading={dangGui}
          labels={{ loading: t("saving") }}
        >
          {t("submit")}
        </Button>

        {loi ? <Alert tone="danger">{loi}</Alert> : null}
        {thanhCong ? <Alert tone="success">{t("saved")}</Alert> : null}
      </form>
    </Card>
  );
}
