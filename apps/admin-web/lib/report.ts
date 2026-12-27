/**
 * **HỢP ĐỒNG DỮ LIỆU của màn BÁO CÁO** (`WP-08`) — type lấy **từ `schema.d.ts` sinh tự động**, không chép tay.
 *
 * 🚨 **VÌ SAO KHÔNG TỰ KHAI LẠI TYPE:** `schema.d.ts` là bản dịch của `openapi.v1.json`; chép tay DTO vào app
 * thì lần sau BE đổi tên trường, `tsc` **vẫn xanh** và UI đọc `undefined` — đúng lỗi im lặng mà `WP-09`
 * (openapi-drift) sinh ra để chặn (cùng lý do `lib/stock.ts`).
 *
 * 📌 **HAI LUẬT CỦA MÀN BÁO CÁO (đọc kỹ trước khi sửa):**
 * 1. **UI KHÔNG tự cộng/tính lại** doanh thu hay tồn khả dụng: mọi con số đến từ `Rpt*` (server đã tính bằng
 *    **một** công thức — `ReportingConsts.DinhNghiaDoanhThu`). UI cộng lại là nguồn lệch thứ hai.
 * 2. **`daTongHop = false` / `daCoDuLieu = false` KHÔNG phải `0`**: đó là *"chưa tổng hợp"*. Hiển thị `0` trong
 *    ca này là báo cáo **nói dối** — người dùng sẽ tưởng hôm nay không bán được gì.
 */
import type { components } from "@ecommerce/api-client/schema";

type Schemas = components["schemas"];

export type BaoCaoDoanhThuDto = Schemas["eCommerce.Reporting.BaoCaoDoanhThuDto"];
export type DiemDoanhThuDto = Schemas["eCommerce.Reporting.DiemDoanhThuDto"];
export type TongQuanDonHangDto = Schemas["eCommerce.Reporting.TongQuanDonHangDto"];
export type NhomTrangThaiDonDto = Schemas["eCommerce.Reporting.NhomTrangThaiDonDto"];
export type TongQuanTonKhoDto = Schemas["eCommerce.Reporting.TongQuanTonKhoDto"];
export type DongTonKhoDto = Schemas["eCommerce.Reporting.DongTonKhoDto"];
export type MatHangSapHetDto = Schemas["eCommerce.Reporting.MatHangSapHetDto"];
export type TongQuanDashboardDto = Schemas["eCommerce.Reporting.TongQuanDashboardDto"];
export type KetQuaTongHopDto = Schemas["eCommerce.Reporting.KetQuaTongHopDto"];
export type NguonBaoCao = Schemas["eCommerce.Reporting.NguonBaoCao"];
export type GrossMarginReportDto = Schemas["eCommerce.Reporting.GrossMarginReportDto"];
export type GrossMarginPointDto = Schemas["eCommerce.Reporting.GrossMarginPointDto"];
export type GrossMarginSkuDto = Schemas["eCommerce.Reporting.GrossMarginSkuDto"];

/** Nhãn nguồn — **số** là hợp đồng dữ liệu (`D-17`/`D-33`), nhãn chỉ để đọc. */
export const NGUON_LABEL: Record<string, string> = {
  BanLe: "Bán lẻ",
  DonHang: "Đơn hàng",
  TonKho: "Tồn kho",
};

export const NGUON_VALUE: Record<"all" | "pos" | "order", NguonBaoCao | undefined> = {
  all: undefined,
  pos: 0,
  order: 1,
};

export type KyBaoCao = {
  tu?: string;
  den?: string;
  theoThang?: boolean;
  nguon?: NguonBaoCao;
};

/** Chuỗi truy vấn cho `/api/v1/reports/revenue` — **chỉ gửi tham số có giá trị**. */
export function revenueQuery(ky: KyBaoCao): string {
  const q = new URLSearchParams();
  if (ky.tu) q.set("tuNgay", ky.tu);
  if (ky.den) q.set("denNgay", ky.den);
  if (ky.theoThang) q.set("theoThang", "true");
  // ⚠️ `nguon = 0` (bán lẻ) là giá trị **hợp lệ** ⇒ kiểm `!== undefined`, KHÔNG kiểm truthy.
  if (ky.nguon !== undefined) q.set("nguon", String(ky.nguon));
  return q.toString();
}

export function rangeQuery(ky: { tu?: string; den?: string }): string {
  const q = new URLSearchParams();
  if (ky.tu) q.set("tuNgay", ky.tu);
  if (ky.den) q.set("denNgay", ky.den);
  return q.toString();
}

/** Lấy `n` ngày gần nhất (dạng `YYYY-MM-DD`, giờ VN) — cho bộ lọc mặc định của Dashboard/báo cáo. */
export function lastDays(n: number, todayIso: string): { tu: string; den: string } {
  const den = new Date(`${todayIso}T00:00:00.000Z`);
  const tu = new Date(den.getTime() - (n - 1) * 24 * 60 * 60 * 1000);

  const iso = (d: Date): string => d.toISOString().slice(0, 10);

  return { tu: iso(tu), den: iso(den) };
}

/**
 * **CSV phía client** (`D-36`): có **BOM UTF-8** + phân cách `;` để Excel đọc đúng tiếng Việt.
 * 📌 Không dấu BOM thì Excel mở file UTF-8 thành `B?o c?o` — người dùng tưởng dữ liệu hỏng.
 */
export function buildCsv(headers: string[], rows: string[][]): string {
  const escape = (v: string): string => {
    const s = v ?? "";
    return /[";\n\r]/.test(s) ? `"${s.replaceAll('"', '""')}"` : s;
  };

  const lines = [headers.map(escape).join(";"), ...rows.map((r) => r.map(escape).join(";"))];

  return `\uFEFF${lines.join("\r\n")}\r\n`;
}

/** Tên tệp CSV có ngày — để hai lần xuất không ghi đè nhau. */
export function csvFileName(prefix: string, ky: { tu?: string; den?: string }): string {
  return `${prefix}-${ky.tu ?? "dau"}-${ky.den ?? "nay"}.csv`;
}

// ── LÃI GỘP (`REP-002` §10, arch §9.2) ──────────────────────────────────────────────────────────────

/** `D-568`: số này để lộ giá vốn. FE ẩn chỉ là tiện ích, server mới là chỗ chặn. */
export const QUYEN_LAI_GOP = "eCommerce.Reports.GrossMargin";

export const SKU_PAGE_SIZE = 20;

export function grossMarginQuery(ky: KyBaoCao, sku: string, trang: number): string {
  const q = new URLSearchParams(revenueQuery(ky));
  if (sku) q.set("sku", sku);
  q.set("skipCount", String((trang - 1) * SKU_PAGE_SIZE));
  q.set("maxResultCount", String(SKU_PAGE_SIZE));
  return q.toString();
}

/** Nhãn *tạm tính* (`D-172`): điểm có chứa ngày kinh doanh hôm nay. `homNay` truyền vào để test tất định. */
export function chuaNgay(diem: { tuNgay?: string; denNgay?: string }, homNay: string): boolean {
  return !!diem.tuNgay && !!diem.denNgay && diem.tuNgay <= homNay && homNay <= diem.denNgay;
}

/** Bốn cờ dữ liệu gắn được lên kỳ hoặc điểm; thứ tự là thứ tự hiển thị. */
export const CO_LAI_GOP = [
  "readModelBeforeGrossMargin",
  "feesNotAggregated",
  "costMissing",
  "settlementPending",
] as const;

export type CoLaiGop = (typeof CO_LAI_GOP)[number];

export function coDangBat(d: Partial<Record<CoLaiGop, boolean>>): CoLaiGop[] {
  return CO_LAI_GOP.filter((co) => d[co] === true);
}

/** Server trả **tỷ số** (`0,25`), không phải số phần trăm; `null` ⇒ `—`. */
export function tyLePhanTram(tyLe: number | null | undefined): string {
  if (tyLe === null || tyLe === undefined) return "—";
  return new Intl.NumberFormat("vi-VN", { style: "percent", maximumFractionDigits: 2 }).format(tyLe);
}

/**
 * CSV lãi gộp theo kỳ. Thiếu giá vốn ⇒ **bỏ hẳn** hai cột lãi gộp và tỷ lệ (TC-17); `null` thành ô
 * trống, không bao giờ `0`. `tieuDe` theo đúng thứ tự: kỳ, doanh thu thuần, chiết khấu, giá vốn,
 * phí sàn, phí ship, lãi gộp, tỷ lệ.
 */
export function grossMarginCsv(
  bc: Pick<GrossMarginReportDto, "costMissing" | "diem">,
  tieuDe: string[],
): { headers: string[]; rows: string[][] } {
  const soCot = bc.costMissing ? 6 : 8;
  const o = (v: number | null | undefined): string => (v === null || v === undefined ? "" : String(v));
  const rows = (bc.diem ?? []).map((d) =>
    [
      d.nhan ?? "",
      o(d.revenueNet),
      o(d.documentDiscountTotal),
      o(d.costAmount),
      o(d.channelFeeAmount),
      o(d.shippingFeeActualAmount),
      o(d.grossProfitAmount),
      o(d.grossMarginPercent),
    ].slice(0, soCot),
  );
  return { headers: tieuDe.slice(0, soCot), rows };
}
