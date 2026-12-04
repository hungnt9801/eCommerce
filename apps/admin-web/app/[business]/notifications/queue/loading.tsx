import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải hàng đợi thông báo** — trạng thái `loading` (F3/F6).
 */
export default async function Loading() {
  const t = await getTranslations("common.notifications");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
