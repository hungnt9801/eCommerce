import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { PageTabs, type PageTabsItem, type PageTabsRenderProps } from "@ecommerce/ui/patterns/PageTabs";

import { ApiError, apiGet, apiGetSafe } from "@/lib/api";
import {
  orderQueryString,
  toPage,
  type OrderListItemDto,
  type OrderSource,
  type OrderTabCountsDto,
  type OrderType,
  type Page,
} from "@/lib/order";
import { vnDateToUtcIso } from "@/lib/format";
import type { components } from "@ecommerce/api-client/schema";
import { OrderFilterForm, type OrderWarehouseOption } from "@/components/order/OrderFilterForm";
import { OrderListTable } from "@/components/order/OrderListTable";

const PAGE_SIZE = 20;

type WarehouseDto = components["schemas"]["eCommerce.Application.Contracts.Inventory.WarehouseDto"];

type BoLoc = {
  tab: string;
  q: string;
  type: string;
  source: string;
  warehouseId: string;
  from: string;
  to: string;
};

/** Khoá tab của **API** (`OrderAppService.DanhSach`, 14 tab) → khoá i18n camelCase (ASCII, không dấu). */
const TAB_LABEL_KEY: Record<string, string> = {
  all: "all",
  "can-xu-ly": "canXuLy",
  pending: "pending",
  "pending-confirm": "pendingConfirm",
  confirmed: "confirmed",
  "out-of-stock": "outOfStock",
  packing: "packing",
  "awaiting-pickup": "awaitingPickup",
  shipping: "shipping",
  delivered: "delivered",
  failed: "failed",
  returning: "returning",
  returned: "returned",
  cancelled: "cancelled",
};

function soNguyen(value: string | undefined): number | undefined {
  if (!value) return undefined;
  const n = Number(value);
  return Number.isFinite(n) ? n : undefined;
}

/**
 * **Màn #10 — DS đơn hàng** (`/{business}/order/manage`).
 *
 * ✅ Nhanh pattern: **14 tab có badge số** (tab "Cần xử lý" + 13 nhóm trạng thái) · **bộ lọc server-side** ·
 *    **dòng nhóm theo ngày** · bảng dày.
 * ✅ **Badge và nội dung tab dùng CHUNG một định nghĩa** (`OrderTabs` ở BE): bộ đếm gọi `GET /orders/tabs`,
 *    danh sách gọi `GET /orders?tab=…` với **cùng** bộ lọc ⇒ hết ca *"tab đếm 7, bấm vào ra 5"*.
 * 📌 Lọc ở **server** — 20.000 đơn không thể tải hết rồi lọc ở client (`04 §5`).
 *
 * 🔒 `UI-49`/`U49-2` (`docs/ui/09-chuyen-dot-2.md` §3.2, BR-03/BR-04/BR-06): chỉ đổi **lớp trình bày** sang
 *    `PageHeader`/`PageTabs`/`OrderFilterForm`/`OrderListTable`/`EmptyState`/`ErrorState`; giữ nguyên tham số
 *    `tab,q,type,source,warehouseId,from,to,page`, `pageSize=20` và mọi lời gọi API.
 */
export default async function OrderListPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.orders");
  const tc = await getTranslations("common");

  const mot = (key: string): string => {
    const giaTri = sp[key];
    return typeof giaTri === "string" ? giaTri : "";
  };

  const boLoc: BoLoc = {
    tab: mot("tab"),
    q: mot("q"),
    type: mot("type"),
    source: mot("source"),
    warehouseId: mot("warehouseId"),
    from: mot("from"),
    to: mot("to"),
  };

  const page = Math.max(1, soNguyen(mot("page")) ?? 1);

  const type = soNguyen(boLoc.type) as OrderType | undefined;
  const source = soNguyen(boLoc.source) as OrderSource | undefined;

  // Ngày người dùng chọn là **giờ Việt Nam** ⇒ đổi sang UTC trước khi gửi (nếu không, đơn 00:30 bị lọt).
  const fromUtc = boLoc.from ? vnDateToUtcIso(boLoc.from) : null;
  const toUtc = boLoc.to ? vnDateToUtcIso(boLoc.to, true) : null;

  const loc = {
    tab: boLoc.tab || undefined,
    q: boLoc.q || undefined,
    type,
    source,
    warehouseId: boLoc.warehouseId || undefined,
    fromUtc,
    toUtc,
  };

  // ⚠️ `PagedResultDto` của ABP trả `totalCount` (KHÁC `total` của `ApiPage` bên kho) — `toPage` nhận cả hai.
  let dsRaw: { items?: OrderListItemDto[] | null; totalCount?: number } = { items: [], totalCount: 0 };
  let loi: string | null = null;

  try {
    dsRaw = await apiGet<{ items?: OrderListItemDto[] | null; totalCount?: number }>(
      `/api/v1/orders?${orderQueryString({ ...loc, page, pageSize: PAGE_SIZE })}`,
    );
  } catch (e) {
    // 📌 Hiện **mã lỗi** (`eCommerce:Order:…`) chứ không chỉ "403" — xem `lib/api-error.ts`.
    loi =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API";
  }

  // Bộ đếm 14 tab — **cùng** bộ lọc, một lời gọi (server đếm cả 14; UI không N+1).
  const [tabRaw, khoRaw] = await Promise.all([
    apiGetSafe<OrderTabCountsDto>(`/api/v1/orders/tabs?${orderQueryString({ ...loc, page: 1, pageSize: 1 })}`, {
      total: 0,
      tabs: [],
    }),
    apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []),
  ]);

  const trang: Page<OrderListItemDto> = toPage<OrderListItemDto>(dsRaw);

  // Mã kho do **server** giải; bảng là client component nên chỉ nhận map `id → code`.
  const warehouseCode: Record<string, string> = {};
  for (const kho of khoRaw) {
    if (kho.id) warehouseCode[kho.id] = kho.code ?? "";
  }
  const warehouses: OrderWarehouseOption[] = khoRaw.map((kho) => ({
    id: kho.id ?? "",
    code: kho.code ?? "",
    name: kho.name ?? "",
  }));

  // 🔗 Giữ nguyên bộ lọc khi đổi tab / trang.
  const href = (thayDoi: Partial<BoLoc & { page: number }>): string => {
    const q = new URLSearchParams();
    const gop = { ...boLoc, ...thayDoi };

    if (gop.tab) q.set("tab", gop.tab);
    if (gop.q) q.set("q", gop.q);
    if (gop.type) q.set("type", gop.type);
    if (gop.source) q.set("source", gop.source);
    if (gop.warehouseId) q.set("warehouseId", gop.warehouseId);
    if (gop.from) q.set("from", gop.from);
    if (gop.to) q.set("to", gop.to);
    if (thayDoi.page && thayDoi.page > 1) q.set("page", String(thayDoi.page));

    const chuoi = q.toString();
    return `/${business}/order/manage${chuoi ? `?${chuoi}` : ""}`;
  };

  // Nhãn tab theo `tab.key` (14 khoá API, fallback `tab.label` do server trả).
  const tabs: PageTabsItem[] = (tabRaw.tabs ?? []).map((tab) => {
    const key = tab.key ?? "";
    const labelKey = TAB_LABEL_KEY[key];
    return {
      value: key,
      label: labelKey ? t(`tabs.${labelKey}`) : (tab.label ?? ""),
      count: tab.count ?? 0,
      href: href({ tab: key === "all" ? "" : key, page: 1 }),
    };
  });

  const activeTab = boLoc.tab || "all";

  const renderTabLink = (_item: PageTabsItem, props: PageTabsRenderProps) => (
    <Link href={props.href} className={props.className} aria-current={props["aria-current"]}>
      {props.children}
    </Link>
  );

  // Số điều kiện lọc đang áp (không tính tab) — dùng cho `Xoá lọc` và phân biệt empty vs emptyFiltered.
  const appliedCount = [boLoc.q, boLoc.type, boLoc.source, boLoc.warehouseId, boLoc.from, boLoc.to].filter(
    Boolean,
  ).length;
  const filtered = appliedCount > 0;

  const shown =
    trang.total === 0
      ? "0"
      : `${(page - 1) * PAGE_SIZE + 1}–${Math.min(page * PAGE_SIZE, trang.total)}`;

  return (
    <div className="space-y-3" data-testid="order-list">
      <PageHeader
        title={t("list.title")}
        description={
          <>
            {t.rich("list.description", { b: (chunks) => <b>{chunks}</b> })}
            {" · "}
            <span className="tabular">{t("list.total", { shown, total: trang.total })}</span>
          </>
        }
        labels={{ breadcrumb: tc("pageHeader.breadcrumb"), back: tc("pageHeader.back") }}
      />

      {/* 14 tab có badge — tầng lọc thứ nhất */}
      <PageTabs
        items={tabs}
        value={activeTab}
        renderLink={renderTabLink}
        labels={{ nav: t("list.tabsNav") }}
      />

      {/* Bộ lọc — tầng lọc thứ hai (server-side) */}
      <OrderFilterForm
        action={`/${business}/order/manage`}
        tab={boLoc.tab}
        q={boLoc.q}
        type={boLoc.type}
        source={boLoc.source}
        warehouseId={boLoc.warehouseId}
        from={boLoc.from}
        to={boLoc.to}
        warehouses={warehouses}
        appliedCount={appliedCount}
        resetHref={`/${business}/order/manage`}
      />

      {loi ? (
        <div className="space-y-2">
          <ErrorState title={t("list.loadError", { code: loi })} code={loi} />
          <Button asChild variant="secondary">
            <Link href={`/${business}/order/manage`}>{tc("retry")}</Link>
          </Button>
        </div>
      ) : trang.items.length === 0 ? (
        filtered ? (
          <EmptyState
            title={t("list.emptyFiltered")}
            action={
              <Button asChild variant="ghost">
                <Link href={`/${business}/order/manage`}>{tc("dataTable.clearFilters")}</Link>
              </Button>
            }
          />
        ) : (
          <EmptyState
            title={t("list.empty")}
            description={t.rich("list.emptyHint", { b: (chunks) => <b>{chunks}</b> })}
          />
        )
      ) : (
        <OrderListTable
          business={business}
          rows={trang.items}
          warehouseCode={warehouseCode}
          filters={boLoc}
          page={page}
          total={trang.total}
          pageSize={PAGE_SIZE}
        />
      )}
    </div>
  );
}
