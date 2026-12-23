import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Skeleton } from "@ecommerce/ui/primitives/Skeleton";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import { QUYEN_COD, quyenCod, type CodAdjustmentDto, type CodDto } from "@/lib/cod";
import { DUONG_DAN_API_VAN_DON, type ShippingPage } from "@/lib/shipping";
import { CodView, type LoiTai } from "./CodView";
import { MaTraCuu } from "./MaTraCuu";

/** Skeleton **loading** của khối Tiền thu hộ (`<Suspense fallback>`). */
export function CodPanelSkeleton({ label }: { label: string }) {
  return (
    <Card className="space-y-3" role="status" aria-label={label} data-testid="cod-loading">
      <Skeleton width="30%" height={16} />
      <Skeleton width="80%" height={14} />
      <Skeleton width="60%" height={14} />
    </Card>
  );
}

function moTa(e: unknown, fallback: string): LoiTai {
  return e instanceof ApiError
    ? { text: e.message, code: e.code ?? `HTTP ${e.status}`, correlationId: e.correlationId }
    : { text: fallback, code: null, correlationId: null };
}

/**
 * **Khối Tiền thu hộ** — server component: đọc `ShipmentCodDto` + lịch sử yêu cầu đổi qua BFF (token server-side).
 * loading = `CodPanelSkeleton` · empty = chưa có yêu cầu nào (trong `CodView`) · error = `ErrorState` + mã + thử lại.
 */
export async function CodPanel({
  shipmentId,
  coMaHang,
  retryHref,
}: {
  shipmentId: string;
  coMaHang: boolean;
  retryHref: string;
}) {
  const t = await getTranslations("common.cod");
  const tc = await getTranslations("common");
  const granted = await getGrantedPermissions(Object.values(QUYEN_COD));

  if (!granted.has(QUYEN_COD.view)) {
    return (
      <Alert tone="info" data-testid="cod-view-denied">
        {t("viewDenied")}
      </Alert>
    );
  }

  const base = `${DUONG_DAN_API_VAN_DON}/shipments/${encodeURIComponent(shipmentId)}`;
  const [codKq, lichSuKq] = await Promise.allSettled([
    apiGet<CodDto>(`${base}/cod`),
    apiGet<ShippingPage<CodAdjustmentDto>>(`${base}/cod-adjustments?MaxResultCount=100`),
  ]);

  if (codKq.status === "rejected") {
    const loi = moTa(codKq.reason, t("errors.network"));
    return (
      <Card className="space-y-2" data-testid="cod-error">
        <ErrorState title={t("loadError")} description={loi.text} code={loi.code ?? undefined} />
        <MaTraCuu
          label={loi.correlationId ? t("errors.correlation", { id: loi.correlationId }) : null}
          testId="cod-error-correlation"
        />
        <Button asChild variant="secondary">
          <Link href={retryHref} data-testid="cod-retry">
            {tc("retry")}
          </Link>
        </Button>
      </Card>
    );
  }

  const items = lichSuKq.status === "fulfilled" ? (lichSuKq.value.items ?? []) : [];
  return (
    <CodView
      shipmentId={shipmentId}
      cod={codKq.value}
      items={items}
      total={lichSuKq.status === "fulfilled" ? (lichSuKq.value.totalCount ?? items.length) : 0}
      historyError={lichSuKq.status === "rejected" ? moTa(lichSuKq.reason, t("errors.network")) : null}
      coMaHang={coMaHang}
      quyen={quyenCod(granted)}
      retryHref={retryHref}
    />
  );
}
