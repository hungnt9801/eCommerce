import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { DetailLayout } from "@ecommerce/ui/patterns/DetailLayout";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { apiGet, apiGetSafe, getGrantedPermissions } from "@/lib/api";
import { dateTime } from "@/lib/format";
import type { OrderDetailDto } from "@/lib/order";
import {
  RETURN_API,
  collectionState,
  readReturnError,
  returnOrderLabel,
  returnReasonText,
  returnWarehouseName,
  type OrderReturnDto,
  type OrderReturnHistoryDto,
  type ReturnError,
  type WarehouseDto,
} from "@/lib/order-return";
import { RETURN_ACTION_PERMISSIONS } from "@/lib/order-return-actions";
import { ReturnActions } from "@/components/order-return/ReturnActions";
import { ReturnStatusSummary } from "@/components/order-return/ReturnBadges";
import { ReturnLines, ReturnMoneySummary, ReturnRefunds } from "@/components/order-return/ReturnDetailSections";
import { ReturnHistoryTimeline } from "@/components/order-return/ReturnHistoryTimeline";

/** Trần `maxResultCount` của route lịch sử. */
const HISTORY_LIMIT = 200;

/** **Chi tiết phiếu trả** (`/{business}/order/returns/{id}`, `SAL-006` §10) + thao tác trên phiếu. */
export default async function OrderReturnDetailPage({
  params,
}: {
  params: Promise<{ business: string; id: string }>;
}) {
  const { business, id } = await params;
  const t = await getTranslations("common.orderReturns");
  const tc = await getTranslations("common");
  const tp = await getTranslations("common.pageHeader");
  const te = await getTranslations("common.orders.enums");
  const dash = tc("notAvailable");
  const listHref = `/${business}/order/returns`;
  const selfHref = `${listHref}/${id}`;
  const apiPath = `${RETURN_API}/${encodeURIComponent(id)}`;
  const headerLabels = { breadcrumb: tp("breadcrumb"), back: tp("back") };

  let phieu: OrderReturnDto | null = null;
  let loi: ReturnError | null = null;

  try {
    phieu = await apiGet<OrderReturnDto>(apiPath);
  } catch (e) {
    loi = readReturnError(e);
  }

  if (!phieu) {
    const title = loi?.kind === "notFound" ? t("detail.notFound") : t("detail.title");

    return (
      <div className="space-y-3" data-testid="return-detail">
        <PageHeader
          title={title}
          breadcrumb={[{ label: t("list.title"), href: listHref }, { label: title }]}
          labels={headerLabels}
        />

        {loi?.kind === "denied" ? (
          <Alert tone="info" data-testid="return-view-denied">
            {t("viewDenied")}
          </Alert>
        ) : loi?.kind === "notFound" ? (
          <ErrorState data-testid="return-not-found" title={t("detail.notFound")} />
        ) : (
          <div className="space-y-2" data-testid="return-detail-error">
            <ErrorState
              title={t("detail.loadError")}
              description={loi?.message ?? t("network")}
              code={loi?.code ?? (loi?.status ? `HTTP ${loi.status}` : undefined)}
            />
            <Button asChild variant="secondary">
              <Link href={selfHref}>{tc("retry")}</Link>
            </Button>
          </div>
        )}

        <Button asChild variant="secondary">
          <Link href={listHref}>{t("detail.backToList")}</Link>
        </Button>
      </div>
    );
  }

  // Lỗi đọc lịch sử phải khác "chưa có lịch sử".
  let history: { items: OrderReturnHistoryDto[]; total: number } | null = null;
  try {
    const raw = await apiGet<{ items?: OrderReturnHistoryDto[] | null; totalCount?: number }>(
      `${apiPath}/history?maxResultCount=${HISTORY_LIMIT}`,
    );
    history = { items: raw.items ?? [], total: raw.totalCount ?? 0 };
  } catch {
    history = null;
  }

  // Đơn và kho chỉ để hiển thị/cảnh báo: đọc hỏng không được làm sập màn phiếu.
  const [granted, order, warehouses] = await Promise.all([
    getGrantedPermissions(Object.values(RETURN_ACTION_PERMISSIONS)),
    phieu.orderId
      ? apiGetSafe<OrderDetailDto | null>(`/api/v1/orders/${encodeURIComponent(phieu.orderId)}`, null)
      : null,
    phieu.warehouseId ? apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []) : [],
  ]);
  const collection = collectionState(order);
  const link = { color: "var(--link-text)" };

  return (
    <div className="space-y-3" data-testid="return-detail">
      <PageHeader
        title={phieu.returnNumber ?? dash}
        breadcrumb={[{ label: t("list.title"), href: listHref }, { label: phieu.returnNumber ?? dash }]}
        description={
          <ReturnStatusSummary
            status={phieu.status}
            goodsStatus={phieu.goodsStatus}
            refundStatus={phieu.refundStatus}
          />
        }
        labels={headerLabels}
      />

      <DetailLayout
        main={
          <div className="space-y-3">
            <ReturnActions phieu={phieu} granted={[...granted]} collection={collection} />

            <Card as="section">
              <DescriptionList columns={2}>
                <DescriptionItem term={t("fields.order")}>
                  {phieu.orderId ? (
                    <Link href={`/${business}/order/manage/${phieu.orderId}`} style={link}>
                      {t("detail.openOrder", { number: returnOrderLabel(phieu) ?? dash })}
                    </Link>
                  ) : (
                    dash
                  )}
                </DescriptionItem>
                <DescriptionItem term={t("fields.channel")}>{phieu.channelCode || dash}</DescriptionItem>
                <DescriptionItem term={t("fields.collection")}>
                  <span data-testid="return-collection">
                    {collection === "unreadable"
                      ? t("collection.unreadable")
                      : te(`payment.${order?.paymentStatus}`)}
                  </span>
                </DescriptionItem>
                <DescriptionItem term={t("fields.reason")}>
                  {phieu.reasonCode ? returnReasonText(t, phieu.reasonCode) : dash}
                </DescriptionItem>
                <DescriptionItem term={t("fields.reasonText")}>{phieu.reasonText || dash}</DescriptionItem>
                <DescriptionItem term={t("fields.warehouse")}>
                  {phieu.warehouseId ? returnWarehouseName(warehouses, phieu.warehouseId) : dash}
                </DescriptionItem>
                <DescriptionItem term={t("fields.receivedAt")}>{dateTime(phieu.receivedAtUtc)}</DescriptionItem>
              </DescriptionList>
            </Card>

            <ReturnLines phieu={phieu} />
            <ReturnRefunds phieu={phieu} />

            <Card as="section" className="space-y-2" data-testid="return-history">
              <h2 className="font-semibold">{t("detail.history")}</h2>
              {history ? (
                <>
                  <ReturnHistoryTimeline history={history.items} />
                  {history.total > history.items.length ? (
                    <p className="text-[12px]">
                      {t("detail.historyTruncated", {
                        shown: String(history.items.length),
                        total: String(history.total),
                      })}
                    </p>
                  ) : null}
                </>
              ) : (
                <div className="space-y-2" data-testid="return-history-error">
                  <ErrorState title={t("detail.historyError")} />
                  <Button asChild variant="secondary">
                    <Link href={selfHref}>{tc("retry")}</Link>
                  </Button>
                </div>
              )}
            </Card>
          </div>
        }
        rail={<ReturnMoneySummary phieu={phieu} />}
      />
    </div>
  );
}
