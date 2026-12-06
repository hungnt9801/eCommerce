"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";

import { SOURCE_OPTIONS, TYPE_OPTIONS } from "@/lib/order";

export type OrderWarehouseOption = { id: string; code: string; name: string };

/**
 * **Bộ lọc danh sách đơn (GET form)** — adapter mỏng `FilterForm` biến thể
 * `mode="get-form"` (`docs/ui/09-chuyen-dot-2.md` §3.1/§3.2, BR-06). Giữ
 * `method=get`, `action`, tham số `tab,q,type,source,warehouseId,from,to`; lọc **ở server**.
 *
 * 🔒 D5/D6: tên tham số/URL/lời gọi API giữ nguyên; chỉ đổi lớp trình bày.
 * 📌 `Select` của form GET dùng `<select className="ui-input">` (đúng khuôn đợt 1
 *    `CustomerFilterForm`/`PromotionFilterForm`) để form vẫn gửi đúng tên tham số khi không có JS.
 */
export function OrderFilterForm({
  action,
  tab,
  q,
  type,
  source,
  warehouseId,
  from,
  to,
  warehouses,
  appliedCount,
  resetHref,
}: {
  action: string;
  tab: string;
  q: string;
  type: string;
  source: string;
  warehouseId: string;
  from: string;
  to: string;
  warehouses: OrderWarehouseOption[];
  appliedCount: number;
  resetHref: string;
}) {
  const t = useTranslations("common.orders.list");
  const te = useTranslations("common.orders.enums");

  return (
    <Card as="section">
      <form className="flex flex-wrap items-end gap-2" action={action} method="get">
        {tab ? <input type="hidden" name="tab" value={tab} /> : null}

        <FormField label={t("filters.search")} htmlFor="order-filter-q">
          <Input
            id="order-filter-q"
            name="q"
            defaultValue={q}
            placeholder={t("filters.searchPlaceholder")}
            className="w-[200px]"
          />
        </FormField>

        <FormField label={t("filters.type")} htmlFor="order-filter-type">
          <select id="order-filter-type" className="ui-input w-[180px]" name="type" defaultValue={type}>
            <option value="">{t("filters.all")}</option>
            {TYPE_OPTIONS.map((option) => (
              <option key={option.value} value={String(option.value)}>
                {te(`type.${option.value}`)}
              </option>
            ))}
          </select>
        </FormField>

        <FormField label={t("filters.source")} htmlFor="order-filter-source">
          <select id="order-filter-source" className="ui-input w-[160px]" name="source" defaultValue={source}>
            <option value="">{t("filters.all")}</option>
            {SOURCE_OPTIONS.map((option) => (
              <option key={option.value} value={String(option.value)}>
                {te(`source.${option.value}`)}
              </option>
            ))}
          </select>
        </FormField>

        <FormField label={t("filters.warehouse")} htmlFor="order-filter-warehouse">
          <select
            id="order-filter-warehouse"
            className="ui-input w-[190px]"
            name="warehouseId"
            defaultValue={warehouseId}
          >
            <option value="">{t("filters.all")}</option>
            {warehouses.map((warehouse) => (
              <option key={warehouse.id} value={warehouse.id}>
                {warehouse.code} — {warehouse.name}
              </option>
            ))}
          </select>
        </FormField>

        <FormField label={t("filters.from")} htmlFor="order-filter-from">
          <Input id="order-filter-from" type="date" name="from" defaultValue={from} className="w-[150px]" />
        </FormField>

        <FormField label={t("filters.to")} htmlFor="order-filter-to">
          <Input id="order-filter-to" type="date" name="to" defaultValue={to} className="w-[150px]" />
        </FormField>

        <Button type="submit" variant="primary">
          {t("filters.submit")}
        </Button>

        {appliedCount > 0 ? (
          <Button asChild variant="ghost">
            <Link href={resetHref}>{t("filters.reset")}</Link>
          </Button>
        ) : null}
      </form>
    </Card>
  );
}
