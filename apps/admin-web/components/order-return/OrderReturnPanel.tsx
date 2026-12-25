import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Skeleton } from "@ecommerce/ui/primitives/Skeleton";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";

import { apiGet, apiGetSafe, getGrantedPermissions } from "@/lib/api";
import { toPage, type OrderDetailDto, type Page } from "@/lib/order";
import {
  RETURN_API,
  RETURN_PERMISSIONS,
  readReturnError,
  returnApiQuery,
  returnMoney,
  type OrderReturnDto,
  type ReturnError,
} from "@/lib/order-return";
import { RETURN_ACTION_PERMISSIONS } from "@/lib/order-return-actions";
import {
  ORDER_PARTIALLY_RETURNED,
  canRequestReturn,
  canViewReturns,
  liveReturns,
  returnCreateBlock,
  type WarehouseOption,
} from "@/lib/order-return-create";
import type { components } from "@ecommerce/api-client/schema";
import { CreateReturn } from "./CreateReturn";
import { ReturnListTable } from "./ReturnListTable";

type WarehouseDto = components["schemas"]["eCommerce.Application.Contracts.Inventory.WarehouseDto"];

/** Một đơn chỉ có vài phiếu (phiếu huỷ cộng dồn); vượt trần thì dẫn sang danh sách đã lọc. */
const PANEL_LIMIT = 50;

export function OrderReturnPanelSkeleton({ label }: { label: string }) {
  return (
    <Card className="mt-3 space-y-3" role="status" aria-label={label} data-testid="order-return-loading">
      <Skeleton width="30%" height={16} />
      <Skeleton width="100%" height={14} />
    </Card>
  );
}

/** Kho đang hoạt động; không đọc được danh sách thì còn kho của đơn. */
async function loadWarehouses(orderWarehouseId: string | null): Promise<WarehouseOption[]> {
  const all = await apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []);
  const active = all
    .filter((w) => w.isActive && w.id)
    .map((w) => ({ id: w.id!, label: [w.code, w.name].filter(Boolean).join(" · ") || w.id!.slice(0, 8) }));

  if (active.length > 0 || !orderWarehouseId) return active;
  return [{ id: orderWarehouseId, label: orderWarehouseId.slice(0, 8) }];
}

/**
 * **Khối "Phiếu trả" của đơn** (`SAL-006-arch` §7): danh sách phiếu, số đã hoàn hiện riêng và nút tạo phiếu.
 * Đơn chưa có phiếu là **empty** (hướng dẫn), khác lỗi tải.
 */
export async function OrderReturnPanel({
  business,
  order,
  retryHref,
}: {
  business: string;
  order: OrderDetailDto;
  retryHref: string;
}) {
  const granted = await getGrantedPermissions([
    ...new Set([...Object.values(RETURN_PERMISSIONS), RETURN_ACTION_PERMISSIONS.request]),
  ]);
  if (!canViewReturns(granted)) return null;

  const t = await getTranslations("common.orderReturns");
  const tc = await getTranslations("common");
  const orderId = order.id ?? "";
  const listHref = `/${business}/order/returns?orderId=${encodeURIComponent(orderId)}`;

  let trang: Page<OrderReturnDto> | null = null;
  let loi: ReturnError | null = null;

  try {
    const query = returnApiQuery(
      { status: "", goodsStatus: "", refundStatus: "", orderId, from: "", to: "", page: 1 },
      PANEL_LIMIT,
    );
    trang = toPage<OrderReturnDto>(
      await apiGet<{ items?: OrderReturnDto[] | null; totalCount?: number }>(`${RETURN_API}?${query}`),
    );
  } catch (e) {
    loi = readReturnError(e);
  }

  const block = returnCreateBlock(order);
  const canCreate = trang !== null && block === null && canRequestReturn(granted);
  const warehouses = canCreate ? await loadWarehouses(order.warehouseId ?? null) : [];
  const rows = trang?.items ?? [];

  return (
    <Card as="section" className="mt-3 space-y-3" data-testid="order-return-panel">
      <h2 className="font-semibold">{t("orderPanel.title")}</h2>

      <CreateReturn
        business={business}
        orderId={orderId}
        orderWarehouseId={order.warehouseId ?? null}
        lines={order.lines ?? []}
        warehouses={warehouses}
        canCreate={canCreate}
      />

      {loi?.kind === "denied" ? (
        <Alert tone="info" data-testid="return-view-denied">
          {t("viewDenied")}
        </Alert>
      ) : loi ? (
        <div className="space-y-2" data-testid="order-return-load-error">
          <ErrorState
            title={t("list.loadError")}
            description={loi.message ?? t("network")}
            code={loi.code ?? (loi.status ? `HTTP ${loi.status}` : undefined)}
          />
          <Button asChild variant="secondary">
            <Link href={retryHref}>{tc("retry")}</Link>
          </Button>
        </div>
      ) : rows.length === 0 ? (
        <div data-testid="order-return-empty">
          <EmptyState title={t("orderPanel.empty")} description={t(`orderPanel.hint.${block ?? "allowed"}`)} />
        </div>
      ) : (
        <>
          {Number(order.returnStatus) === ORDER_PARTIALLY_RETURNED ? (
            <Alert tone="info" data-testid="order-return-partial">
              {t("orderPanel.partial")}
            </Alert>
          ) : null}
          <ul className="space-y-1" data-testid="order-return-refunded">
            {liveReturns(rows).map((phieu) => (
              <li key={phieu.id} className="font-semibold tabular">
                {t("orderPanel.refunded", {
                  number: phieu.returnNumber ?? tc("notAvailable"),
                  refunded: returnMoney(phieu.refundedAmount, phieu.refundCurrency),
                  proposed: returnMoney(phieu.refundProposedAmount, phieu.refundCurrency),
                })}
              </li>
            ))}
          </ul>
          <ReturnListTable business={business} rows={rows} compact />
          {block ? <p className="text-[12px]">{t(`orderPanel.hint.${block}`)}</p> : null}
          {(trang?.total ?? 0) > rows.length ? (
            <Link href={listHref} style={{ color: "var(--link-text)" }}>
              {t("orderPanel.seeAll", { total: String(trang?.total ?? 0) })}
            </Link>
          ) : null}
        </>
      )}
    </Card>
  );
}
