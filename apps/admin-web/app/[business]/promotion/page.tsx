import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import {
  type PromotionListItemDto,
  QUYEN,
  taoDanhSachQueryString,
  toPage,
} from "@/lib/promotion";
import { PromotionFilterForm } from "@/components/promotion/PromotionFilterForm";
import { PromotionListTable } from "@/components/promotion/PromotionListTable";

/**
 * **DANH SÁCH KHUYẾN MÃI** (`/{business}/promotion`) — `PRO-002`.
 *
 * `GET /api/v1/promotion` lọc + phân trang server-side, cỡ trang **50**
 * (`D-371` Q3). Cột "Đã dùng" đứng cạnh "Trần lượt". Ba trạng thái: loading
 * (`loading.tsx`) · empty (hướng dẫn) · error (`Thử lại`).
 *
 * 🔒 D5/D6: URL/tham số/lời gọi API/`<Can>` giữ nguyên; chỉ đổi trình bày.
 */
const PAGE_SIZE = 50;

export default async function PromotionListPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.promotions.list");
  const tPage = await getTranslations("common.pageHeader");

  const mot = (k: string): string => (typeof sp[k] === "string" ? (sp[k] as string) : "");

  const status = mot("status");
  const kind = mot("kind");
  const page = Math.max(1, Number(mot("page") || 1) || 1);

  const [granted, ketQua] = await Promise.all([
    getGrantedPermissions([QUYEN.manage]),
    taiDanhSach({
      status: status === "" ? null : Number(status),
      kind: kind === "" ? null : Number(kind),
      page,
    }),
  ]);

  const appliedCount = [status, kind].filter(Boolean).length;

  return (
    <div className="space-y-3" data-testid="promo-list">
      <PageHeader
        title={t("title")}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
        actions={
          <Can
            permission={QUYEN.manage}
            granted={granted}
            fallback={
              <span className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
                {t("manageDenied")}
              </span>
            }
          >
            <Button asChild variant="primary">
              <Link href={`/${business}/promotion/new`}>{t("create")}</Link>
            </Button>
          </Can>
        }
      />

      <PromotionFilterForm
        action={`/${business}/promotion`}
        status={status}
        kind={kind}
        total={ketQua.trang.total}
        appliedCount={appliedCount}
        resetHref={`/${business}/promotion`}
      />

      <PromotionListTable
        business={business}
        rows={ketQua.trang.items}
        page={page}
        total={ketQua.trang.total}
        status={status}
        kind={kind}
        error={ketQua.loi ? ketQua.thongDiep : null}
      />
    </div>
  );
}

async function taiDanhSach(loc: {
  status: number | null;
  kind: number | null;
  page: number;
}): Promise<{
  trang: { items: PromotionListItemDto[]; total: number; page: number; pageSize: number };
  loi: boolean;
  thongDiep: string;
}> {
  try {
    const raw = await apiGet<{
      items?: PromotionListItemDto[] | null;
      total?: number;
      page?: number;
      pageSize?: number;
    }>(
      `/api/v1/promotion?${taoDanhSachQueryString({
        status: loc.status,
        kind: loc.kind,
        page: loc.page,
        pageSize: PAGE_SIZE,
      })}`,
    );
    return { trang: toPage(raw), loi: false, thongDiep: "" };
  } catch (e) {
    const thongDiep =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API (mất mạng hoặc host chưa chạy?)";
    return {
      trang: { items: [], total: 0, page: loc.page, pageSize: PAGE_SIZE },
      loi: true,
      thongDiep,
    };
  }
}
