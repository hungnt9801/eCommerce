import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/**
 * **Skeleton khi tải màn Nhân viên** — trạng thái `loading` (`UI-48` §3.14, BR-24).
 */
export default async function Loading() {
  const t = await getTranslations("common");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
