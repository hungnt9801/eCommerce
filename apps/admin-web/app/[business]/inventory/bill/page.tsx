import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { PageTabs, type PageTabsItem, type PageTabsRenderProps } from "@ecommerce/ui/patterns/PageTabs";

import { ApiError, apiGet, apiGetSafe } from "@/lib/api";
import {
  DIRECTION_VALUE,
  STATUS_VALUE,
  billQueryString,
  toBill,
  toPage,
  type Page,
  type StockDocumentDto,
  type StockDocumentMode,
  type WarehouseDto,
} from "@/lib/stock";
import { BillTable, type BillFilters, type BillRow, type WarehouseOption } from "@/components/inventory/BillTable";

const PAGE_SIZE = 20;

type BoLoc = BillFilters;

type TrangPhieu = { items?: StockDocumentDto[] | null; total?: number; page?: number; pageSize?: number };

function soNguyen(value: string | undefined): number | undefined {
  if (!value) return undefined;
  const n = Number(value);
  return Number.isFinite(n) ? n : undefined;
}

/**
 * **Màn #7 — DS phiếu kho** (`/{business}/inventory/bill`) — thân màn dùng pattern T2
 * (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 1, BR-11/BR-12/BR-15/BR-20):
 * `PageHeader` + `PageTabs` (badge) + `FilterBar` + `DataTable` + `BulkActionBar` +
 * `ColumnChooser` + `ExportButton` + `Pagination`.
 *
 * 🔒 D5/D6: URL/tham số (`direction, mode, status, warehouseId, from, to, page`;
 *    in `?ids=a,b`), `data-testid` cũ và lời gọi API **giữ nguyên**; chỉ đổi lớp
 *    trình bày. Lọc vẫn **ở server** (`GET /api/v1/stock/bills?…`).
 * 🔒 Chuỗi qua `next-intl` (`common.inventoryBill`); `vi` giữ nguyên văn.
 */
export default async function StockBillListPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.inventoryBill");

  const mot = (key: string): string => {
    const giaTri = sp[key];
    return typeof giaTri === "string" ? giaTri : "";
  };

  const boLoc: BoLoc = {
    direction: mot("direction"),
    mode: mot("mode"),
    status: mot("status"),
    warehouseId: mot("warehouseId"),
    from: mot("from"),
    to: mot("to"),
  };

  const page = Math.max(1, soNguyen(mot("page")) ?? 1);

  const direction =
    boLoc.direction === "In" || boLoc.direction === "Out" ? DIRECTION_VALUE[boLoc.direction] : undefined;
  const mode = soNguyen(boLoc.mode) as StockDocumentMode | undefined;
  const status =
    boLoc.status === "Draft" || boLoc.status === "Posted" || boLoc.status === "Cancelled"
      ? STATUS_VALUE[boLoc.status]
      : undefined;

  // Ngày người dùng chọn là **giờ Việt Nam** ⇒ đổi sang UTC trước khi gửi (nếu không, phiếu 00:30 bị lọt).
  const fromUtc = boLoc.from ? new Date(`${boLoc.from}T00:00:00.000+07:00`).toISOString() : null;
  const toUtc = boLoc.to ? new Date(`${boLoc.to}T23:59:59.999+07:00`).toISOString() : null;

  const loc = {
    direction,
    mode,
    warehouseId: boLoc.warehouseId || undefined,
    fromUtc,
    toUtc,
  };

  let dsRaw: TrangPhieu = { items: [], total: 0, page, pageSize: PAGE_SIZE };
  let loi: string | null = null;

  try {
    dsRaw = await apiGet<TrangPhieu>(`/api/v1/stock/bills?${billQueryString({ ...loc, status, page, pageSize: PAGE_SIZE })}`);
  } catch (e) {
    // 📌 Hiện **mã lỗi** (`eCommerce:Inventory:…`) chứ không chỉ "403" — xem `lib/api-error.ts`.
    loi =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API";
  }

  // Đếm theo trạng thái cho badge của từng tab (song song, `pageSize=1` ⇒ chỉ lấy `total`).
  const [khoRaw, demDraft, demPosted, demCancelled] = await Promise.all([
    apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []),
    apiGetSafe<{ total?: number }>(`/api/v1/stock/bills?${billQueryString({ ...loc, status: 0, page: 1, pageSize: 1 })}`, {
      total: 0,
    }),
    apiGetSafe<{ total?: number }>(`/api/v1/stock/bills?${billQueryString({ ...loc, status: 1, page: 1, pageSize: 1 })}`, {
      total: 0,
    }),
    apiGetSafe<{ total?: number }>(`/api/v1/stock/bills?${billQueryString({ ...loc, status: 2, page: 1, pageSize: 1 })}`, {
      total: 0,
    }),
  ]);

  const trang = toPage<StockDocumentDto>(dsRaw);
  const ds: Page<ReturnType<typeof toBill>> = { ...trang, items: trang.items.map(toBill) };

  const khoTheoId = new Map(khoRaw.map((k) => [k.id, k]));

  // Mã + tên kho do **server** giải (bảng là client component: không đẩy cả danh sách kho xuống bundle).
  const rows: BillRow[] = ds.items.map((phieu) => {
    const kho = khoTheoId.get(phieu.warehouseId);
    return {
      ...phieu,
      warehouseCode: kho?.code ?? phieu.warehouseId.slice(0, 8),
      warehouseName: kho?.name ?? "",
    };
  });

  const warehouses: WarehouseOption[] = khoRaw.map((kho) => ({
    id: kho.id ?? "",
    code: kho.code ?? "",
    name: kho.name ?? "",
  }));

  // 🔗 Giữ nguyên bộ lọc khi đổi tab / trang.
  const href = (thayDoi: Partial<BoLoc & { page: number }>): string => {
    const q = new URLSearchParams();
    const gop = { ...boLoc, ...thayDoi };

    if (gop.direction) q.set("direction", gop.direction);
    if (gop.mode) q.set("mode", gop.mode);
    if (gop.status) q.set("status", gop.status);
    if (gop.warehouseId) q.set("warehouseId", gop.warehouseId);
    if (gop.from) q.set("from", gop.from);
    if (gop.to) q.set("to", gop.to);
    if (thayDoi.page && thayDoi.page > 1) q.set("page", String(thayDoi.page));

    const chuoi = q.toString();
    return `/${business}/inventory/bill${chuoi ? `?${chuoi}` : ""}`;
  };

  const tabs: PageTabsItem[] = [
    { value: "", label: t("tabs.all"), count: ds.total, href: href({ status: "", page: 1 }) },
    { value: "Draft", label: t("tabs.draft"), count: demDraft.total ?? 0, href: href({ status: "Draft", page: 1 }) },
    { value: "Posted", label: t("tabs.posted"), count: demPosted.total ?? 0, href: href({ status: "Posted", page: 1 }) },
    {
      value: "Cancelled",
      label: t("tabs.cancelled"),
      count: demCancelled.total ?? 0,
      href: href({ status: "Cancelled", page: 1 }),
    },
  ];

  const renderTabLink = (_item: PageTabsItem, props: PageTabsRenderProps) => (
    <Link
      href={props.href}
      className={props.className}
      aria-current={props["aria-current"]}
      aria-disabled={props["aria-disabled"]}
    >
      {props.children}
    </Link>
  );

  return (
    <div className="space-y-3" data-testid="bill-list">
      <PageHeader
        title={t("page.title")}
        description={t("page.description")}
        labels={{ breadcrumb: t("page.breadcrumb"), back: t("page.back") }}
        actions={
          <Button asChild variant="primary" style={{ paddingInline: "14px" }}>
            <Link href={`/${business}/inventory/bill/new`}>{t("page.create")}</Link>
          </Button>
        }
      />

      <PageTabs
        items={tabs}
        value={boLoc.status}
        renderLink={renderTabLink}
        labels={{ nav: t("tabs.nav") }}
      />

      <BillTable
        business={business}
        rows={rows}
        warehouses={warehouses}
        filters={boLoc}
        page={page}
        total={ds.total}
        pageSize={PAGE_SIZE}
        error={loi}
      />
    </div>
  );
}
