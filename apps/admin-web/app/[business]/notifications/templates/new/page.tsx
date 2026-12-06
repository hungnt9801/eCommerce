import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { getGrantedPermissions } from "@/lib/api";
import { QUYEN } from "@/lib/notification";
import { TemplateForm } from "@/components/notification/TemplateForm";

/**
 * **TẠO MẪU THÔNG BÁO MỚI** (`/{business}/notifications/templates/new`) — `NOT-001`.
 * Ẩn form khi thiếu quyền `Notification.Templates.Manage` — server vẫn là cửa chặn.
 *
 * 🔒 D5/D6: chỉ đổi lớp trình bày.
 */
export default async function NewNotificationTemplatePage({
  params,
}: {
  params: Promise<{ business: string }>;
}) {
  const { business } = await params;
  const t = await getTranslations("common.notifications.templates");
  const tPage = await getTranslations("common.pageHeader");
  const granted = await getGrantedPermissions([QUYEN.templatesManage]);

  return (
    <div className="space-y-3" data-testid="notif-templates-new">
      <PageHeader
        title={t("create.title")}
        backHref={`/${business}/notifications/templates`}
        labels={{ breadcrumb: tPage("breadcrumb"), back: t("create.back") }}
      />

      <Can
        permission={QUYEN.templatesManage}
        granted={granted}
        fallback={<Alert tone="danger">{t("create.denied")}</Alert>}
      >
        <TemplateForm business={business} />
      </Can>
    </div>
  );
}
