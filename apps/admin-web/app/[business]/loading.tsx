import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải Trang chủ** — trạng thái `loading` (BR-24/X3).
 * Không phải empty, không phải error: chỉ là "đang tải".
 */
export default async function Loading() {
  const t = await getTranslations("dashboard");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
