import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải danh sách mẫu thông báo** — trạng thái `loading` (F3/F6, `nextjs-admin-rules`).
 * Không phải empty, không phải error: chỉ là "đang tải".
 */
export default async function Loading() {
  const t = await getTranslations("common.notifications");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
