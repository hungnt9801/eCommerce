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

/**
 * Tab + quyền (HOẶC — chỉ cần một trong các quyền). `adjust` cần `Adjust`; `pending` hiện khi có `Adjust` **hoặc**
 * `Approve` (chỉ có `Approve` ⇒ vào tab thấy thông báo thiếu quyền đọc, `D-502` Q4).
 */
export const LOYALTY_TABS: ReadonlyArray<{ key: LoyaltyTab; permissions: readonly string[] }> = [
  { key: "lookup", permissions: [QUYEN.view] },
  { key: "reconciliation", permissions: [QUYEN.view] },
  { key: "adjust", permissions: [QUYEN.adjust] },
  { key: "pending", permissions: [QUYEN.adjust, QUYEN.approve] },
];

/** Tab hợp lệ → chính nó; còn lại → `lookup`. */
export function chuanHoaTab(value: string | null | undefined): LoyaltyTab {
  return LOYALTY_TABS.some((t) => t.key === value) ? (value as LoyaltyTab) : "lookup";
}

/** Chỉ tab mà người dùng có quyền (UX — server vẫn kiểm, F9). */
export function tabHienThi(granted: ReadonlySet<string>): LoyaltyTab[] {
  return LOYALTY_TABS.filter((t) => t.permissions.some((q) => granted.has(q))).map((t) => t.key);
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

/**
 * Trạng thái hiển thị của đối soát (`D-502` Q2/Q5):
 * - `lech`: tổng **hoặc bất kỳ dòng** lệch `!= 0` (tổng có thể bù trừ về 0 dù từng khách lệch) ⇒ ô đỏ;
 * - `khongKetLuan`: `truncated = true` mà chưa thấy lệch ⇒ **cấm** hiện "khớp" (chỉ quét một phần);
 * - `khop`: không lệch và quét đủ.
 */
export function trangThaiDoiSoat(
  data: Pick<LoyaltyReconciliationDto, "difference" | "truncated" | "items">,
): "lech" | "khongKetLuan" | "khop" {
  if (coLech(data.difference) || (data.items ?? []).some((i) => coLech(i.difference))) return "lech";
  return data.truncated ? "khongKetLuan" : "khop";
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

/**
 * `Loyalty:0004` trên route admin = **không tìm thấy khách** (mã sai hoặc khách không thuộc tenant hiện tại) —
 * `D-503` Q4. **Khác** rỗng: khách có thật nhưng chưa có tài khoản điểm là `200` + `hasAccount=false`.
 */
export function laKhongTimThayKhach(code: string | null | undefined): boolean {
  return code === "eCommerce:Loyalty:0004";
}

// ── Kết quả tải (dùng chung với lib/loyalty-server.ts) ────────────────────────────────────────────────
export type KetQuaTai<T> =
  | { kieu: "ok"; duLieu: T }
  | { kieu: "khongTimThayKhach" }
  | { kieu: "loi"; maLoi: string | null; status: number | null };

/** Phân loại lỗi API thành kết quả tải: `0004` → không tìm thấy khách (cảnh báo, không thử lại); còn lại → lỗi. Hàm thuần. */
export function phanLoaiLoi(code: string | null, status: number | null): KetQuaTai<never> {
  return laKhongTimThayKhach(code)
    ? { kieu: "khongTimThayKhach" }
    : { kieu: "loi", maLoi: code, status };
}

// ── Phần GHI (lượt 2): điều chỉnh · duyệt · từ chối ─────────────────────────────────────────────────────
export type LoyaltyAdjustmentRequestDto = Schemas["eCommerce.Loyalty.LoyaltyAdjustmentRequestDto"];
export type AdjustPointsDto = Schemas["eCommerce.Loyalty.AdjustPointsDto"];
export type RejectAdjustmentDto = Schemas["eCommerce.Loyalty.RejectAdjustmentDto"];

/** Trạng thái yêu cầu điều chỉnh (DTO trả tên enum dạng chuỗi). */
const ADJUSTMENT_STATUSES = ["PendingApproval", "Approved", "Rejected", "Applied", "Cancelled"] as const;
export type AdjustmentStatusKey = (typeof ADJUSTMENT_STATUSES)[number];
export const LOC_TRANG_THAI_YEU_CAU: readonly AdjustmentStatusKey[] = ADJUSTMENT_STATUSES;

export function khoaTrangThaiYeuCau(value: string | null | undefined): AdjustmentStatusKey | null {
  return (ADJUSTMENT_STATUSES as readonly string[]).includes(value ?? "")
    ? (value as AdjustmentStatusKey)
    : null;
}

export function toneTrangThaiYeuCau(
  value: string | null | undefined,
): "warning" | "success" | "danger" | "neutral" {
  if (value === "PendingApproval") return "warning";
  if (value === "Applied" || value === "Approved") return "success";
  if (value === "Rejected") return "danger";
  return "neutral";
}

/** Bộ lọc `status` mặc định `PendingApproval`; `all` = bỏ lọc; giá trị lạ về mặc định. */
export function chuanHoaLocTrangThai(value: string | null | undefined): AdjustmentStatusKey | "all" {
  if (value === "all") return "all";
  return khoaTrangThaiYeuCau(value) ?? "PendingApproval";
}

/** Ma trận quyền của tab "Chờ duyệt" (`D-502` Q4): 4 ca. */
export type TrangThaiTabChoDuyet = "an" | "thieuQuyenDoc" | "xem" | "xemVaDuyet";

export function trangThaiTabChoDuyet(granted: ReadonlySet<string>): TrangThaiTabChoDuyet {
  const adjust = granted.has(QUYEN.adjust);
  const approve = granted.has(QUYEN.approve);
  if (adjust && approve) return "xemVaDuyet";
  if (adjust) return "xem";
  return approve ? "thieuQuyenDoc" : "an";
}

export type LoiBieuMauDieuChinh = Partial<
  Record<"customerId" | "amount" | "reason" | "ticketId", "required" | "invalid">
>;

/** Số nhập tay: chấp nhận `,` hoặc `.` làm dấu thập phân, tối đa 2 số lẻ (`Floor2`); `0`/NaN ⇒ `null`. */
export function docSoDiem(raw: string): number | null {
  const chuan = raw.trim().replace(/\s/g, "").replace(",", ".");
  if (!/^[+-]?\d+(\.\d{1,2})?$/.test(chuan)) return null;
  const so = Number(chuan);
  return Number.isFinite(so) && so !== 0 ? so : null;
}

/**
 * Kiểm form điều chỉnh ở **client** (lớp 1; server kiểm lại — lớp 2): `reason`/`ticketId` **trim**, rỗng ⇒ lỗi tại
 * chỗ và **không gửi**; `amount ≠ 0`; `customerId` đúng GUID. Hàm thuần.
 */
export function kiemDieuChinh(input: {
  customerId: string;
  amount: string;
  reason: string;
  ticketId: string;
}): { ok: true; body: AdjustPointsDto } | { ok: false; loi: LoiBieuMauDieuChinh } {
  const loi: LoiBieuMauDieuChinh = {};
  const customerId = input.customerId.trim();
  const reason = input.reason.trim();
  const ticketId = input.ticketId.trim();
  const amount = docSoDiem(input.amount);

  if (!customerId) loi.customerId = "required";
  else if (!laGuid(customerId)) loi.customerId = "invalid";
  if (input.amount.trim() === "") loi.amount = "required";
  else if (amount === null) loi.amount = "invalid";
  if (!reason) loi.reason = "required";
  if (!ticketId) loi.ticketId = "required";

  if (Object.keys(loi).length > 0 || amount === null) return { ok: false, loi };
  return { ok: true, body: { customerId, amount, reason, ticketId } };
}

/** Lý do từ chối: trim; rỗng/khoảng trắng ⇒ `null` (nút gửi vô hiệu, 0 request). */
export function kiemLyDoTuChoi(reason: string): string | null {
  const r = reason.trim();
  return r === "" ? null : r;
}

/** Khoá thông điệp lỗi khi GHI: mã Loyalty (`khoaLoi`) → `403` không mã ⇒ `forbidden` → `null` (hiện thông điệp server). */
export function khoaLoiGhi(code: string | null | undefined, status: number | null | undefined): string | null {
  return khoaLoi(code) ?? (status === 403 ? "forbidden" : null);
}

/**
 * **Single-flight** (F7): trong lúc một lời gọi chưa xong, các lời gọi tiếp theo bị bỏ (trả `undefined`) ⇒ bấm đúp
 * chỉ tạo **một** request. Dùng cùng `disabled` của nút (hai lớp).
 */
export function chongBamLap<A extends unknown[], R>(
  fn: (...args: A) => Promise<R>,
): (...args: A) => Promise<R | undefined> {
  let dangChay = false;
  return async (...args: A) => {
    if (dangChay) return undefined;
    dangChay = true;
    try {
      return await fn(...args);
    } finally {
      dangChay = false;
    }
  };
}
