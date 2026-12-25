import { Suspense } from "react";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { DetailLayout } from "@ecommerce/ui/patterns/DetailLayout";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { PageTabs, type PageTabsItem, type PageTabsRenderProps } from "@ecommerce/ui/patterns/PageTabs";

import { ApiError, apiGet, apiGetSafe } from "@/lib/api";
import { dateTime, money } from "@/lib/format";
import type { OrderDetailDto, OrderStatusHistoryDto } from "@/lib/order";
import { OrderActions } from "@/components/order/OrderActions";
import { OrderStatusBadge } from "@/components/order/OrderStatusBadge";
import { OrderHistoryTimeline, OrderLinesTable } from "@/components/order/OrderLinesTable";
import { OrderReturnPanel, OrderReturnPanelSkeleton } from "@/components/order-return/OrderReturnPanel";
import { OrderShipmentPanel, ShipmentPanelSkeleton } from "@/components/shipping/OrderShipmentPanel";

type TabKey = "info" | "lines" | "history" | "shipment";

/**
 * **Màn #11 — Chi tiết đơn** (`/{business}/order/manage/{id}`) — tab **động** theo giai đoạn đơn
 * (`nhanh-pos-module-map.md` §6.3).
 *
 * 📌 **Tab "Lịch trình"** chỉ hiện với đơn **đã gửi HVC** (`Chờ thu gom` trở đi) — đúng Nhanh: đơn còn trong
 * kho thì chưa có lịch trình vận chuyển nào để xem; hiện tab rỗng chỉ làm người dùng bấm vào rồi thất vọng.
 * 📌 **Tab "Xác nhận"** (đổi trạng thái) chỉ hiện khi **còn bước đi tiếp**; đơn đã kết thúc thì không.
 *
 * 🔒 `UI-49`/`U49-2` (`docs/ui/09-chuyen-dot-2.md` §3.3, BR-03/BR-04/BR-05/BR-07): chỉ đổi **lớp trình bày**
 *    sang `PageHeader`/`PageTabs`/`DetailLayout`/`DescriptionList`/`OrderLinesTable`/`Timeline`/`OrderActions`;
 *    giữ nguyên `?tab=`, 2 lời gọi API, điều kiện tab `history`, cảnh báo "đơn đã ở bước cuối" và mã `eCommerce:Order`.
 */
export default async function OrderDetailPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string; id: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business, id } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.orders.detail");
  const te = await getTranslations("common.orders.enums");
  const tl = await getTranslations("common.orders.list");
  const tc = await getTranslations("common");
  const tp = await getTranslations("common.pageHeader");
  const dash = tc("notAvailable");

  const tab = (typeof sp.tab === "string" ? sp.tab : "info") as TabKey;

  let loi: string | null = null;
  let don: OrderDetailDto | null = null;

  try {
    don = await apiGet<OrderDetailDto>(`/api/v1/orders/${id}`);
  } catch (e) {
    loi =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API";
  }

  if (!don) {
    return (
      <div className="space-y-3" data-testid="order-detail">
        <PageHeader
          title={t("notFound")}
          breadcrumb={[
            { label: tl("title"), href: `/${business}/order/manage` },
            { label: t("notFound") },
          ]}
          labels={{ breadcrumb: tp("breadcrumb"), back: t("back") }}
        />

        <ErrorState title={t("notFound")} description={loi ?? t("notFoundHint")} code={loi ?? undefined} />

        <Button asChild variant="secondary">
          <Link href={`/${business}/order/manage`}>{t("backToList")}</Link>
        </Button>
      </div>
    );
  }

  const lichSuRaw = await apiGetSafe<{ items?: OrderStatusHistoryDto[] | null }>(
    `/api/v1/orders/${id}/history?maxResultCount=50`,
    { items: [] },
  );

  const lichSu = lichSuRaw.items ?? [];

  // Đơn đã gửi HVC = trạng thái thực hiện từ `Chờ thu gom` (3) trở đi, trừ các trạng thái "còn ở shop".
  const daGuiHvc = [3, 4, 5, 6, 7, 8, 16, 17].includes(Number(don.fulfillmentStatus ?? -1));
  const conBuoc = (don.allowedTransitions ?? []).length > 0;

  const statusText = (value: OrderDetailDto["fulfillmentStatus"]): string =>
    value === null || value === undefined ? dash : te(`fulfillment.${value}`);
  const typeText = (value: OrderDetailDto["type"]): string =>
    value === null || value === undefined ? dash : te(`type.${value}`);
  const sourceText = (value: OrderDetailDto["source"]): string =>
    value === null || value === undefined ? dash : te(`source.${value}`);
  const paymentText = (value: OrderDetailDto["paymentStatus"]): string =>
    value === null || value === undefined ? dash : te(`payment.${value}`);
  const returnText = (value: OrderDetailDto["returnStatus"]): string =>
    value === null || value === undefined ? dash : te(`return.${value}`);
  const reasonText = (value: OrderDetailDto["reasonCode"]): string =>
    value === null || value === undefined ? dash : te(`reason.${value}`);

  const tabHref = (key: TabKey) => `/${business}/order/manage/${id}?tab=${key}`;

  const tabs: PageTabsItem[] = [
    { value: "info", label: t("tabInfo"), href: tabHref("info") },
    { value: "lines", label: t("tabLines", { count: String((don.lines ?? []).length) }), href: tabHref("lines") },
    { value: "history", label: t("tabHistory"), href: tabHref("history") },
    // `W20-3` (SHP-001 §10): tab Vận đơn luôn hiện — đơn chưa có vận đơn vẫn cần nút "Tạo vận đơn".
    { value: "shipment", label: t("tabShipment"), href: tabHref("shipment") },
  ].filter((item) => item.value !== "history" || daGuiHvc || lichSu.length > 0);

  const renderTabLink = (_item: PageTabsItem, props: PageTabsRenderProps) => (
    <Link href={props.href} className={props.className} aria-current={props["aria-current"]}>
      {props.children}
    </Link>
  );

  return (
    <div className="space-y-3" data-testid="order-detail">
      <PageHeader
        title={
          <span className="flex items-center gap-2">
            {don.number ?? dash}
            <OrderStatusBadge
              label={don.statusLabel ?? ""}
              status={don.fulfillmentStatus}
              isCancelled={don.isCancelled ?? false}
            />
          </span>
        }
        breadcrumb={[
          { label: tl("title"), href: `/${business}/order/manage` },
          { label: don.number ?? dash },
        ]}
        description={
          <>
            {typeText(don.type)} · {sourceText(don.source)} ·{" "}
            {t("createdAt", { date: dateTime(don.creationTime ?? null) })}
          </>
        }
        actions={
          <div className="text-right">
            <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("grandTotalLabel")}
            </div>
            <div className="text-[20px] font-semibold tabular">{money(don.grandTotal)}</div>
            <div className="text-[11px] tabular" style={{ color: "var(--text-muted-strong)" }}>
              {t("cod", { amount: money(don.codAmount) })}
            </div>
          </div>
        }
        labels={{ breadcrumb: tp("breadcrumb"), back: t("back") }}
      />

      {/* Tab động theo giai đoạn đơn */}
      <PageTabs
        items={tabs}
        value={tab}
        renderLink={renderTabLink}
        labels={{ nav: t("tabsNav") }}
      />

      <DetailLayout
        main={
          <>
            {tab === "info" && (
              <Card className="space-y-3">
                <DescriptionList columns={2}>
                  <DescriptionItem term={t("fields.status")}>{statusText(don.fulfillmentStatus)}</DescriptionItem>
                  <DescriptionItem term={t("fields.label")}>{don.statusLabel ?? dash}</DescriptionItem>
                  <DescriptionItem term={t("fields.payment")}>{paymentText(don.paymentStatus)}</DescriptionItem>
                  <DescriptionItem term={t("fields.return")}>{returnText(don.returnStatus)}</DescriptionItem>
                  <DescriptionItem term={t("fields.channel")}>{don.channelCode ?? dash}</DescriptionItem>
                  <DescriptionItem term={t("fields.warehouse")}>
                    {don.warehouseId ? don.warehouseId.slice(0, 8) : tl("noWarehouse")}
                  </DescriptionItem>
                  <DescriptionItem term={t("fields.carrier")}>{don.carrierCode ?? dash}</DescriptionItem>
                  <DescriptionItem term={t("fields.tracking")}>{don.trackingNumber ?? dash}</DescriptionItem>
                  <DescriptionItem term={t("fields.weight")}>
                    {don.weightGram !== null && don.weightGram !== undefined
                      ? t("weightGram", { value: String(don.weightGram) })
                      : dash}
                  </DescriptionItem>
                  <DescriptionItem term={t("fields.reason")}>{reasonText(don.reasonCode)}</DescriptionItem>
                </DescriptionList>

                <div className="border-t pt-3" style={{ borderColor: "var(--border)" }}>
                  <DescriptionList columns={2}>
                    <DescriptionItem term={t("fields.subtotal")} numeric>
                      {money(don.subtotal)}
                    </DescriptionItem>
                    <DescriptionItem term={t("fields.discount")} numeric>
                      {money(don.discountTotal)}
                    </DescriptionItem>
                    <DescriptionItem term={t("fields.vat")} numeric>
                      {money(don.taxTotal)}
                    </DescriptionItem>
                    <DescriptionItem term={t("fields.shipping")} numeric>
                      {money(don.shippingTotal)}
                    </DescriptionItem>
                    <DescriptionItem term={t("fields.shippingCustomer")} numeric>
                      {money(don.shippingFeeCustomer)}
                    </DescriptionItem>
                    <DescriptionItem term={t("fields.shippingActual")} numeric>
                      {money(don.shippingFeeActual)}
                    </DescriptionItem>
                  </DescriptionList>
                </div>

                {don.note && (
                  <div className="border-t pt-3" style={{ borderColor: "var(--border)" }}>
                    <div className="text-[11px]" style={{ color: "var(--text-muted)" }}>
                      {t("fields.note")}
                    </div>
                    <div className="whitespace-pre-wrap">{don.note}</div>
                  </div>
                )}

                <div
                  className="border-t pt-3 text-[11px] tabular"
                  style={{ borderColor: "var(--border)", color: "var(--text-muted)" }}
                >
                  {t("fields.records", {
                    f: String(don.fulfillmentVersion ?? 0),
                    p: String(don.paymentVersion ?? 0),
                    r: String(don.reconciliationVersion ?? 0),
                    c: String(don.closureVersion ?? 0),
                    row: String(don.rowVersion ?? 0),
                  })}
                  {don.externalOrderId ? t("externalOrderId", { id: don.externalOrderId }) : ""}
                </div>
              </Card>
            )}

            {tab === "info" && (
              <Suspense fallback={<OrderReturnPanelSkeleton label={tc("loading")} />}>
                <OrderReturnPanel business={business} order={don} retryHref={tabHref("info")} />
              </Suspense>
            )}

            {tab === "lines" && <OrderLinesTable lines={don.lines ?? []} />}

            {tab === "history" && <OrderHistoryTimeline history={lichSu} />}

            {tab === "shipment" && (
              <Suspense fallback={<ShipmentPanelSkeleton label={tc("loading")} />}>
                <OrderShipmentPanel orderId={don.id ?? id} retryHref={tabHref("shipment")} />
              </Suspense>
            )}
          </>
        }
        rail={
          <div className="space-y-3">
            <OrderActions
              orderId={don.id ?? id}
              fulfillmentVersion={don.fulfillmentVersion ?? 0}
              closureVersion={don.closureVersion ?? 0}
              allowedTransitions={don.allowedTransitions}
              canCancel={don.canCancel ?? false}
              isCancelled={don.isCancelled ?? false}
            />

            {!conBuoc && !don.isCancelled && <Alert tone="info">{t("lastStep")}</Alert>}
          </div>
        }
      />
    </div>
  );
}
