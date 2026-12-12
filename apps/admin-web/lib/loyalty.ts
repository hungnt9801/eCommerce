/**
 * **HỢP ĐỒNG DỮ LIỆU + HÀM THUẦN của màn Điểm thưởng** — `LOY-001` / `WP-31` (hàng `W31-3`, lượt 1: phần ĐỌC).
 *
 * 🚨 **Type lấy TRỰC TIẾP từ `schema.d.ts` sinh tự động** (`D-33`), không chép tay DTO. BE đổi tên trường ⇒
 * `tsc` đỏ ngay thay vì UI đọc `undefined`.
 *
 * 📌 **Điểm thưởng ≠ tiền, ≠ công nợ** (`D-114` P13): `balance` = **điểm tích luỹ** (`Customer.Points`), KHÔNG phải
 * "số dư khả dụng" (số dùng được = `preview.maxRedeemable`). Tệp này **không** có và **không** được thêm bất kỳ
 * hàm/kiểu nào đọc `debt`/công nợ tiền.
 *
 * 📌 **Chỉ 8 route `/api/v1/loyalty/*`** (balance · ledger · preview · adjustments · adjust · approve · reject ·
 * reconciliation). `redeem`/`void` KHÔNG có ở v1 (`D-500`) — bề mặt khách là nợ `WEB-*`, ngoài WP-31.
 *
 * Toàn bộ hàm "thuần" bên dưới không DOM, không I/O ⇒ phủ được bằng `pnpm test` (Vitest node). Hàm gọi API ở `lib/loyalty-server.ts`
 * (tách riêng để test thuần không kéo `next-auth`).
 */
import type { components } from "@ecommerce/api-client/schema";

type Schemas = components["schemas"];

// ── Type DTO (từ schema.d.ts) ───────────────────────────────────────────────────────────────────────
export type LoyaltyBalanceDto = Schemas["eCommerce.Loyalty.LoyaltyBalanceDto"];
export type LoyaltyLedgerEntryDto = Schemas["eCommerce.Loyalty.LoyaltyLedgerEntryDto"];
export type LoyaltyReconciliationDto = Schemas["eCommerce.Loyalty.LoyaltyReconciliationDto"];
export type LoyaltyReconciliationItemDto = Schemas["eCommerce.Loyalty.LoyaltyReconciliationItemDto"];

/** Trang kết quả chuẩn `ApiPage<T>` của `/api/v1`: `{items,total,page,pageSize}`. */
export type Page<T> = { items: T[]; total: number; page: number; pageSize: number };

export function toPage<T>(
  raw: { items?: T[] | null; total?: number; page?: number; pageSize?: number } | null,
): Page<T> {
  return {
    items: raw?.items ?? [],
    total: raw?.total ?? 0,
    page: raw?.page ?? 1,
    pageSize: raw?.pageSize ?? 0,
  };
}

/** Cỡ trang lịch sử điểm — cố định 50 (`D-371` Q3, cùng các bảng `/api/v1` khác). */
export const LOYALTY_PAGE_SIZE = 50;

// ── Permissions (`eCommerceConsts.Permissions.Loyalty`, GroupName = "eCommerce") ────────────────────
export const QUYEN = {
  view: "eCommerce.Loyalty.View",
  adjust: "eCommerce.Loyalty.Adjust",
  approve: "eCommerce.Loyalty.Adjust.Approve",
} as const;

// ── Tab ─────────────────────────────────────────────────────────────────────────────────────────────
export type LoyaltyTab = "lookup" | "reconciliation" | "adjust" | "pending";

/** Tab đọc mặc định (cần `Loyalty.View`). `adjust`/`pending` là chỗ đặt cho lượt 2 (ghi). */
export const LOYALTY_TABS: ReadonlyArray<{ key: LoyaltyTab; permission: string }> = [
  { key: "lookup", permission: QUYEN.view },
  { key: "reconciliation", permission: QUYEN.view },
  { key: "adjust", permission: QUYEN.adjust },
  { key: "pending", permission: QUYEN.approve },
];

/** Tab hợp lệ → chính nó; còn lại → `lookup`. */
export function chuanHoaTab(value: string | null | undefined): LoyaltyTab {
  return LOYALTY_TABS.some((t) => t.key === value) ? (value as LoyaltyTab) : "lookup";
}

/** Chỉ tab mà người dùng có quyền (UX — server vẫn kiểm, F9). */
export function tabHienThi(granted: ReadonlySet<string>): LoyaltyTab[] {
  return LOYALTY_TABS.filter((t) => granted.has(t.permission)).map((t) => t.key);
}

// ── Định dạng điểm (vi-VN, tối đa 2 chữ số thập phân — `Floor2` của BE) ──────────────────────────────
const DAU_TRU = "−"; // "−" (U+2212) — dễ nhìn hơn "-" trong bảng.

const dinhDangDiem = new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 2 });

/** Số điểm không dấu: `1.234,5`. `null`/`NaN` → `"—"`. Không tự làm tròn khác server (tối đa 2 số lẻ như `Floor2`). */
export function dinhDangSoDiem(value: number | null | undefined): string {
  if (value == null || !Number.isFinite(value)) return "—";
  return dinhDangDiem.format(Object.is(value, -0) ? 0 : value);
}

/** Số điểm CÓ DẤU rõ ràng: `+150`, `−20`, `0` (không dấu). Dùng cho `amountDelta`. */
export function dinhDangDiemCoDau(value: number | null | undefined): string {
  if (value == null || !Number.isFinite(value)) return "—";
  if (value === 0) return "0";
  const tuyetDoi = dinhDangDiem.format(Math.abs(value));
  return value > 0 ? `+${tuyetDoi}` : `${DAU_TRU}${tuyetDoi}`;
}

/** Hướng của bút toán để chọn tông màu (không dùng màu làm tín hiệu duy nhất — luôn kèm dấu). */
export function huongBienDong(value: number | null | undefined): "tang" | "giam" | "khong" {
  if (value == null || !Number.isFinite(value) || value === 0) return "khong";
  return value > 0 ? "tang" : "giam";
}

// ── Nhãn entryType / trạng thái (khoá i18n, KHÔNG chuỗi cứng) ────────────────────────────────────────
const ENTRY_TYPES = ["Earn", "Redeem", "VoidRedeem", "Reversal", "Expire", "Adjust"] as const;
export type EntryTypeKey = (typeof ENTRY_TYPES)[number];

/** Tên enum DTO trả **chuỗi** (`"Earn"`) → khoá `entryType.<key>`; lạ → `null` (UI rơi về chuỗi gốc). */
export function khoaEntryType(value: string | null | undefined): EntryTypeKey | null {
  return (ENTRY_TYPES as readonly string[]).includes(value ?? "") ? (value as EntryTypeKey) : null;
}

const ACCOUNT_STATUSES = ["Active", "Suspended", "Closed"] as const;
export type AccountStatusKey = (typeof ACCOUNT_STATUSES)[number];

export function khoaTrangThaiTaiKhoan(value: string | null | undefined): AccountStatusKey | null {
  return (ACCOUNT_STATUSES as readonly string[]).includes(value ?? "")
    ? (value as AccountStatusKey)
    : null;
}

/** Tông Badge cho trạng thái tài khoản. */
export function toneTrangThaiTaiKhoan(
  value: string | null | undefined,
): "success" | "warning" | "neutral" {
  if (value === "Active") return "success";
  if (value === "Suspended") return "warning";
  return "neutral";
}

// ── Liên kết tham chiếu ──────────────────────────────────────────────────────────────────────────────
/**
 * `referenceId` hiện dạng **liên kết tới đơn** khi `referenceType` là đơn Sales (`Order`) — route chi tiết đơn
 * có sẵn là `/{business}/order/manage/{id}`. Loại khác (`RetailBill`, `Redemption`, `Adjustment`…) KHÔNG có route
 * chi tiết tương ứng ⇒ `null` (hiện mã rút gọn, không bịa link).
 */
export function hrefThamChieu(
  business: string,
  referenceType: string | null | undefined,
  referenceId: string | null | undefined,
): string | null {
  if (!referenceId || referenceType !== "Order") return null;
  return `/${business}/order/manage/${encodeURIComponent(referenceId)}`;
}

/** Mã tham chiếu rút gọn 8 ký tự đầu để hiển thị cạnh/thay liên kết. */
export function rutGonMa(id: string | null | undefined): string {
  return id ? id.slice(0, 8) : "—";
}

// ── customerId ───────────────────────────────────────────────────────────────────────────────────────
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/** `true` khi chuỗi là GUID hợp lệ (BE trả 400 nếu không — chặn sớm ở server component). */
export function laGuid(value: string | null | undefined): value is string {
  return !!value && GUID.test(value.trim());
}

// ── Hiển thị khối "sắp hết hạn" ───────────────────────────────────────────────────────────────────────
/**
 * `expiringSoon` chỉ hiện khi `> 0` (SRS §10 ghi chú 2: tenant không đặt hạn ⇒ ẩn). Nhãn bắt buộc
 * "sắp hết hạn trong N ngày" nên cần cả `N`; thiếu `N` ⇒ không hiện (không đoán cửa sổ).
 */
export function hienSapHetHan(
  balance: Pick<LoyaltyBalanceDto, "expiringSoon" | "expiringSoonWindowDays">,
): { diem: number; ngay: number } | null {
  const diem = balance.expiringSoon ?? 0;
  const ngay = balance.expiringSoonWindowDays ?? 0;
  return diem > 0 && ngay > 0 ? { diem, ngay } : null;
}

// ── Đối soát ─────────────────────────────────────────────────────────────────────────────────────────
/** Lệch `!= 0` ⇒ ô đỏ (SRS §10). So sánh tuyệt đối với 0 vì cả hai vế là `decimal` 2 số lẻ từ server. */
export function coLech(difference: number | null | undefined): boolean {
  return difference != null && difference !== 0;
}

// ── Mã lỗi → khoá i18n ───────────────────────────────────────────────────────────────────────────────
/** Mã lỗi `eCommerce:Loyalty:00xx` (SRS §6.2) đã có thông điệp riêng ở `common.loyalty.errors.*`. */
const LOI_LOYALTY = new Set([
  "0001", "0002", "0003", "0004", "0005", "0009", "0016", "0017",
]);

/**
 * Ánh xạ mã lỗi API → khoá `common.loyalty.errors.<khoá>`.
 *
 * - `eCommerce:Loyalty:00xx` → `L00xx`.
 * - **`eCommerce:Customers:0018` → `L0001`** (`D-501` Q2): giữ nguyên mã `409` ở BE, nhưng UI coi như "không đủ điểm".
 * - Mã lạ/`null` → `null` (UI hiện thông điệp chung + mã).
 */
export function khoaLoi(code: string | null | undefined): string | null {
  if (!code) return null;
  if (code === "eCommerce:Customers:0018") return "L0001";
  const m = /^eCommerce:Loyalty:(\d{4})$/.exec(code);
  return m && LOI_LOYALTY.has(m[1]) ? `L${m[1]}` : null;
}

/** `Loyalty:0004` = khách chưa có tài khoản điểm — **trạng thái rỗng bình thường**, không phải lỗi. */
export function laChuaCoTaiKhoan(code: string | null | undefined): boolean {
  return code === "eCommerce:Loyalty:0004";
}

// ── Kết quả tải (dùng chung với lib/loyalty-server.ts) ────────────────────────────────────────────────
export type KetQuaTai<T> =
  | { kieu: "ok"; duLieu: T }
  | { kieu: "chuaCoTaiKhoan" }
  | { kieu: "loi"; maLoi: string | null; status: number | null };

/** Phân loại lỗi API thành kết quả tải: `0004` → rỗng bình thường; còn lại → lỗi. Hàm thuần. */
export function phanLoaiLoi(code: string | null, status: number | null): KetQuaTai<never> {
  return laChuaCoTaiKhoan(code)
    ? { kieu: "chuaCoTaiKhoan" }
    : { kieu: "loi", maLoi: code, status };
}
