import { getTranslations } from "next-intl/server";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";

export default async function Loading() {
  const t = await getTranslations("common");
  return <PageSkeleton variant="list" label={t("loading")} />;
}
