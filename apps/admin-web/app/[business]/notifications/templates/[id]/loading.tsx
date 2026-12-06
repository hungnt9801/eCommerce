import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải mẫu để soạn version** — trạng thái `loading` (F3/F6).
 */
export default async function Loading() {
  const t = await getTranslations("common.notifications");
  return <PageSkeleton variant="form" label={t("loading")} />;
}
