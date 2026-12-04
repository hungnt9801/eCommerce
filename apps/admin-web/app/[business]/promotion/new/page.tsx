import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { getGrantedPermissions } from "@/lib/api";
import { QUYEN } from "@/lib/promotion";
import { PromotionForm } from "@/components/promotion/PromotionForm";

/**
 * **TẠO KHUYẾN MÃI MỚI** (`/{business}/promotion/new`) — `PRO-002`.
 * Ẩn form khi thiếu quyền `Promotions.Manage` — server vẫn là cửa chặn.
 *
 * 🔒 D5/D6: chỉ đổi lớp trình bày.
 */
export default async function NewPromotionPage({ params }: { params: Promise<{ business: string }> }) {
  const { business } = await params;
  const t = await getTranslations("common.promotions.create");
  const tPage = await getTranslations("common.pageHeader");
  const granted = await getGrantedPermissions([QUYEN.manage]);

  return (
    <div className="space-y-3" data-testid="promo-new">
      <PageHeader
        title={t("title")}
        backHref={`/${business}/promotion`}
        labels={{ breadcrumb: tPage("breadcrumb"), back: t("back") }}
      />

      <Can
        permission={QUYEN.manage}
        granted={granted}
        fallback={<Alert tone="danger">{t("denied")}</Alert>}
      >
        <PromotionForm business={business} />
      </Can>
    </div>
  );
}
