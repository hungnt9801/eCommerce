"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Checkbox } from "@ecommerce/ui/primitives/Checkbox";
import { Input } from "@ecommerce/ui/primitives/Input";

/**
 * **Bộ lọc Báo cáo doanh thu** (`UI-49` §3.6, BR-03/BR-05) — wrapper `"use client"`.
 *
 * 🔒 D6: vẫn là **form GET** tới `/{business}/report/revenue` với đúng 3 ô + 1 checkbox
 *    (`tu,den,nguon,theoThang`); không đổi endpoint/lời gọi API. Chữ qua `next-intl`.
 */
export function RevenueFilterForm({
  business,
  tu,
  den,
  nguon,
  theoThang,
  snapshot,
}: {
  business: string;
  tu: string;
  den: string;
  /** Giá trị thô của `?nguon`: `""` (cả hai) · `pos` · `order`. */
  nguon: string;
  theoThang: boolean;
  /** Ngày mốc đã tổng hợp (hoặc `—`); hiển thị trong câu `snapshot`. */
  snapshot: string;
}) {
  const t = useTranslations("common.reports.revenue");

  return (
    <Card>
      <form
        className="flex flex-wrap items-end gap-3"
        action={`/${business}/report/revenue`}
        method="get"
      >
        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("from")}
          </span>
          <Input className="mt-0.5" type="date" name="tu" defaultValue={tu} />
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("to")}
          </span>
          <Input className="mt-0.5" type="date" name="den" defaultValue={den} />
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("source")}
          </span>
          <select
            className="ui-input mt-0.5"
            name="nguon"
            defaultValue={nguon}
            style={{ paddingInline: "10px", borderColor: "var(--border)", display: "inline-block" }}
          >
            <option value="">{t("both")}</option>
            <option value="pos">{t("pos")}</option>
            <option value="order">{t("orders")}</option>
          </select>
        </label>

        <span className="inline-flex items-center gap-1 text-[12px] pb-1">
          <Checkbox name="theoThang" value="true" defaultChecked={theoThang} aria-label={t("groupByMonth")} />
          {t("groupByMonth")}
        </span>

        <Button type="submit" variant="primary">
          {t("view")}
        </Button>
        <Button asChild variant="secondary">
          <Link href={`/${business}/report/revenue`}>{t("default30")}</Link>
        </Button>

        <span className="ml-auto text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
          {t.rich("snapshot", { date: snapshot, b: (chunks) => <b>{chunks}</b> })}
        </span>
      </form>
    </Card>
  );
}
