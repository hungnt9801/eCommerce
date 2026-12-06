import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import {
  type NhanI18n,
  type PromotionDetailDto,
  type PromotionRuleCatalogItemDto,
  QUYEN,
  nhanKieuGiam,
  nhanLoai,
  nhanTrangThai,
} from "@/lib/promotion";
import { dateTime, int, money, qty } from "@/lib/format";
import { TreeBuilder } from "@/components/promotion/TreeBuilder";

/**
 * **CHI TIẾT + DỰNG CÂY KHUYẾN MÃI** (`/{business}/promotion/{id}`) — `PRO-002`.
 *
 * 🚨 Trần cây (`Limits`) là nguồn **duy nhất** cho đồng hồ giới hạn (`D-288`):
 * tải lỗi hoặc thiếu `Limits` ⇒ không cho sửa, không fallback hằng số.
 *
 * Lỗi cấp trang ⇒ `ErrorState` không `onRetry` + `<Link>` sibling.
 */
export default async function PromotionDetailPage({
  params,
}: {
  params: Promise<{ business: string; id: string }>;
}) {
  const { business, id } = await params;
  const t = await getTranslations("common.promotions.detail");
  const tPage = await getTranslations("common.pageHeader");
  const tCommon = await getTranslations("common");
  const te = await getTranslations("common.promotions.enums");

  const [granted, chiTiet, catalog] = await Promise.all([
    getGrantedPermissions([QUYEN.manage, QUYEN.approve]),
    taiChiTiet(id),
    taiCatalog(),
  ]);

  const coQuyenDuyet = granted.has(QUYEN.approve);

  const loiTai = chiTiet.loi || catalog.loi;
  const thongDiepLoi = chiTiet.loi ? chiTiet.thongDiep : catalog.thongDiep;
  const detail = chiTiet.detail;

  return (
    <div className="space-y-3" data-testid="promo-detail">
      <PageHeader
        title={t("title")}
        backHref={`/${business}/promotion`}
        labels={{ breadcrumb: tPage("breadcrumb"), back: t("back") }}
      />

      {loiTai ? (
        <div className="space-y-2">
          <ErrorState title={t("loadError")} description={thongDiepLoi} />
          <Button asChild variant="secondary">
            <Link href={`/${business}/promotion/${id}`}>{t("retry")}</Link>
          </Button>
        </div>
      ) : !detail ? (
        <EmptyState
          title={t("notFound", { id })}
          action={
            <Button asChild variant="secondary">
              <Link href={`/${business}/promotion`}>{t("backList")}</Link>
            </Button>
          }
        />
      ) : !detail.limits ? (
        // 🚨 D-288: thiếu Limits ⇒ không dựng đồng hồ, không cho sửa cây.
        <Alert
          tone="danger"
          title={t("missingLimits")}
          actions={
            <Button asChild variant="secondary">
              <Link href={`/${business}/promotion`}>{t("backList")}</Link>
            </Button>
          }
        >
          {t("missingLimitsHint")}
        </Alert>
      ) : (
        <>
          <Card as="section">
            <DescriptionList columns={2}>
              <DescriptionItem term={t("fields.code")}>
                <span className="font-mono">{detail.code}</span>
              </DescriptionItem>
              <DescriptionItem term={t("fields.kind")}>{nhanLoai(detail.kind, te)}</DescriptionItem>
              <DescriptionItem term={t("fields.discountKind")}>{moTaGiam(detail, te)}</DescriptionItem>
              <DescriptionItem term={t("fields.status")}>
                {nhanTrangThai(detail.status, te)}
              </DescriptionItem>
              <DescriptionItem term={t("fields.minOrderAmount")}>
                {detail.minOrderAmount == null
                  ? tCommon("notAvailable")
                  : money(detail.minOrderAmount)}
              </DescriptionItem>
              <DescriptionItem term={t("fields.maxDiscountAmount")}>
                {detail.maxDiscountAmount == null
                  ? tCommon("notAvailable")
                  : money(detail.maxDiscountAmount)}
              </DescriptionItem>
              <DescriptionItem term={t("fields.usedCount")}>{int(detail.usedCount)}</DescriptionItem>
              <DescriptionItem term={t("fields.maxUsageTotal")}>
                {detail.maxUsageTotal == null ? t("unlimited") : int(detail.maxUsageTotal)}
              </DescriptionItem>
              <DescriptionItem term={t("fields.startsAt")}>
                {detail.startsAtUtc ? dateTime(detail.startsAtUtc) : tCommon("notAvailable")}
              </DescriptionItem>
              <DescriptionItem term={t("fields.endsAt")}>
                {detail.endsAtUtc ? dateTime(detail.endsAtUtc) : tCommon("notAvailable")}
              </DescriptionItem>
              <DescriptionItem term={t("fields.cumulative")}>
                {detail.isCumulative ? t("yes") : t("no")}
              </DescriptionItem>
              <DescriptionItem term={t("fields.treeVersion")}>
                {int(detail.treeVersion)}
              </DescriptionItem>
            </DescriptionList>
          </Card>

          <Can
            permission={QUYEN.manage}
            granted={granted}
            fallback={
              <TreeBuilder
                business={business}
                promotion={detail}
                catalog={catalog.catalog ?? []}
                coQuyenManage={false}
                coQuyenDuyet={coQuyenDuyet}
              />
            }
          >
            <TreeBuilder
              business={business}
              promotion={detail}
              catalog={catalog.catalog ?? []}
              coQuyenManage
              coQuyenDuyet={coQuyenDuyet}
            />
          </Can>
        </>
      )}
    </div>
  );
}

function moTaGiam(p: PromotionDetailDto, te: NhanI18n): string {
  if (p.discountKind === 0) return `${nhanKieuGiam(p.discountKind, te)} ${qty(p.discountValue)}%`;
  if (p.discountKind === 1) return `${nhanKieuGiam(p.discountKind, te)} ${money(p.discountValue)}`;
  return nhanKieuGiam(p.discountKind, te);
}

async function taiChiTiet(id: string): Promise<{
  detail: PromotionDetailDto | null;
  loi: boolean;
  thongDiep: string;
}> {
  try {
    const detail = await apiGet<PromotionDetailDto>(`/api/v1/promotion/${encodeURIComponent(id)}`);
    return { detail, loi: false, thongDiep: "" };
  } catch (e) {
    if (e instanceof ApiError && e.status === 404) {
      return { detail: null, loi: false, thongDiep: "" };
    }
    return { detail: null, loi: true, thongDiep: moTaTai(e) };
  }
}

async function taiCatalog(): Promise<{
  catalog: PromotionRuleCatalogItemDto[] | null;
  loi: boolean;
  thongDiep: string;
}> {
  try {
    const catalog = await apiGet<PromotionRuleCatalogItemDto[]>(`/api/v1/promotion/rule-catalog`);
    return { catalog, loi: false, thongDiep: "" };
  } catch (e) {
    return { catalog: null, loi: true, thongDiep: moTaTai(e) };
  }
}

function moTaTai(e: unknown): string {
  return e instanceof ApiError
    ? e.code
      ? `${e.status} · ${e.code}`
      : `${e.status} · ${e.message}`
    : "không gọi được API (mất mạng hoặc host chưa chạy?)";
}
