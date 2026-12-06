import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải chi tiết đơn** — trạng thái `loading` (`UI-49` §3.3, BR-24).
 * Không phải empty, không phải error: chỉ là "đang tải".
 */
export default async function Loading() {
  const t = await getTranslations("common");
  return <PageSkeleton variant="detail" label={t("loading")} />;
}
