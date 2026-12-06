import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import { type NotificationTemplateDto, QUYEN, toPage } from "@/lib/notification";
import { TemplateTable } from "@/components/notification/TemplateTable";

/**
 * **DANH SÁCH MẪU THÔNG BÁO** (`/{business}/notifications/templates`) — `NOT-001`.
 *
 * Server Component tải một trang `pageSize=200` (trần paging); lọc theo
 * kênh/mục đích/trạng thái ở client (`TemplateTable`). Ba trạng thái:
 * loading (`loading.tsx`) · empty (hướng dẫn tạo, không phải lỗi) · error
 * (`DataTable` + `Thử lại`).
 *
 * 🔒 D5/D6: URL/lời gọi API/`pageSize`/`<Can>` giữ nguyên; chỉ đổi trình bày.
 */
const PAGE_SIZE = 200;

export default async function NotificationTemplatesPage({
  params,
}: {
  params: Promise<{ business: string }>;
}) {
  const { business } = await params;
  const t = await getTranslations("common.notifications.templates");
  const tPage = await getTranslations("common.pageHeader");

  const [granted, ketQua] = await Promise.all([
    getGrantedPermissions([QUYEN.templatesManage, QUYEN.templatesPublish]),
    taiDanhSach(),
  ]);

  const coQuyenPublish = granted.has(QUYEN.templatesPublish);

  return (
    <div className="space-y-3" data-testid="notif-templates">
      <PageHeader
        title={t("list.title")}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
        actions={
          <Can
            permission={QUYEN.templatesManage}
            granted={granted}
            fallback={
              <span className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
                {t("list.manageDenied")}
              </span>
            }
          >
            <Button asChild variant="primary">
              <Link href={`/${business}/notifications/templates/new`}>{t("list.create")}</Link>
            </Button>
          </Can>
        }
      />

      <TemplateTable
        business={business}
        items={ketQua.trang.items}
        total={ketQua.trang.total}
        coQuyenPublish={coQuyenPublish}
        error={ketQua.loi ? ketQua.thongDiep : null}
      />
    </div>
  );
}

async function taiDanhSach(): Promise<{
  trang: { items: NotificationTemplateDto[]; total: number; page: number; pageSize: number };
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

    return { trang: toPage(raw), loi: false, ma: null, thongDiep: "" };
  } catch (e) {
    const ma = e instanceof ApiError ? e.code : null;
    const thongDiep =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API (mất mạng hoặc host chưa chạy?)";

    return { trang: { items: [], total: 0, page: 1, pageSize: PAGE_SIZE }, loi: true, ma, thongDiep };
  }
}
