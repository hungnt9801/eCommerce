import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải màn Điểm thưởng** — trạng thái `loading` (F3/F6). Không phải empty, không phải error.
 */
export default async function Loading() {
  const t = await getTranslations("common.loyalty");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
