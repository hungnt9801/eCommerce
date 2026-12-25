/**
 * **Tạo phiếu trả từ chi tiết đơn** (`SAL-006` §6.1, `SAL-006-arch` §7) — phần thuần: điều kiện hiện nút, trạng thái
 * form (giữ khoá chống trùng), dựng payload, gửi và đổi lỗi. Server vẫn kiểm lại mọi điều kiện.
 */
import type { components } from "@ecommerce/api-client/schema";

import { docLoiApi } from "./api-error";
import { docCorrelationId } from "./correlation";
import {
  RETURN_API,
  RETURN_PERMISSIONS,
  RETURN_REASON_OTHER,
  readReturnError,
  warehouseLabel,
  type OrderReturnDto,
  type WarehouseDto,
} from "./order-return";
import { RETURN_ACTION_PERMISSIONS } from "./order-return-actions";
import type { OrderDetailDto, OrderLineItemDto } from "./order";

export type CreateReturnInput = components["schemas"]["eCommerce.Sales.Dtos.CreateOrderReturnInput"];

export const REASON_TEXT_MAX = 512;

/** `ReturnStatus` của đơn (trục 4) và `FulfillmentStatus.Delivered`. */
const ORDER_RETURN_OPEN = 0;
const ORDER_RETURN_REJECTED = 3;
export const ORDER_PARTIALLY_RETURNED = 6;
const DELIVERED = 5;

// ── Quyền và điều kiện hiện nút ─────────────────────────────────────────────────────────────────────

export const canViewReturns = (granted: ReadonlySet<string>) =>
  granted.has(RETURN_PERMISSIONS.orders) && granted.has(RETURN_PERMISSIONS.view);

export const canRequestReturn = (granted: ReadonlySet<string>) =>
  granted.has(RETURN_ACTION_PERMISSIONS.orders) && granted.has(RETURN_ACTION_PERMISSIONS.request);

export const returnableQuantity = (line: Pick<OrderLineItemDto, "quantity" | "returnedQuantity">) =>
  Math.max(0, (line.quantity ?? 0) - (line.returnedQuantity ?? 0));

export type CreateBlock = "cancelled" | "notDelivered" | "rejected" | "existing" | "nothingLeft";

/**
 * Lý do chưa tạo được phiếu; `null` = hiện nút. Đơn chỉ nhận phiếu khi trục trả còn `Open` (huỷ phiếu đưa đơn về
 * `Open`, từ chối thì không). Hạn đổi trả client không biết ⇒ server trả `Return:0005`.
 */
export function returnCreateBlock(
  order: Pick<OrderDetailDto, "isCancelled" | "fulfillmentStatus" | "returnStatus" | "lines">,
): CreateBlock | null {
  if (order.isCancelled) return "cancelled";

  const trucTra = Number(order.returnStatus ?? ORDER_RETURN_OPEN);
  if (trucTra === ORDER_RETURN_REJECTED) return "rejected";
  if (trucTra !== ORDER_RETURN_OPEN) return "existing";
  if (Number(order.fulfillmentStatus) !== DELIVERED) return "notDelivered";

  return (order.lines ?? []).some((line) => returnableQuantity(line) > 0) ? null : "nothingLeft";
}

/** Phiếu còn hiệu lực: phiếu bị từ chối/huỷ không còn tiền để theo dõi. */
export const liveReturns = (returns: OrderReturnDto[]) =>
  returns.filter((phieu) => phieu.status !== "Rejected" && phieu.status !== "Cancelled");

// ── Form ────────────────────────────────────────────────────────────────────────────────────────────

export type WarehouseOption = { id: string; label: string };

/** `noActive` = đọc được mà không có kho hoạt động; `unreadable` = đọc hỏng và đơn chưa gán kho. */
export type WarehouseMissing = "noActive" | "unreadable";
export type WarehouseChoices = { options: WarehouseOption[]; missing: WarehouseMissing | null };

/** Kho chọn được cho phiếu (`D-679`): chỉ rơi về kho của đơn khi **đọc hỏng** (`all === null`). */
export function warehouseChoices(
  all: readonly WarehouseDto[] | null,
  orderWarehouseId: string | null | undefined,
): WarehouseChoices {
  if (all === null) {
    return orderWarehouseId
      ? { options: [{ id: orderWarehouseId, label: orderWarehouseId.slice(0, 8) }], missing: null }
      : { options: [], missing: "unreadable" };
  }

  const options = all.flatMap((w) => (w.isActive && w.id ? [{ id: w.id, label: warehouseLabel(w) }] : []));
  return { options, missing: options.length > 0 ? null : "noActive" };
}

export type CreateLineDraft = {
  orderLineId: string;
  sku: string;
  purchased: number;
  returned: number;
  returnable: number;
  quantity: string;
};

export type CreateForm = {
  /** Sinh một lần khi mở form, đi theo mọi lần gửi lại của form này (`BR-003`). */
  idempotencyKey: string;
  warehouses: WarehouseOption[];
  warehouseId: string;
  reasonCode: string;
  reasonText: string;
  lines: CreateLineDraft[];
};

/** Chụp dòng và kho lúc mở form: tải lại trang giữa chừng không đổi nội dung sẽ gửi lại. */
export function openCreateForm(
  lines: OrderLineItemDto[] | null | undefined,
  warehouses: WarehouseOption[],
  orderWarehouseId: string | null | undefined,
  newKey: () => string,
): CreateForm {
  const preferred = warehouses.find((w) => w.id === orderWarehouseId) ?? (warehouses.length === 1 ? warehouses[0] : null);

  return {
    idempotencyKey: newKey(),
    warehouses,
    warehouseId: preferred?.id ?? "",
    reasonCode: "",
    reasonText: "",
    lines: (lines ?? [])
      .filter((line) => returnableQuantity(line) > 0)
      .map((line) => ({
        orderLineId: line.id ?? "",
        sku: line.sku ?? "",
        purchased: line.quantity ?? 0,
        returned: line.returnedQuantity ?? 0,
        returnable: returnableQuantity(line),
        quantity: "0",
      })),
  };
}

export type CreateProblem =
  | "warehouseRequired"
  | "reasonRequired"
  | "reasonTextRequired"
  | "reasonTextLong"
  | "quantityInvalid"
  | "quantityTooHigh"
  | "nothingSelected";

export type BuiltCreate = { ok: true; body: CreateReturnInput } | { ok: false; problem: CreateProblem };

const bad = (problem: CreateProblem) => ({ ok: false, problem }) as const;

/** Số lượng theo kiểu của dòng đơn: số nguyên (`int`). Ô trống = không trả dòng đó. */
export function buildCreateReturn(orderId: string, form: CreateForm): BuiltCreate {
  if (!form.warehouseId) return bad("warehouseRequired");
  if (!form.reasonCode) return bad("reasonRequired");

  const reasonText = form.reasonText.trim();
  if (form.reasonCode === RETURN_REASON_OTHER && !reasonText) return bad("reasonTextRequired");
  if (reasonText.length > REASON_TEXT_MAX) return bad("reasonTextLong");

  const lines: CreateReturnInput["lines"] = [];
  for (const draft of form.lines) {
    const raw = draft.quantity.trim();
    if (raw !== "" && !/^\d+$/.test(raw)) return bad("quantityInvalid");

    const quantity = Number(raw);
    if (quantity > draft.returnable) return bad("quantityTooHigh");
    if (quantity > 0) lines.push({ orderLineId: draft.orderLineId, quantity });
  }

  if (lines.length === 0) return bad("nothingSelected");

  return {
    ok: true,
    body: {
      orderId,
      warehouseId: form.warehouseId,
      reasonCode: form.reasonCode,
      reasonText: reasonText || null,
      idempotencyKey: form.idempotencyKey,
      lines,
    },
  };
}

// ── Gửi và đọc kết quả ──────────────────────────────────────────────────────────────────────────────

export type CreateReturnResult =
  | { ok: true; id: string; returnNumber: string; alreadyExists: boolean }
  | { ok: false; error: unknown; correlationId: string | null };

/** Gửi đúng một lần, không tự thử lại. `200` không đọc được phiếu ⇒ coi là chưa rõ kết quả. */
export async function postCreateReturn(body: CreateReturnInput, send: typeof fetch = fetch): Promise<CreateReturnResult> {
  try {
    const res = await send(`/api/proxy${RETURN_API.replace(/^\/api/, "")}`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body),
    });

    let payload: unknown = null;
    try {
      payload = JSON.parse(await res.text());
    } catch {
      payload = null;
    }

    const correlationId = docCorrelationId(res.headers);
    if (res.status !== 200) return { ok: false, error: docLoiApi(payload, res.status), correlationId };

    const phieu = payload as OrderReturnDto | null;
    if (!phieu?.id) return { ok: false, error: null, correlationId };

    return {
      ok: true,
      id: phieu.id,
      returnNumber: phieu.returnNumber ?? phieu.id.slice(0, 8),
      alreadyExists: phieu.alreadyExists === true,
    };
  } catch (error) {
    return { ok: false, error, correlationId: null };
  }
}

export const CREATE_ERROR_KEYS = [
  "keyReused",
  "window",
  "overQuantity",
  "orderState",
  "orderChanged",
  "warehouseUnavailable",
  "conflict",
  "busy",
  "invalid",
  "rejected",
  "denied",
  "signedOut",
  "unknownOutcome",
] as const;
export type CreateErrorKey = (typeof CREATE_ERROR_KEYS)[number];

export type CreateFailure = {
  key: CreateErrorKey;
  /** Đóng form và tải lại: khoá đã bị dùng hoặc đơn không còn nhận phiếu. Còn lại giữ form (giữ khoá). */
  close: boolean;
  tone: "danger" | "warning";
  code: string | null;
  /** Câu của server, chỉ cho `invalid` (lỗi trường, không có mã). */
  detail: string | null;
};

const BY_CODE: Record<string, CreateErrorKey> = {
  "eCommerce:Messaging:0001": "keyReused",
  "eCommerce:Messaging:0002": "busy",
  "eCommerce:Lock:0001": "busy",
  "eCommerce:Return:0002": "conflict",
  "eCommerce:Return:0005": "window",
  "eCommerce:Sales:0011": "overQuantity",
  "eCommerce:Order:0001": "orderState",
  "eCommerce:Order:0002": "orderChanged",
  "eCommerce:Order:0006": "orderState",
  "eCommerce:Order:0010": "orderState",
  "eCommerce:Inventory:0002": "warehouseUnavailable",
};

const CLOSE_KEYS: CreateErrorKey[] = ["keyReused", "orderState"];

/**
 * Phân loại theo `error.code`; chỉ lỗi không có mã mới đọc theo HTTP (`D-654`). Mã chưa có câu riêng (kể cả
 * `Sales:0010`) ⇒ câu chung `rejected` + mã.
 */
export function describeCreateFailure(error: unknown): CreateFailure {
  const e = readReturnError(error);

  let key: CreateErrorKey;
  if (e.kind === "business") key = BY_CODE[e.code ?? ""] ?? "rejected";
  else if (e.kind === "system") key = e.status === 401 ? "signedOut" : "unknownOutcome";
  else key = e.kind === "notFound" ? "rejected" : e.kind;

  return {
    key,
    close: CLOSE_KEYS.includes(key),
    tone: key === "unknownOutcome" || key === "keyReused" ? "warning" : "danger",
    code: e.code,
    detail: key === "invalid" ? e.message : null,
  };
}
