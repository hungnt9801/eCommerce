"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";

import type { CustomerLevelDto } from "@/lib/customer";

/**
 * **Bộ lọc danh sách khách (GET form)** — adapter mỏng `FilterForm` biến thể
 * `mode="get-form"` (`docs/ui/08-chuyen-dot-1.md` §6.2, BR-13). Giữ `method=get`,
 * `action`, tham số `q,tab,type,levelId,conNo,page` và ô ẩn `tab`; lọc ở server.
 *
 * 🔒 D5/D6: tên tham số/URL/lời gọi API giữ nguyên; chỉ đổi lớp trình bày.
 */
export function CustomerFilterForm({
  action,
  q,
  tab,
  type,
  levelId,
  conNo,
  levels,
  appliedCount,
  resetHref,
}: {
  action: string;
  q: string;
  tab: string;
  type: string;
  levelId: string;
  conNo: string;
  levels: CustomerLevelDto[];
  appliedCount: number;
  resetHref: string;
}) {
  const t = useTranslations("common.customers.list");
  const tt = useTranslations("common.customers.enums.type");

  return (
    <Card as="section">
      <form className="flex flex-wrap items-end gap-2" action={action} method="get">
        <input type="hidden" name="tab" value={tab} />

        <FormField label={t("searchLabel")} htmlFor="customer-filter-q">
          <Input id="customer-filter-q" name="q" defaultValue={q} className="w-[240px]" />
        </FormField>

        <FormField label={t("type")} htmlFor="customer-filter-type">
          <select id="customer-filter-type" className="ui-input w-[150px]" name="type" defaultValue={type}>
            <option value="">{t("filterAll")}</option>
            <option value="Retail">{tt("retail")}</option>
            <option value="Wholesale">{tt("wholesale")}</option>
            <option value="Agency">{tt("agency")}</option>
          </select>
        </FormField>

        <FormField label={t("level")} htmlFor="customer-filter-level">
          <select
            id="customer-filter-level"
            className="ui-input w-[170px]"
            name="levelId"
            defaultValue={levelId}
          >
            <option value="">{t("filterAll")}</option>
            {levels.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </FormField>

        <label className="flex items-center gap-1.5 self-end pb-1.5 text-[12px]">
          <input type="checkbox" name="conNo" value="1" defaultChecked={conNo === "1"} />
          <span>{t("onlyDebt")}</span>
        </label>

        <Button type="submit" variant="primary">
          {t("submit")}
        </Button>

        {appliedCount > 0 ? (
          <Button asChild variant="ghost">
            <Link href={resetHref}>{t("reset")}</Link>
          </Button>
        ) : null}
      </form>
    </Card>
  );
}
