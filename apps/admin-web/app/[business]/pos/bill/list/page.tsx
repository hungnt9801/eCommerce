import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGetSafe } from "@/lib/api";
import { money } from "@/lib/format";
import { toPage, type RetailBillDto, type Page } from "@/lib/pos";
import type { WarehouseDto } from "@/lib/stock";
import { PosBillListTable, type PosBillWarehouse } from "@/components/pos/VoidBillButton";

const PAGE_SIZE = 30;

type LocState = {
  q: string;
  warehouseId: string;
  status: string;
  from: string;
  to: string;
  page: number;
};

/**
 * **Màn #13 — DS hoá đơn bán lẻ** (`/{business}/pos/bill/list`) — `04 §5` màn #13.
 *
 * 📌 Cột theo Nhanh (`nhanh-pos-module-map.md` §5.1): ID · Sản phẩm · Chiết khấu · Thanh toán (**icon** —
 * "hiện đúng icon tiền mặt/chuyển khoản/quẹt thẻ/điểm" là **AC** của màn #13) · Ghi chú.
 * 🔑 **Lọc server-side** (`GET /api/v1/pos/bills?q=&warehouseId=&status=&fromUtc=&toUtc=`) — bảng hoá đơn
 * một quầy/năm có thể lên hàng chục nghìn dòng, tải hết rồi lọc ở client là **đứng máy**.
 *
 * 🔒 `UI-50` (`D5`/`D6`): giữ URL/tham số (`q,warehouseId,status,from,to,page`), `skipCount`,
 *    `maxResultCount=30`, lời gọi API và luồng nghiệp vụ; chỉ đổi lớp trình bày sang pattern `@ecommerce/ui`.
 *    Trạng thái rỗng ≠ lỗi (`EmptyState` không `role="alert"`, `ErrorState` có).
 */
export default async function PosBillListPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.pos");
  const tPage = await getTranslations("common.pageHeader");

  const mot = (ten: string): string => (typeof sp[ten] === "string" ? (sp[ten] as string) : "");

  const boLoc: LocState = {
    q: mot("q"),
    warehouseId: mot("warehouseId"),
    status: mot("status"),
    from: mot("from"),
    to: mot("to"),
    page: Math.max(1, Number(mot("page") || 1)),
  };

  const qs = new URLSearchParams();
  if (boLoc.q) qs.set("q", boLoc.q);
  if (boLoc.warehouseId) qs.set("warehouseId", boLoc.warehouseId);
  if (boLoc.status) qs.set("status", boLoc.status);
  qs.set("skipCount", String((boLoc.page - 1) * PAGE_SIZE));
  qs.set("maxResultCount", String(PAGE_SIZE));

  let loi: string | null = null;
  let trang: Page<RetailBillDto> = { items: [], total: 0, page: boLoc.page, pageSize: PAGE_SIZE };

  try {
    const raw = await apiGetSafe<Parameters<typeof toPage<RetailBillDto>>[0]>(
      `/api/v1/pos/bills?${qs.toString()}`,
      null,
    );
    trang = toPage<RetailBillDto>(raw);
  } catch (e) {
    loi = e instanceof ApiError ? `${e.status} · ${e.code ?? e.message}` : t("list.networkError");
  }

  const kho = await apiGetSafe<WarehouseDto[]>("/api/app/warehouse", []);

  // Mã + tên kho do **server** giải (bảng là client component: không đẩy cả danh sách kho xuống bundle).
  const warehouses: PosBillWarehouse[] = kho.map((k) => ({
    id: k.id ?? "",
    code: k.code ?? "",
    name: k.name ?? "",
  }));

  return (
    <div className="space-y-3">
      <PageHeader
        title={t("list.title")}
        description={t("list.total", { count: money(trang.total) })}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
        actions={
          <>
            <Button asChild variant="secondary">
              <Link href={`/${business}/pos/bill`}>{t("list.viewPos")}</Link>
            </Button>
            <Button asChild variant="secondary">
              <Link href={`/${business}/pos/return`}>{t("link.return")}</Link>
            </Button>
          </>
        }
      />

      {/* Lọc server-side — giữ trên URL để F5 / chia sẻ link không mất bộ lọc; không menu lưu bộ lọc. */}
      <Card as="section">
        <form className="flex flex-wrap items-end gap-2" action={`/${business}/pos/bill/list`} method="get">
          {boLoc.from ? <input type="hidden" name="from" value={boLoc.from} /> : null}
          {boLoc.to ? <input type="hidden" name="to" value={boLoc.to} /> : null}

          <FormField label={t("list.search")} htmlFor="pos-bill-q">
            <Input id="pos-bill-q" name="q" defaultValue={boLoc.q} className="w-[200px]" />
          </FormField>

          <FormField label={t("list.warehouse")} htmlFor="pos-bill-warehouse">
            <select
              id="pos-bill-warehouse"
              className="ui-input w-[200px]"
              name="warehouseId"
              defaultValue={boLoc.warehouseId}
            >
              <option value="">{t("list.all")}</option>
              {warehouses.map((k) => (
                <option key={k.id} value={k.id}>
                  {k.code} — {k.name}
                </option>
              ))}
            </select>
          </FormField>

          <FormField label={t("list.status")} htmlFor="pos-bill-status">
            <select
              id="pos-bill-status"
              className="ui-input w-[150px]"
              name="status"
              defaultValue={boLoc.status}
            >
              <option value="">{t("list.all")}</option>
              <option value="Completed">{t("status.completed")}</option>
              <option value="Voided">{t("status.voided")}</option>
            </select>
          </FormField>

          <div className="self-end pb-1.5">
            <Button type="submit" variant="primary">
              {t("list.filter")}
            </Button>
          </div>
        </form>
      </Card>

      {loi ? (
        <ErrorState
          title={t.rich("list.error", {
            message: loi,
            code: (chunks) => <code>{chunks}</code>,
          })}
        />
      ) : trang.items.length === 0 ? (
        <EmptyState title={t("list.empty")} />
      ) : (
        <PosBillListTable
          business={business}
          rows={trang.items}
          warehouses={warehouses}
          filters={boLoc}
          page={boLoc.page}
          total={trang.total}
          pageSize={PAGE_SIZE}
        />
      )}
    </div>
  );
}
