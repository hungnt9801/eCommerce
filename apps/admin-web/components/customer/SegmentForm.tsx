"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useLocale, useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { MoneyInput } from "@ecommerce/ui/patterns/MoneyInput";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import type { CustomerDetailDto, CustomerLevelDto } from "@/lib/customer";

const AUTO = "__auto__";

/**
 * **PHÂN KHÁCH** (loại · cấp · hạn mức nợ · MST · ngày sinh) — `WP-07`, quyền `eCommerce.Customers.Manage`.
 *
 * 🔑 **Hai điều form này cố ý KHÔNG cho sửa:**
 * ① **điểm / tiền tích luỹ / dư nợ** — đó là **số dư của một sổ**, chỉ đổi qua chứng từ (bán/trả/huỷ).
 *    Cho sửa tay ở đây là mở đường *"khách khiếu nại → sửa số"* và **mất dấu chứng từ** đã tạo ra nó.
 * ② **cấp khách khi để trống ô chọn** = *"để hệ thống tự xếp theo ngưỡng"* — không phải "bỏ cấp".
 *    Radix `Select` coi `value=""` là chưa chọn ⇒ dùng sentinel `__auto__`, map về `null`.
 *
 * 🔒 D5/D6 (UI-48): giữ `PUT /customers/{id}/segment`, parse số `1.234,5` và payload; chỉ đổi trình bày.
 */
export function SegmentForm({
  khach,
  caps,
}: {
  khach: CustomerDetailDto;
  caps: CustomerLevelDto[];
}) {
  const t = useTranslations("common.customers.segment");
  const tType = useTranslations("common.customers.enums.type");
  const locale = useLocale();
  const router = useRouter();
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [thanhCong, setThanhCong] = useState(false);
  const [levelId, setLevelId] = useState(khach.levelId ?? AUTO);
  const [debtLimit, setDebtLimit] = useState<string | null>(String(khach.debtLimit ?? ""));

  async function luu(form: FormData) {
    if (dangGui) return;
    setDangGui(true);
    setLoi(null);
    setThanhCong(false);

    const so = (ten: string): number => {
      const raw = String(form.get(ten) ?? "").replace(/\s/g, "");
      // `MoneyInput` hiển thị theo locale: `vi` nhóm `.` thập phân `,`; `en` ngược lại.
      const normalized = locale.toLowerCase().startsWith("en")
        ? raw.replace(/,/g, "")
        : raw.replace(/\./g, "").replace(/,/g, ".");
      const n = Number(normalized);
      return Number.isFinite(n) ? n : 0;
    };

    const chonCap = String(form.get("levelId") ?? "");

    const body = {
      type: Number(form.get("type") ?? 0),
      levelId: chonCap && chonCap !== AUTO ? chonCap : null,
      debtLimit: so("debtLimit"),
      saleStaffId: null,
      referrerId: null,
      taxCode: ((form.get("taxCode") as string) || "").trim() || null,
      birthday: ((form.get("birthday") as string) || "") || null,
    };

    try {
      const res = await fetch(`/api/proxy/v1/customers/${khach.id}/segment`, {
        method: "PUT",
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
          <FormField label={t("type")} htmlFor="customer-segment-type">
            <Select name="type" defaultValue={String(customerTypeNumber(khach.type))}>
              <SelectTrigger id="customer-segment-type" className="w-[160px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="0">{tType("retail")}</SelectItem>
                <SelectItem value="1">{tType("wholesale")}</SelectItem>
                <SelectItem value="2">{tType("agency")}</SelectItem>
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("level")} htmlFor="customer-segment-level">
            <Select
              name="levelId"
              value={levelId}
              onValueChange={(value) => setLevelId(value)}
            >
              <SelectTrigger id="customer-segment-level" className="w-[220px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={AUTO}>{t("auto")}</SelectItem>
                {caps.map((c) => (
                  <SelectItem key={c.id} value={c.id}>
                    {t("levelOption", { name: c.name ?? "", min: String(c.minAccumulatedAmount) })}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("debtLimit")} htmlFor="customer-segment-debt-limit">
            <MoneyInput
              id="customer-segment-debt-limit"
              name="debtLimit"
              value={debtLimit}
              onValueChange={setDebtLimit}
              locale={locale}
              min={0}
              className="w-[160px]"
            />
          </FormField>

          <FormField label={t("taxCode")} htmlFor="customer-segment-tax-code">
            <Input
              id="customer-segment-tax-code"
              name="taxCode"
              defaultValue={khach.taxCode ?? ""}
              className="w-[170px]"
            />
          </FormField>

          <FormField label={t("birthday")} htmlFor="customer-segment-birthday">
            <Input
              id="customer-segment-birthday"
              type="date"
              name="birthday"
              defaultValue={khach.birthday ? khach.birthday.slice(0, 10) : ""}
              className="w-[170px]"
            />
          </FormField>

          <Button type="submit" variant="primary" loading={dangGui} labels={{ loading: t("saving") }}>
            {t("submit")}
          </Button>
        </div>

        {loi ? <Alert tone="danger">{loi}</Alert> : null}
        {thanhCong ? <Alert tone="success">{t("saved")}</Alert> : null}

        <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("note")}
        </p>
      </form>
    </Card>
  );
}

/** `"Retail"` → `0` (giá trị số của enum) — 📌 FE không tự đoán thứ tự khác. */
export function customerTypeNumber(type: string | null | undefined): number {
  switch (type) {
    case "Wholesale":
      return 1;
    case "Agency":
      return 2;
    default:
      return 0;
  }
}
