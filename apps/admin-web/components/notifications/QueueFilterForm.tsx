"use client";

import Link from "next/link";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";

import { nhanKenh, nhanTrangThaiHangDoi } from "@/lib/notification";

/**
 * **Bộ lọc hàng đợi (GET form)** — adapter mỏng của `FilterForm` biến thể
 * `mode="get-form"` (`docs/ui/08-chuyen-dot-1.md` §6.2). Giữ `method=get` +
 * `action` + 4 tham số `status,channel,from,to`: lọc **ở server**, URL là nguồn
 * trạng thái. Không saved-filters, không debounce, không `Dialog`.
 *
 * 🔒 D5/D6: tên tham số, URL và lời gọi API giữ nguyên; chỉ đổi lớp trình bày.
 */
export function QueueFilterForm({
  action,
  status,
  channel,
  from,
  to,
  appliedCount,
  resetHref,
}: {
  action: string;
  status: string;
  channel: string;
  from: string;
  to: string;
  appliedCount: number;
  resetHref: string;
}) {
  const t = useTranslations("common.notifications.queue");

  return (
    <Card as="section">
      <form className="flex flex-wrap items-end gap-2" action={action} method="get">
        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("filterStatus")}
          </span>
          <select className="ui-input mt-0.5 w-[150px]" name="status" defaultValue={status}>
            <option value="">{t("filterAll")}</option>
            <option value="0">{nhanTrangThaiHangDoi(0)}</option>
            <option value="1">{nhanTrangThaiHangDoi(1)}</option>
            <option value="2">{nhanTrangThaiHangDoi(2)}</option>
            <option value="3">{nhanTrangThaiHangDoi(3)}</option>
            <option value="4">{nhanTrangThaiHangDoi(4)}</option>
            <option value="5">{nhanTrangThaiHangDoi(5)}</option>
            <option value="6">{nhanTrangThaiHangDoi(6)}</option>
            <option value="7">{nhanTrangThaiHangDoi(7)}</option>
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("filterChannel")}
          </span>
          <select className="ui-input mt-0.5 w-[130px]" name="channel" defaultValue={channel}>
            <option value="">{t("filterAll")}</option>
            <option value="0">{nhanKenh(0)}</option>
            <option value="1">{nhanKenh(1)}</option>
            <option value="2">{nhanKenh(2)}</option>
          </select>
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("filterFrom")}
          </span>
          <Input className="mt-0.5 w-[150px]" type="date" name="from" defaultValue={from} />
        </label>

        <label className="block">
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("filterTo")}
          </span>
          <Input className="mt-0.5 w-[150px]" type="date" name="to" defaultValue={to} />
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
