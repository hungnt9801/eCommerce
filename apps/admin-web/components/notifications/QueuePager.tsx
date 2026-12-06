"use client";

import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

/**
 * **Phân trang hàng đợi** — `Pagination` với cỡ trang **cố định 50**
 * (`D-371` Q3): truyền `pageSize` + `pageSizeOptions=[50]`, **bỏ trống**
 * `onPageSizeChange` để không đổi `PageSize` gửi API. Chuyển trang ghi `?page=`
 * và **giữ** `status,channel,from,to`.
 */
export function QueuePager({
  business,
  page,
  total,
  pageSize,
  status,
  channel,
  from,
  to,
}: {
  business: string;
  page: number;
  total: number;
  pageSize: number;
  status: string;
  channel: string;
  from: string;
  to: string;
}) {
  const router = useRouter();
  const t = useTranslations("common.inventoryBill.pagination");

  if (total <= pageSize) return null;

  function hrefFor(nextPage: number): string {
    const q = new URLSearchParams();
    if (status) q.set("status", status);
    if (channel) q.set("channel", channel);
    if (from) q.set("from", from);
    if (to) q.set("to", to);
    q.set("page", String(nextPage));
    return `/${business}/notifications/queue?${q.toString()}`;
  }

  const labels: PaginationLabels = {
    range: (fromPage, toPage, all) =>
      t("range", { from: String(fromPage), to: String(toPage), total: String(all) }),
    pageOf: (current, pageCount) =>
      t("pageOf", { page: String(current), pageCount: String(pageCount) }),
    pageSize: t("pageSize"),
    prev: t("prev"),
    next: t("next"),
  };

  return (
    <Pagination
      page={page}
      total={total}
      pageSize={pageSize}
      pageSizeOptions={[pageSize]}
      onPageChange={(nextPage) => router.push(hrefFor(nextPage))}
      labels={labels}
    />
  );
}
