"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Input } from "@ecommerce/ui/primitives/Input";

const LABEL_STYLE = { color: "var(--text-muted-strong)" };

/** Bộ lọc dòng ánh xạ (GET form); đổi lọc ⇒ về trang 1 của bảng ánh xạ. */
export function MappingFilterForm({
  action,
  fromSchemaVersion,
  toSchemaVersion,
  fromLevel,
  fromCode,
  includeInactive,
  filtered,
}: {
  action: string;
  fromSchemaVersion: string;
  toSchemaVersion: string;
  fromLevel: string;
  fromCode: string;
  includeInactive: boolean;
  filtered: boolean;
}) {
  const t = useTranslations("common.addressMapping.filter");
  const tCap = useTranslations("common.addressMapping.level");

  return (
    <form className="flex flex-wrap items-end gap-2" action={action} method="get">
      <label className="block">
        <span className="text-[11px]" style={LABEL_STYLE}>
          {t("fromSchemaVersion")}
        </span>
        <Input className="mt-0.5 w-[110px]" type="number" min={1} name="fromSchemaVersion" defaultValue={fromSchemaVersion} />
      </label>
      <label className="block">
        <span className="text-[11px]" style={LABEL_STYLE}>
          {t("toSchemaVersion")}
        </span>
        <Input className="mt-0.5 w-[110px]" type="number" min={1} name="toSchemaVersion" defaultValue={toSchemaVersion} />
      </label>
      <label className="block">
        <span className="text-[11px]" style={LABEL_STYLE}>
          {t("fromLevel")}
        </span>
        <select className="ui-input mt-0.5 w-[140px]" name="fromLevel" defaultValue={fromLevel}>
          <option value="">{t("all")}</option>
          <option value="1">{tCap("l1")}</option>
          <option value="3">{tCap("l3")}</option>
          <option value="2">{tCap("l2")}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-[11px]" style={LABEL_STYLE}>
          {t("fromCode")}
        </span>
        <Input className="mt-0.5 w-[120px]" name="fromCode" defaultValue={fromCode} />
      </label>
      <label className="flex items-center gap-1.5 text-[12px]">
        <input type="checkbox" name="includeInactive" value="true" defaultChecked={includeInactive} />
        {t("includeInactive")}
      </label>
      <Button type="submit" variant="primary">
        {t("submit")}
      </Button>
      {filtered ? (
        <Button asChild variant="ghost">
          <Link href={action}>{t("reset")}</Link>
        </Button>
      ) : null}
    </form>
  );
}
