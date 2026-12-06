import { getTranslations } from "next-intl/server";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ReturnForm } from "@/components/pos/ReturnForm";

/**
 * **Màn #14 — Trả hàng** (`/{business}/pos/return`) — `04 §5` màn #14.
 * `Breadcrumb` (qua `PageHeader`) + `PageHeader` + `ReturnForm`; heading giữ Trả hàng.
 * 📌 P0 **chỉ trả từ hoá đơn** (`D-42`): trả không hoá đơn không đảo được công nợ ⇒ ghi ở `handover-n7` §5.
 */
export default async function PosReturnPage({ params }: { params: Promise<{ business: string }> }) {
  const { business } = await params;
  const t = await getTranslations("common.pos");
  const tPage = await getTranslations("common.pageHeader");

  return (
    <div className="space-y-3">
      <PageHeader
        title={t("return.title")}
        breadcrumb={[
          { label: t("return.breadcrumbSell"), href: `/${business}/pos/bill` },
          { label: t("return.title") },
        ]}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
      />

      <ReturnForm business={business} />
    </div>
  );
}
