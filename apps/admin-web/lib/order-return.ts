/**
 * **Phiếu trả hàng** (`SAL-006`, `/api/v1/order-returns`) — phần thuần dùng chung cho danh sách, chi tiết,
 * thao tác trên phiếu và khối phiếu trả ở chi tiết đơn. Không kéo `next-auth`/`next` ⇒ dùng được ở client
 * component và test vitest.
 */
import type { components } from "@ecommerce/api-client/schema";

import { amount, money, vnDateToUtcIso } from "./format";
import type { OrderDetailDto } from "./order";

type Schemas = components["schemas"];

export type OrderReturnDto = Schemas["eCommerce.Sales.Dtos.OrderReturnDto"];
export type OrderReturnLineDto = Schemas["eCommerce.Sales.Dtos.OrderReturnLineDto"];
export type OrderRefundDto = Schemas["eCommerce.Sales.Dtos.OrderRefundDto"];
export type OrderReturnHistoryDto = Schemas["eCommerce.Sales.Dtos.OrderReturnHistoryDto"];
export type WarehouseDto = Schemas["eCommerce.Application.Contracts.Inventory.WarehouseDto"];

export const RETURN_API = "/api/v1/order-returns";
export const RETURN_PAGE_SIZE = 20;

/** Route đòi **cả** hai: quyền module ở cấp class và quyền xem phiếu (`SAL-006-arch` §3.5). */
export const RETURN_PERMISSIONS = {
  orders: "eCommerce.Orders",
  view: "eCommerce.Orders.Return.View",
} as const;

// ── Lý do trả của nhân viên (`D-678`) ───────────────────────────────────────────────────────────────

/** Mã lý do đóng (`BR-014`). Chỉ thêm mã ở cuối, không đổi nghĩa mã đã dùng; API chưa cấp danh mục. */
export const RETURN_REASONS = [
  { code: "HANG_LOI", labelKey: "defective" },
  { code: "GIAO_SAI", labelKey: "wrongItem" },
  { code: "KHONG_DUNG_MO_TA", labelKey: "notAsDescribed" },
  { code: "DOI_Y", labelKey: "changedMind" },
  { code: "KHAC", labelKey: "other" },
] as const;

/** Mã bắt buộc kèm mô tả. */
export const RETURN_REASON_OTHER = "KHAC";

/** Nhãn của mã lý do; mã ngoài danh mục (mã của sàn) hiện nguyên mã. */
export function returnReasonText(t: (key: string) => string, code: string): string {
  const known = RETURN_REASONS.find((reason) => reason.code === code);
  return known ? t(`create.reasons.${known.labelKey}`) : code;
}

// ── Dữ liệu đọc kèm của đơn và kho (`D-680`) ────────────────────────────────────────────────────────

/** Số đơn; server không đọc được đơn thì còn 8 ký tự đầu của id. */
export function returnOrderLabel(phieu: Pick<OrderReturnDto, "orderNumber" | "orderId">): string | null {
  return phieu.orderNumber || phieu.orderId?.slice(0, 8) || null;
}

export function warehouseLabel(warehouse: Pick<WarehouseDto, "id" | "code" | "name">): string {
  return [warehouse.code, warehouse.name].filter(Boolean).join(" · ") || (warehouse.id ?? "").slice(0, 8);
}

/** Tên kho của phiếu; không đọc được danh sách hoặc không thấy kho thì còn 8 ký tự đầu. */
export function returnWarehouseName(warehouses: readonly WarehouseDto[], warehouseId: string): string {
  const found = warehouses.find((warehouse) => warehouse.id === warehouseId);
  return found ? warehouseLabel(found) : warehouseId.slice(0, 8);
}

export type CollectionState = "collected" | "notCollected" | "unreadable";

/** `PaymentStatus` đã từng thu tiền: `Paid`, `PartiallyRefunded`, `Refunded`. */
const COLLECTED_PAYMENT: readonly number[] = [2, 3, 4];

/** Đơn đã ghi nhận thu tiền chưa; `null` = đọc đơn hỏng. Chỉ để cảnh báo, không chặn thao tác. */
export function collectionState(order: Pick<OrderDetailDto, "paymentStatus"> | null): CollectionState {
  const status = order?.paymentStatus;
  if (status === null || status === undefined) return "unreadable";
  return COLLECTED_PAYMENT.includes(status) ? "collected" : "notCollected";
}

// ── Ba trục trạng thái (luôn hiện đủ ba nhãn, không gộp — ADR-02) ────────────────────────────────────

export const RETURN_AXES = ["status", "goodsStatus", "refundStatus"] as const;
export type ReturnAxis = (typeof RETURN_AXES)[number];

export const RETURN_AXIS_VALUES: Record<ReturnAxis, readonly string[]> = {
  status: ["Requested", "Approved", "Rejected", "Cancelled", "Received", "Closed"],
  goodsStatus: ["Awaiting", "PartiallyReceived", "Received", "Waived", "NotReturned"],
  refundStatus: ["NotRequired", "Pending", "Processing", "Succeeded", "Failed", "Unknown"],
};

/** `axis` của dòng lịch sử → trục tương ứng của phiếu. */
export const HISTORY_AXIS: Record<string, ReturnAxis> = {
  Lifecycle: "status",
  Goods: "goodsStatus",
  Refund: "refundStatus",
};

export const REFUND_ATTEMPT_STATUSES: readonly string[] = ["Processing", "Succeeded", "Failed", "Unknown"];
export const REFUND_METHODS: readonly string[] = ["Original", "Manual", "None"];
export const DISPOSITIONS: readonly string[] = ["Unset", "Restock", "Damaged", "ReturnToSupplier"];
export const ACTOR_TYPES: readonly string[] = [
  "Customer",
  "Staff",
  "SystemJob",
  "MarketplaceWebhook",
  "PaymentGateway",
  "Reconciliation",
];

export type ReturnTone = "success" | "warning" | "danger" | "info" | "neutral";

const TONES: Record<string, ReturnTone> = {
  Requested: "info",
  Approved: "info",
  Rejected: "danger",
  Cancelled: "danger",
  Received: "success",
  PartiallyReceived: "warning",
  Awaiting: "neutral",
  Waived: "neutral",
  NotReturned: "danger",
  NotRequired: "neutral",
  Pending: "warning",
  Processing: "info",
  Succeeded: "success",
  Failed: "danger",
  // Chưa rõ kết quả KHÔNG phải thất bại (ADR-08).
  Unknown: "warning",
};

export function returnTone(value: string | null | undefined): ReturnTone {
  return TONES[value ?? ""] ?? "neutral";
}

/** Nhãn của một giá trị enum dạng chuỗi; giá trị lạ hiện nguyên văn thay vì khoá i18n thiếu. */
export function enumLabel(
  t: (key: string) => string,
  group: string,
  known: readonly string[],
  value: string | null | undefined,
  dash = "—",
): string {
  if (!value) return dash;
  return known.includes(value) ? t(`${group}.${value}`) : value;
}

// ── Bộ lọc danh sách (URL ↔ API) ────────────────────────────────────────────────────────────────────

export type ReturnListFilter = {
  status: string;
  goodsStatus: string;
  refundStatus: string;
  orderId: string;
  from: string;
  to: string;
  page: number;
};

/**
 * Giá trị trạng thái lạ được giữ nguyên để API trả `400` (không lặng lẽ bỏ bộ lọc); ngày sai dạng thì bỏ,
 * để "bộ lọc đang áp" không nói khác với truy vấn thật.
 */
export function readReturnFilter(sp: Record<string, string | string[] | undefined>): ReturnListFilter {
  const one = (key: string): string => {
    const value = sp[key];
    return typeof value === "string" ? value.trim() : "";
  };
  const day = (key: string): string => (vnDateToUtcIso(one(key)) ? one(key) : "");

  return {
    status: one("status"),
    goodsStatus: one("goodsStatus"),
    refundStatus: one("refundStatus"),
    orderId: one("orderId"),
    from: day("from"),
    to: day("to"),
    page: Math.max(1, Math.trunc(Number(one("page"))) || 1),
  };
}

const FILTER_KEYS = [...RETURN_AXES, "orderId", "from", "to"] as const;
export type ReturnFilterKey = (typeof FILTER_KEYS)[number];

export function appliedReturnFilters(filter: ReturnListFilter): Array<{ key: ReturnFilterKey; value: string }> {
  return FILTER_KEYS.filter((key) => filter[key] !== "").map((key) => ({ key, value: filter[key] }));
}

/** Tham số trên URL của màn (không gồm `page`, bộ phân trang tự thêm). */
export function returnUrlParams(filter: ReturnListFilter): Record<string, string> {
  return Object.fromEntries(appliedReturnFilters(filter).map(({ key, value }) => [key, value]));
}

export function returnApiQuery(filter: ReturnListFilter, pageSize = RETURN_PAGE_SIZE): string {
  const q = new URLSearchParams({ Page: String(filter.page), PageSize: String(pageSize) });
  if (filter.orderId) q.set("OrderId", filter.orderId);
  if (filter.status) q.set("Status", filter.status);
  if (filter.goodsStatus) q.set("GoodsStatus", filter.goodsStatus);
  if (filter.refundStatus) q.set("RefundStatus", filter.refundStatus);
  const fromUtc = vnDateToUtcIso(filter.from);
  const toUtc = vnDateToUtcIso(filter.to, true);
  if (fromUtc) q.set("FromUtc", fromUtc);
  if (toUtc) q.set("ToUtc", toUtc);
  return q.toString();
}

// ── Đọc lỗi theo `error.code` ───────────────────────────────────────────────────────────────────────

/**
 * `business` = có mã `eCommerce:*` (đọc mã, KHÔNG suy từ HTTP — `D-654`). Ba loại không có mã đọc theo HTTP:
 * `notFound` (404), `invalid` (400), `denied` (403 của phân quyền).
 */
export type ReturnErrorKind = "business" | "notFound" | "invalid" | "denied" | "system";

export type ReturnError = {
  kind: ReturnErrorKind;
  status: number | null;
  code: string | null;
  /** `null` khi không gọi được API (lỗi mạng): UI dùng câu của riêng mình. */
  message: string | null;
};

/** Nhận `ApiError` hoặc `ApiFailure` (cùng hình dạng `status`/`code`/`message`). */
export function readReturnError(error: unknown): ReturnError {
  const e = (error ?? {}) as { status?: unknown; code?: unknown; message?: unknown };
  if (typeof e.status !== "number") return { kind: "system", status: null, code: null, message: null };

  const status = e.status;
  const code = typeof e.code === "string" && e.code ? e.code : null;
  const message = typeof e.message === "string" ? e.message : null;

  let kind: ReturnErrorKind = "system";
  if (code?.startsWith("eCommerce:")) kind = "business";
  else if (status === 404) kind = "notFound";
  else if (status === 400) kind = "invalid";
  else if (status === 403 && (code === null || code.startsWith("Volo.Authorization"))) kind = "denied";

  return { kind, status, code, message };
}

// ── Quy tắc hiển thị (SRS §10) ──────────────────────────────────────────────────────────────────────

/** Phiếu cũ sai tiền: dòng chưa có phân bổ thuế ⇒ tổng thuế của phiếu cũng không tin được. */
export function isLegacyAmount(phieu: Pick<OrderReturnDto, "lines">): boolean {
  return (phieu.lines ?? []).some((line) => line.taxAmount === null || line.taxAmount === undefined);
}

/** Lần qua cổng đã thành công mà cổng không trả mã hoàn (`D-671`). */
export function isMissingProviderRefundId(refund: OrderRefundDto): boolean {
  return refund.method === "Original" && refund.status === "Succeeded" && !refund.providerRefundId;
}

export function isPartiallyRefunded(phieu: Pick<OrderReturnDto, "refundedAmount" | "refundProposedAmount">): boolean {
  const refunded = phieu.refundedAmount ?? 0;
  return refunded > 0 && refunded < (phieu.refundProposedAmount ?? 0);
}

/** VND không có số lẻ; tiền tệ khác giữ tối đa 2 số lẻ kèm mã. */
export function returnMoney(value: number | null | undefined, currency: string | null | undefined): string {
  if (value === null || value === undefined) return "—";
  return !currency || currency === "VND" ? money(value) : `${amount(value)} ${currency}`;
}
