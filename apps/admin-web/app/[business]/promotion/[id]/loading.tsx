import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải chi tiết khuyến mãi** — trạng thái `loading` (F3/F6, `nextjs-admin-rules`).
 */
export default async function Loading() {
  const t = await getTranslations("common.promotions");
  return <PageSkeleton variant="detail" label={t("loading")} />;
}
