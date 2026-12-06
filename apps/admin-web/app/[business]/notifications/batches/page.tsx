import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, apiGetSafe, getGrantedPermissions } from "@/lib/api";
import {
  type MeResult,
  type NotificationTemplateDto,
  QUYEN,
  toPage,
} from "@/lib/notification";
import { BatchForm } from "@/components/notification/BatchForm";
import { BatchApprove } from "@/components/notification/BatchApprove";

/**
 * **LÔ GỬI** (`/{business}/notifications/batches`) — `NOT-001`.
 *
 * Tạo lô cần `Notification.Batches.Create`; duyệt lô cần
 * `Notification.Batches.Approve` (tách nhiệm vụ, `D-198`). `currentUserId` lấy
 * từ `/system/me` để UI biết người tạo không tự duyệt.
 *
 * 🔒 D5/D6: giữ 3 lời gọi API, `?batchId=`, `<Can>` và hành vi; chỉ đổi trình bày.
 */
const PAGE_SIZE = 200;

export default async function NotificationBatchesPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.notifications.batches");
  const tPage = await getTranslations("common.pageHeader");
  const tCommon = await getTranslations("common");
  const batchId = typeof sp.batchId === "string" ? sp.batchId : "";

  const [granted, me, templates] = await Promise.all([
    getGrantedPermissions([QUYEN.batchesCreate, QUYEN.batchesApprove]),
    apiGetSafe<MeResult>("/api/v1/system/me", {}),
    taiTemplates(),
  ]);

  const coQuyenDuyet = granted.has(QUYEN.batchesApprove);
  const currentUserId = me.userId ?? null;

  return (
    <div className="space-y-3" data-testid="notif-batches">
      <PageHeader
        title={t("title")}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
        actions={
          <Button asChild variant="secondary">
            <Link href={`/${business}/notifications/queue`}>{t("queue")}</Link>
          </Button>
        }
      />

      <Alert tone="info">{t("note")}</Alert>

      {templates.loi ? (
        <div className="space-y-2">
          <ErrorState
            title={t("loadTemplatesError", { code: templates.ma ? ` (${templates.ma})` : "" })}
            description={templates.thongDiep}
          />
          <Button asChild variant="secondary">
            <Link href={`/${business}/notifications/batches`}>{tCommon("retry")}</Link>
          </Button>
        </div>
      ) : (
        <Can
          permission={QUYEN.batchesCreate}
          granted={granted}
          fallback={<Alert tone="info">{t("createDenied")}</Alert>}
        >
          <BatchForm
            business={business}
            templates={templates.items}
            total={templates.total}
            currentUserId={currentUserId}
          />
        </Can>
      )}

      <BatchApprove business={business} coQuyenDuyet={coQuyenDuyet} initialBatchId={batchId} />
    </div>
  );
}

async function taiTemplates(): Promise<{
  items: NotificationTemplateDto[];
  total: number;
  loi: boolean;
  ma: string | null;
  thongDiep: string;
}> {
  try {
    const raw = await apiGet<{
      items?: NotificationTemplateDto[] | null;
      total?: number;
      page?: number;
      pageSize?: number;
    }>(`/api/v1/notifications/templates?page=1&pageSize=${PAGE_SIZE}`);

    const trang = toPage(raw);
    return { items: trang.items, total: trang.total, loi: false, ma: null, thongDiep: "" };
  } catch (e) {
    const ma = e instanceof ApiError ? e.code : null;
    const thongDiep =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API (mất mạng hoặc host chưa chạy?)";
    return { items: [], total: 0, loi: true, ma, thongDiep };
  }
}
