import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { ApiError, apiGet } from "@/lib/api";
import { todayVn } from "@/lib/format";
import { BILL_KINDS, findKind, suggestNumber, type WarehouseDto } from "@/lib/stock";
import { BillForm } from "@/components/inventory/BillForm";

/**
 * **Màn #8 — Tạo phiếu kho** (`/{business}/inventory/bill/new`, `POST /api/v1/stock/bills`).
 *
 * 📌 Kho nạp **ở server** (`/api/app/warehouse` — bề mặt ABP quy ước, D-13) rồi truyền xuống form;
 * form là client component vì dòng hàng **động** (thêm/xoá/chọn sản phẩm).
 * 📌 `?kind=transfer|stocktake|issue-retail…` chọn sẵn kiểu giao dịch (Nhanh: mỗi loại phiếu có **route riêng**
 * `/inventory/bill/import`, `/inventory/bill/export`, `/inventory/transfer/add2`) — cùng một form, khác kiểu.
 * 📌 Số phiếu + ngày mặc định sinh **ở server** để HTML đầu tiên trùng khớp khi hydrate
 * (sinh ở client trong lúc render ⇒ lệch số giữa SSR và trình duyệt).
 *
 * 🔒 D5/D6 (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 2): URL/tham số, heading và luồng dữ liệu **giữ nguyên**;
 * chỉ đổi lớp trình bày. Lỗi **tải** hiển thị `ErrorState` (khác state rỗng của form); chuỗi qua `next-intl`.
 */
export default async function NewStockBillPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.inventoryBillNew");

  const kindParam = typeof sp.kind === "string" ? sp.kind : "";
  const kind = findKind(kindParam); // không khớp ⇒ mặc định "Nhập từ nhà cung cấp"

  let warehouses: WarehouseDto[] = [];
  let taiLoi = false;
  let failureCode: string | null = null;
  try {
    warehouses = (await apiGet<WarehouseDto[]>("/api/app/warehouse")) ?? [];
  } catch (error) {
    taiLoi = true;
    failureCode = error instanceof ApiError ? error.code : null;
  }

  const retryHref = `/${business}/inventory/bill/new${
    kindParam ? `?kind=${encodeURIComponent(kindParam)}` : ""
  }`;

  return (
    <div className="space-y-3">
      <div className="flex items-center gap-2 text-[12px]" style={{ color: "var(--text-muted)" }}>
        <Link href={`/${business}/inventory/bill`} className="underline">
          {t("page.breadcrumbList")}
        </Link>
        <span>/</span>
        <span>{t("page.breadcrumbCurrent")}</span>
      </div>

      <div className="flex items-center gap-3">
        <h1 className="text-[20px] font-semibold">{t("page.heading")}</h1>
        <span className="text-[12px]" style={{ color: "var(--text-muted)" }}>
          {kind.label}
        </span>
      </div>

      {taiLoi ? (
        <div className="space-y-3">
          <ErrorState
            title={t("loadError.title")}
            description={t("loadError.description")}
            code={failureCode ?? undefined}
          />
          <Button asChild variant="secondary" style={{ paddingInline: "14px" }}>
            <Link href={retryHref}>{t("loadError.retry")}</Link>
          </Button>
        </div>
      ) : (
        <BillForm
          business={business}
          warehouses={warehouses}
          defaultNumber={suggestNumber(kind.prefix)}
          defaultDate={todayVn()}
          initialKind={BILL_KINDS.some((k) => k.key === kindParam) ? kindParam : kind.key}
        />
      )}
    </div>
  );
}
