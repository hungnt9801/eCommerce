import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/** Skeleton khi tải danh sách phiếu trả. */
export default async function Loading() {
  const t = await getTranslations("common");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
