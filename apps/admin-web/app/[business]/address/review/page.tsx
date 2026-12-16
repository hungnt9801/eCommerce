import Link from "next/link";
import { redirect } from "next/navigation";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { DUONG_DAN_API, type AddressReviewDto, queryHangDoi, taiTrang } from "@/lib/address";
import { apiGet } from "@/lib/api";
import { int, vnDateToUtcIso } from "@/lib/format";
import { AddressPager } from "@/components/address/AddressPager";
import { ReviewFilterForm } from "@/components/address/ReviewFilterForm";
import { ReviewQueue } from "@/components/address/ReviewQueue";

/**
 * **XÁC NHẬN ĐỊA CHỈ** (`/{business}/address/review`) — `ADDR-003` §10.1, tenant.
 * Mặc định lọc `Pending`; số "đang chờ xác nhận" = `total` của chính truy vấn danh sách (`D-96` (5)).
 * Quyền `Addresses.Normalization.Review` do API kiểm; `403` ⇒ màn báo không có quyền.
 */
export default async function AddressReviewPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.addressReview");
  const tPage = await getTranslations("common.pageHeader");
  const tCommon = await getTranslations("common");

  const mot = (k: string): string => (typeof sp[k] === "string" ? (sp[k] as string) : "");
  const status = mot("status") || "Pending";
  const reasonCode = mot("reasonCode");
  const from = mot("from");
  const to = mot("to");
  const sourceType = mot("sourceType").trim();
  const page = Math.max(1, Math.trunc(Number(mot("page"))) || 1);
  const basePath = `/${business}/address/review`;
  const filtered = status !== "Pending" || Boolean(reasonCode || from || to || sourceType);

  const query = queryHangDoi({
    status,
    reasonCode,
    // Ngày người dùng chọn là giờ VN ⇒ đổi sang UTC.
    tuNgayUtc: from ? vnDateToUtcIso(from) : null,
    denNgayUtc: to ? vnDateToUtcIso(to, true) : null,
    sourceEntityType: sourceType,
    page,
  });
  const ketQua = await taiTrang<AddressReviewDto>(() => apiGet(`${DUONG_DAN_API}/review-queue?${query}`));
  const urlParams = { status, reasonCode, from, to, sourceType };

  // Ca cuối của trang vừa được xử lý ⇒ quay về trang 1 thay vì hiện trang trống.
  if (ketQua.loai === "ok" && page > 1 && ketQua.trang.items.length === 0 && ketQua.trang.total > 0) {
    redirect(`${basePath}?${new URLSearchParams(urlParams).toString()}`);
  }

  const moTa =
    ketQua.loai === "ok"
      ? t(status === "Pending" ? "pendingCount" : "totalCount", { total: int(ketQua.trang.total) })
      : undefined;

  return (
    <div className="space-y-3" data-testid="address-review">
      <PageHeader
        title={t("title")}
        description={moTa}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
      />

      {ketQua.loai === "tuChoi" ? (
        <Alert tone="info">{t("denied")}</Alert>
      ) : (
        <>
          <ReviewFilterForm
            action={basePath}
            status={status}
            reasonCode={reasonCode}
            from={from}
            to={to}
            sourceType={sourceType}
            filtered={filtered}
          />

          {ketQua.loai === "loi" ? (
            <div className="space-y-2">
              <ErrorState title={t("loadError")} description={ketQua.chiTiet ?? t("network")} />
              <Button asChild variant="secondary">
                <Link href={`${basePath}?${new URLSearchParams({ ...urlParams, page: String(page) }).toString()}`}>
                  {tCommon("retry")}
                </Link>
              </Button>
            </div>
          ) : (
            <>
              <ReviewQueue items={ketQua.trang.items} filtered={filtered} />
              <AddressPager
                basePath={basePath}
                params={urlParams}
                page={page}
                total={ketQua.trang.total}
                pageSize={ketQua.trang.pageSize}
              />
            </>
          )}
        </>
      )}
    </div>
  );
}
