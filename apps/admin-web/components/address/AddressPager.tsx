"use client";

import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Pagination, type PaginationLabels } from "@ecommerce/ui/patterns/Pagination";

/**
 * Phân trang URL cỡ cố định. Giữ nguyên các tham số lọc, chỉ đổi `pageParam`. Vẫn hiện khi đang ở trang > 1
 * để người dùng quay lại được.
 */
export function AddressPager({
  basePath,
  params,
  pageParam = "page",
  page,
  total,
  pageSize,
}: {
  basePath: string;
  params: Record<string, string>;
  pageParam?: string;
  page: number;
  total: number;
  pageSize: number;
}) {
  const router = useRouter();
  const t = useTranslations("common.inventoryBill.pagination");

  if (total <= pageSize && page <= 1) return null;

  function hrefFor(next: number): string {
    const q = new URLSearchParams();
    for (const [key, value] of Object.entries(params)) {
      if (value && key !== pageParam) q.set(key, value);
    }
    q.set(pageParam, String(next));
    return `${basePath}?${q.toString()}`;
  }

  const labels: PaginationLabels = {
    range: (from, to, all) => t("range", { from: String(from), to: String(to), total: String(all) }),
    pageOf: (current, pageCount) => t("pageOf", { page: String(current), pageCount: String(pageCount) }),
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
      onPageChange={(next) => router.push(hrefFor(next))}
      labels={labels}
    />
  );
}
