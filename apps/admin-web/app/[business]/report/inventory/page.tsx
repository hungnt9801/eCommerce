import { ApiError, apiGet } from "@/lib/api";
import { todayVn } from "@/lib/format";
import type { TongQuanTonKhoDto } from "@/lib/report";
import { InventoryReportView } from "@/components/report/InventoryReportView";

/**
 * **Báo cáo tồn kho** (`/{business}/report/inventory`) — `WP-08`.
 *
 * 🚨 **ĐÂY LÀ ẢNH CHỤP MỚI NHẤT, KHÔNG PHẢI "TỒN NGÀY X":** nguồn (`InvItems`) chỉ giữ trạng thái hiện tại;
 * muốn có lịch sử thật thì job phải chụp **mỗi ngày một lần** (nhịp ngày). 📌 Vì vậy trang ghi rõ **ngày chụp**
 * thay vì để người dùng tưởng đây là số của ngày họ chọn.
 * 📌 `daCoDuLieu = false` ⇒ *"chưa chụp lần nào"* (chưa chạy job) — hiện `—`, **không** hiện `0`.
 *
 * 📌 `WP-47`/`U47-3` (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 6, BR-11/BR-12/BR-15/BR-20):
 * thân màn dùng `PageHeader` + `StatCard` ×4 + `DataTable` ×2 + `ExportButton` + `FilterBar` (ngày)
 * trong `InventoryReportView` (biên client cho pattern). 🔒 Giữ `?ngay=`, `tbody tr`, **tên tệp CSV**,
 *    định dạng CSV (`D-36`) và **mọi** lời gọi API; chỉ đổi lớp trình bày.
 */
export default async function InventoryReportPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;

  const mot = (key: string): string => {
    const giaTri = sp[key];
    return typeof giaTri === "string" ? giaTri : "";
  };

  const ngay = mot("ngay");
  const homNay = todayVn();

  let bc: TongQuanTonKhoDto | null = null;
  let loi: string | null = null;

  try {
    bc = await apiGet<TongQuanTonKhoDto>(
      `/api/v1/reports/inventory/summary${ngay ? `?ngay=${encodeURIComponent(ngay)}` : ""}`,
    );
  } catch (e) {
    loi =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API";
  }

  return (
    <InventoryReportView
      business={business}
      ngay={ngay}
      homNay={homNay}
      data={bc}
      error={loi}
    />
  );
}
