import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải danh sách đơn** — trạng thái `loading` (`UI-49` §3.2, BR-24).
 * Không phải empty, không phải error: chỉ là "đang tải".
 */
export default async function Loading() {
  const t = await getTranslations("common");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
