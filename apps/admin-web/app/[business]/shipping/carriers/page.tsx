import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import { DUONG_DAN_API_VAN_DON } from "@/lib/shipping";
import { QUYEN_HANG_VAN_CHUYEN, type CarrierDto } from "@/lib/shipping-catalog";
import { MaTraCuu } from "@/components/shipping/MaTraCuu";
import { CarrierManager } from "@/components/shipping/CarrierManager";

/**
 * **HÃNG VẬN CHUYỂN** (`/{business}/shipping/carriers`) — `SHP-001` §10 "Màn hình cấu hình hãng".
 * Đọc `Carriers.View`; sửa (`PUT`) cần `Carriers.Manage` — server kiểm, ẩn nút ≠ kiểm quyền (F6).
 * 🚨 BR-015: không hiển thị/nhập token; "Khối cấu hình" chỉ chỉ đường tra. Ba trạng thái: loading = `loading.tsx` ·
 * empty (chưa có hãng — KHÔNG phải lỗi) · error (`ErrorState` + mã + thử lại).
 */
export default async function ShippingCarriersPage({ params }: { params: Promise<{ business: string }> }) {
  const { business } = await params;
  const t = await getTranslations("common.shippingCatalog.carriers");
  const tPage = await getTranslations("common.pageHeader");
  const tc = await getTranslations("common");
  const ts = await getTranslations("common.shipping");

  const granted = await getGrantedPermissions([QUYEN_HANG_VAN_CHUYEN.carriersView, QUYEN_HANG_VAN_CHUYEN.carriersManage]);
  const header = <PageHeader title={t("title")} labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }} />;

  if (!granted.has(QUYEN_HANG_VAN_CHUYEN.carriersView)) {
    return (
      <div className="space-y-3" data-testid="shipping-carriers">
        {header}
        <Alert tone="info" data-testid="carriers-view-denied">
          {t("viewDenied")}
        </Alert>
      </div>
    );
  }

  let items: CarrierDto[];
  try {
    const kq = await apiGet<{ items?: CarrierDto[] | null }>(`${DUONG_DAN_API_VAN_DON}/carriers`);
    if (!Array.isArray(kq?.items)) throw new Error("shape");
    items = kq.items;
  } catch (e) {
    const co = e instanceof ApiError;
    return (
      <div className="space-y-3" data-testid="shipping-carriers">
        {header}
        <div className="space-y-2" data-testid="carriers-error">
          <ErrorState
            title={t("loadError")}
            description={co ? e.message : t("network")}
            code={co ? (e.code ?? `HTTP ${e.status}`) : undefined}
          />
          <MaTraCuu
            label={co && e.correlationId ? ts("errors.correlation", { id: e.correlationId }) : null}
            testId="carriers-error-correlation"
          />
          <Button asChild variant="secondary">
            <Link href={`/${business}/shipping/carriers`} data-testid="carriers-retry">
              {tc("retry")}
            </Link>
          </Button>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-3" data-testid="shipping-carriers">
      {header}
      <Alert tone="info" data-testid="carriers-secret-note">
        {t("secretNote")}
      </Alert>
      {items.length === 0 ? (
        <Card data-testid="carriers-empty">
          <EmptyState title={t("empty.title")} description={t("empty.description")} />
        </Card>
      ) : (
        <CarrierManager items={items} canManage={granted.has(QUYEN_HANG_VAN_CHUYEN.carriersManage)} />
      )}
    </div>
  );
}
