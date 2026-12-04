"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";

/**
 * **Bộ lọc danh sách sản phẩm (GET form)** — adapter mỏng `FilterForm` biến thể
 * `mode="get-form"` (`docs/ui/09-chuyen-dot-2.md` §3.5, BR-10). Giữ `method=get`,
 * `action`, tham số `q` + ô ẩn `status`; lọc ở server.
 *
 * 🔒 D5/D6: tên tham số/URL/lời gọi API giữ nguyên; chỉ đổi lớp trình bày.
 */
export function ProductFilterForm({
  action,
  q,
  status,
  appliedCount,
  resetHref,
}: {
  action: string;
  q: string;
  status: string;
  appliedCount: number;
  resetHref: string;
}) {
  const t = useTranslations("common.products.list");

  return (
    <Card as="section">
      <form className="flex flex-wrap items-center gap-2" action={action} method="get">
        {status ? <input type="hidden" name="status" value={status} /> : null}

        <FormField label={t("search")} htmlFor="product-filter-q" className="max-w-[320px] flex-1">
          <Input id="product-filter-q" name="q" defaultValue={q} placeholder={t("search")} />
        </FormField>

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
