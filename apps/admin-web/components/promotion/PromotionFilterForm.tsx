"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";

import { nhanLoai, nhanTrangThai } from "@/lib/promotion";

/**
 * **Bộ lọc danh sách khuyến mãi (GET form)** — adapter mỏng `FilterForm`
 * biến thể `mode="get-form"` (`docs/ui/08-chuyen-dot-1.md` §6.2). Giữ
 * `method=get` + `action` + tham số `status,kind,page`; lọc **ở server**.
 *
 * 🔒 D5/D6: tên tham số/URL/lời gọi API giữ nguyên.
 */
export function PromotionFilterForm({
  action,
  status,
  kind,
  total,
  appliedCount,
  resetHref,
}: {
  action: string;
  status: string;
  kind: string;
  total: number;
  appliedCount: number;
  resetHref: string;
}) {
  const t = useTranslations("common.promotions.list");
  const te = useTranslations("common.promotions.enums");

  return (
    <Card as="section">
      <form className="flex flex-wrap items-end gap-2" action={action} method="get">
        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("filterStatus")}
          </span>
          <select className="ui-input mt-0.5 w-[150px]" name="status" defaultValue={status}>
            <option value="">{t("filterAll")}</option>
            <option value="0">{nhanTrangThai(0, te)}</option>
            <option value="1">{nhanTrangThai(1, te)}</option>
            <option value="2">{nhanTrangThai(2, te)}</option>
            <option value="3">{nhanTrangThai(3, te)}</option>
            <option value="4">{nhanTrangThai(4, te)}</option>
            <option value="5">{nhanTrangThai(5, te)}</option>
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("filterKind")}
          </span>
          <select className="ui-input mt-0.5 w-[190px]" name="kind" defaultValue={kind}>
            <option value="">{t("filterAll")}</option>
            <option value="0">{nhanLoai(0, te)}</option>
            <option value="1">{nhanLoai(1, te)}</option>
            <option value="2">{nhanLoai(2, te)}</option>
          </select>
        </label>

        <Button type="submit" variant="primary">
          {t("submit")}
        </Button>
        {appliedCount > 0 ? (
          <Button asChild variant="ghost">
            <Link href={resetHref}>{t("reset")}</Link>
          </Button>
        ) : null}

        <div className="ml-auto text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("total", { total })}
        </div>
      </form>
    </Card>
  );
}
