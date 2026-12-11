"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";

import { LY_DO_REVIEW, TRANG_THAI_REVIEW } from "@/lib/address";

const LABEL_STYLE = { color: "var(--text-muted-strong)" };

/** Bộ lọc hàng đợi (GET form, URL là nguồn trạng thái). */
export function ReviewFilterForm({
  action,
  status,
  reasonCode,
  from,
  to,
  sourceType,
  filtered,
}: {
  action: string;
  status: string;
  reasonCode: string;
  from: string;
  to: string;
  sourceType: string;
  filtered: boolean;
}) {
  const t = useTranslations("common.addressReview");

  return (
    <Card as="section">
      <form className="flex flex-wrap items-end gap-2" action={action} method="get">
        <label className="block">
          <span className="text-[11px]" style={LABEL_STYLE}>
            {t("filter.status")}
          </span>
          <select className="ui-input mt-0.5 w-[150px]" name="status" defaultValue={status}>
            {TRANG_THAI_REVIEW.map((value) => (
              <option key={value} value={value}>
                {t(`status.${value}`)}
              </option>
            ))}
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={LABEL_STYLE}>
            {t("filter.reason")}
          </span>
          <select className="ui-input mt-0.5 w-[210px]" name="reasonCode" defaultValue={reasonCode}>
            <option value="">{t("filter.all")}</option>
            {LY_DO_REVIEW.map((value) => (
              <option key={value} value={value}>
                {t(`reason.${value}`)}
              </option>
            ))}
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={LABEL_STYLE}>
            {t("filter.from")}
          </span>
          <Input className="mt-0.5 w-[150px]" type="date" name="from" defaultValue={from} />
        </label>

        <label className="block">
          <span className="text-[11px]" style={LABEL_STYLE}>
            {t("filter.to")}
          </span>
          <Input className="mt-0.5 w-[150px]" type="date" name="to" defaultValue={to} />
        </label>

        <label className="block">
          <span className="text-[11px]" style={LABEL_STYLE}>
            {t("filter.sourceType")}
          </span>
          <Input className="mt-0.5 w-[160px]" name="sourceType" maxLength={32} defaultValue={sourceType} />
        </label>

        <Button type="submit" variant="primary">
          {t("filter.submit")}
        </Button>
        {filtered ? (
          <Button asChild variant="ghost">
            <Link href={action}>{t("filter.reset")}</Link>
          </Button>
        ) : null}
      </form>
    </Card>
  );
}
