import type { ReactNode } from "react";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, apiGetSafe } from "@/lib/api";
import {
  balanceQueryString,
  toBalance,
  toPage,
  type StockBalanceDto,
  type WarehouseDto,
} from "@/lib/stock";
import { StockBalancesView, type WarehouseOption } from "@/components/inventory/StockBalancesView";

const PAGE_SIZE = 50;

/**
 * **Tồn kho 9 chiều** (`/{business}/product/inventory`) — "cột tồn 3 số" của `WP-04` (07 việc 7).
 *
 * 📌 Đọc `GET /api/v1/stock/balances` — API trả **12 số** (10 số lưu + `InWarehouse`/`Available` **suy ra**).
 * UI không tự tính lại (`D-27`), chỉ hiển thị.
 * 📌 Lọc theo **SKU** và **kho** ở server: bảng tồn có thể lớn hơn nhiều so với số sản phẩm
 * (mỗi cặp kho–SKU là một dòng).
 *
 * 📌 `WP-47`/`U47-3` (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 5, BR-11/BR-12/BR-15/BR-20):
 * thân màn dùng `PageHeader` + `FilterBar` + `DataTable` (balances, qua `BalancesTable`) + `Pagination`.
 * 🔒 D5/D6: giữ tham số `sku, warehouseId, page`, `tbody tr` lọc theo text và **mọi** lời gọi API;
 *    chỉ đổi lớp trình bày. Thêm `data-testid="stock-balances"`. Chuỗi qua `next-intl`
 *    (`common.stockBalancesView`); `vi` giữ nguyên văn (0 pixel ngoài §7.2).
 */
export default async function StockBalancePage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.stockBalancesView");

  const mot = (key: string): string => {
    const giaTri = sp[key];
    return typeof giaTri === "string" ? giaTri : "";
  };

  const sku = mot("sku").trim();
  const warehouseId = mot("warehouseId");
  const page = Math.max(1, Number(mot("page")) || 1);

  let dsRaw: { items?: StockBalanceDto[] | null; total?: number; page?: number; pageSize?: number } = {
    items: [],
    total: 0,
    page,
    pageSize: PAGE_SIZE,
  };
  let loi: string | null = null;

  try {
    dsRaw = await apiGet(`/api/v1/stock/balances?${balanceQueryString({ sku, warehouseId, page, pageSize: PAGE_SIZE })}`);
  } catch (e) {
    loi =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API";
  }

  const khoRaw = await apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []);

  const trang = toPage<StockBalanceDto>(dsRaw);
  const dong = trang.items.map(toBalance);

  const warehouses: WarehouseOption[] = khoRaw.map((kho) => ({
    id: kho.id ?? "",
    code: kho.code ?? "",
    name: kho.name ?? "",
  }));

  const richTags = {
    b: (chunks: ReactNode) => <b>{chunks}</b>,
  };

  return (
    <div className="space-y-3">
      <PageHeader
        title={t("page.title")}
        description={t.rich("page.description", richTags)}
        labels={{ breadcrumb: t("page.breadcrumb"), back: t("page.back") }}
        actions={
          <Button asChild variant="primary" style={{ paddingInline: "14px" }}>
            <Link href={`/${business}/inventory/bill/new`}>{t("page.create")}</Link>
          </Button>
        }
      />

      <StockBalancesView
        business={business}
        rows={dong}
        warehouses={warehouses}
        sku={sku}
        warehouseId={warehouseId}
        page={page}
        pageSize={PAGE_SIZE}
        total={trang.total}
        error={loi}
      />

      <Card className="p-4 text-[12px] space-y-1" style={{ color: "var(--text-muted)" }}>
        <div className="font-medium" style={{ color: "var(--text)" }}>
          {t("guide.title")}
        </div>
        <div>{t.rich("guide.formula", richTags)}</div>
        <div>{t.rich("guide.directions", richTags)}</div>
        <div>{t.rich("guide.notImplemented", richTags)}</div>
      </Card>
    </div>
  );
}
