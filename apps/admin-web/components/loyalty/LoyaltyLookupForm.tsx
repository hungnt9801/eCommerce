import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";

import Link from "next/link";

/**
 * **Ô nhập mã khách hàng (GET form)** — dùng chung cho tab Tra cứu và tab Đối soát. `method=get` + `tab`
 * ẩn ⇒ URL là nguồn trạng thái, F5/chia sẻ link giữ nguyên kết quả; không ghi gì lên server nên không cần
 * khoá chống bấm lặp (chỉ điều hướng). Mã sai định dạng hiện lỗi ngay dưới ô nhập (`invalid`).
 */
export async function LoyaltyLookupForm({
  action,
  tab,
  customerId,
  invalid,
  label,
  submitLabel,
  resetHref,
  resetLabel,
}: {
  action: string;
  tab: string;
  customerId: string;
  invalid: boolean;
  label: string;
  submitLabel: string;
  resetHref?: string;
  resetLabel?: string;
}) {
  const t = await getTranslations("common.loyalty.lookup");

  return (
    <Card as="section">
      <form className="flex flex-wrap items-end gap-2" action={action} method="get" data-testid="loyalty-lookup-form">
        <input type="hidden" name="tab" value={tab} />
        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {label}
          </span>
          <Input
            className="mt-0.5 w-[340px] font-mono"
            name="customerId"
            defaultValue={customerId}
            placeholder="00000000-0000-0000-0000-000000000000"
            autoComplete="off"
            spellCheck={false}
            aria-invalid={invalid || undefined}
            aria-describedby="loyalty-customer-hint"
          />
        </label>
        <Button type="submit" variant="primary">
          {submitLabel}
        </Button>
        {resetHref && customerId ? (
          <Button asChild variant="ghost">
            <Link href={resetHref}>{resetLabel ?? t("reset")}</Link>
          </Button>
        ) : null}
      </form>
      <p
        id="loyalty-customer-hint"
        className="mt-1 text-[11px]"
        role={invalid ? "alert" : undefined}
        style={{ color: invalid ? "var(--danger-on-soft)" : "var(--text-muted-strong)" }}
      >
        {invalid ? t("invalid") : t("customerHint")}
      </p>
    </Card>
  );
}
