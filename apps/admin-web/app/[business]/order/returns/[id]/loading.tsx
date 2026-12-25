import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

/** Skeleton khi tải chi tiết phiếu trả. */
export default async function Loading() {
  const t = await getTranslations("common");
  return <PageSkeleton variant="detail" label={t("loading")} />;
}
