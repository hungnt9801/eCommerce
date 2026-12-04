import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import {
  type NotificationTemplateDto,
  QUYEN,
  nhanKenh,
  toPage,
} from "@/lib/notification";
import { TemplateVersionEditor } from "@/components/notification/TemplateVersionEditor";

/**
 * **SOẠN VERSION CHO MỘT MẪU** (`/{business}/notifications/templates/{id}`) — `NOT-001`.
 *
 * ⚠️ **`docDeviation` (giữ nguyên):** chưa có `GET /templates/{id}` — trang tải
 * danh sách `pageSize=200` rồi tìm theo id.
 *
 * Lỗi cấp trang ⇒ `ErrorState` **không** `onRetry` + `<Link>` sibling
 * (`docs/ui/08-chuyen-dot-1.md` §3.1). Chưa thấy ⇒ `EmptyState`.
 */
const PAGE_SIZE = 200;

export default async function NotificationTemplateEditorPage({
  params,
}: {
  params: Promise<{ business: string; id: string }>;
}) {
  const { business, id } = await params;
  const t = await getTranslations("common.notifications.templates");
  const tPage = await getTranslations("common.pageHeader");
  const te = await getTranslations("common.notifications.enums");

  const [granted, ketQua] = await Promise.all([
    getGrantedPermissions([QUYEN.templatesPublish]),
    taiMot(id),
  ]);

  return (
    <div className="space-y-3" data-testid="notif-template-detail">
      <PageHeader
        title={t("edit.title")}
        backHref={`/${business}/notifications/templates`}
        labels={{ breadcrumb: tPage("breadcrumb"), back: t("edit.back") }}
      />

      {ketQua.loi ? (
        <div className="space-y-2">
          <ErrorState
            title={t("edit.loadError", { code: ketQua.ma ? ` (${ketQua.ma})` : "" })}
            description={ketQua.thongDiep}
          />
          <Button asChild variant="secondary">
            <Link href={`/${business}/notifications/templates`}>{t("edit.back")}</Link>
          </Button>
        </div>
      ) : !ketQua.template ? (
        <EmptyState
          title={t("edit.notFound", { id })}
          action={
            <Button asChild variant="secondary">
              <Link href={`/${business}/notifications/templates`}>{t("edit.back")}</Link>
            </Button>
          }
        />
      ) : (
        <>
          <div className="text-[13px]">
            <b>{ketQua.template.code}</b> — {ketQua.template.name}{" "}
            <span style={{ color: "var(--text-muted-strong)" }}>
              ({nhanKenh(ketQua.template.channelKind, te)})
            </span>
          </div>
          {/* `Can` chọn nhánh quyền; fallback giữ trình soạn chỉ-đọc. */}
          <Can
            permission={QUYEN.templatesPublish}
            granted={granted}
            fallback={
              <TemplateVersionEditor
                business={business}
                template={ketQua.template}
                coQuyenPublish={false}
              />
            }
          >
            <TemplateVersionEditor
              business={business}
              template={ketQua.template}
              coQuyenPublish
            />
          </Can>
        </>
      )}
    </div>
  );
}

async function taiMot(id: string): Promise<{
  template: NotificationTemplateDto | null;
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
    const template = trang.items.find((row) => row.id === id) ?? null;
    return { template, loi: false, ma: null, thongDiep: "" };
  } catch (e) {
    const ma = e instanceof ApiError ? e.code : null;
    const thongDiep =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API (mất mạng hoặc host chưa chạy?)";
    return { template: null, loi: true, ma, thongDiep };
  }
}
