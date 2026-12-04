import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải Báo cáo doanh thu** — trạng thái `loading` (BR-24/X3).
 * Không phải empty, không phải error: chỉ là "đang tải".
 */
export default async function Loading() {
  const t = await getTranslations("common.reports.revenue");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
