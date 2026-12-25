/**
 * **Thao tác ghi trên phiếu trả** (`SAL-006` §3, §10) — phần thuần: điều kiện hiện nút, số lần hoàn / số đợt nhận,
 * dựng payload và đổi lỗi thành thông điệp. Điều kiện hiện nút chỉ để ẩn/hiện, server vẫn kiểm lại.
 */
import type { components } from "@ecommerce/api-client/schema";

import { docLoiApi } from "./api-error";
import { docCorrelationId } from "./correlation";
import { RETURN_API, isLegacyAmount, readReturnError, type OrderReturnDto, type OrderReturnLineDto } from "./order-return";

type Schemas = components["schemas"];
export type ReasonInput = Schemas["eCommerce.Sales.Dtos.LyDoTraHangInput"];
export type SettleInput = Schemas["eCommerce.Sales.Dtos.ChotTienHoanInput"];
export type ReceiptInput = Schemas["eCommerce.Sales.Dtos.ReceiveOrderReturnInput"];
export type ManualRefundInput = Schemas["eCommerce.Sales.Dtos.GhiNhanHoanTienInput"];
export type GatewayRefundInput = Schemas["eCommerce.Sales.Dtos.HoanQuaCongInput"];

export const REASON_MIN = 3;
export const REASON_MAX = 512;
export const EVIDENCE_MAX = 128;

// ── Nút theo trạng thái + quyền ─────────────────────────────────────────────────────────────────────

/** Route ghi đòi **cả** `Orders` (cấp class) **và** quyền con (`SAL-006-arch` §3.5). */
export const RETURN_ACTION_PERMISSIONS = {
  orders: "eCommerce.Orders",
  approve: "eCommerce.Orders.Return.Approve",
  request: "eCommerce.Orders.Return.Request",
  receive: "eCommerce.Orders.Return.Receive",
  refundManual: "eCommerce.Orders.Return.RefundManual",
  refundGateway: "eCommerce.Payments.Refund",
} as const;

export type ReturnActionId =
  | "approve"
  | "reject"
  | "receive"
  | "refundManual"
  | "refundGateway"
  | "settle"
  | "close"
  | "cancel";

export const RETURN_ACTION_PATHS: Record<ReturnActionId, string> = {
  approve: "approve",
  reject: "reject",
  receive: "receipt",
  refundManual: "refund/manual",
  refundGateway: "refund",
  settle: "refund/settle",
  close: "close",
  cancel: "cancel",
};

const is = (value: string | null | undefined, ...allowed: string[]) => allowed.includes(value ?? "");

/** Số còn được hoàn = đề nghị − đã hoàn (làm tròn 2 số lẻ để bỏ sai số số thực). */
export function remainingRefund(phieu: Pick<OrderReturnDto, "refundProposedAmount" | "refundedAmount">): number {
  const left = (phieu.refundProposedAmount ?? 0) - (phieu.refundedAmount ?? 0);
  return Math.max(0, Math.round(left * 100) / 100);
}

export function availableReturnActions(phieu: OrderReturnDto, granted: ReadonlySet<string>): ReturnActionId[] {
  const P = RETURN_ACTION_PERMISSIONS;
  if (!granted.has(P.orders)) return [];

  const legacy = isLegacyAmount(phieu);
  const goodsDone = is(phieu.goodsStatus, "Received", "Waived");
  const moneyOpen =
    is(phieu.status, "Requested", "Approved", "Received") &&
    is(phieu.refundStatus, "Pending", "Failed") &&
    !(phieu.refunds ?? []).some((r) => is(r.status, "Processing", "Unknown"));
  // Thiết lập `RequireGoodsReceipt` không có trong DTO ⇒ theo mặc định (bật): hàng phải về đủ.
  const canRefund = moneyOpen && !legacy && phieu.goodsStatus === "Received" && remainingRefund(phieu) > 0;

  const rules: Array<[ReturnActionId, string, boolean]> = [
    ["approve", P.approve, phieu.status === "Requested"],
    ["reject", P.approve, phieu.status === "Requested"],
    ["receive", P.receive, phieu.status === "Approved" && is(phieu.goodsStatus, "Awaiting", "PartiallyReceived")],
    ["refundManual", P.refundManual, canRefund],
    [
      "refundGateway",
      P.refundGateway,
      canRefund && phieu.gatewayRefundEnabled === true && phieu.gatewayRefundAttemptsExhausted === false,
    ],
    ["settle", P.refundManual, moneyOpen && !legacy && goodsDone],
    [
      "close",
      P.approve,
      is(phieu.status, "Approved", "Received") && goodsDone && is(phieu.refundStatus, "Succeeded", "NotRequired") && !legacy,
    ],
    [
      "cancel",
      P.request,
      is(phieu.status, "Requested", "Approved") &&
        !is(phieu.goodsStatus, "Received", "PartiallyReceived") &&
        is(phieu.refundStatus, "NotRequired", "Pending") &&
        (phieu.refundedAmount ?? 0) === 0,
    ],
  ];

  return rules.filter(([, permission, allowed]) => allowed && granted.has(permission)).map(([id]) => id);
}

// ── Payload ─────────────────────────────────────────────────────────────────────────────────────────

export type InputProblem =
  | "reasonShort"
  | "reasonRequired"
  | "reasonLong"
  | "amountRequired"
  | "amountTooHigh"
  | "evidenceRequired"
  | "evidenceLong"
  | "receiptRange"
  | "dispositionRequired"
  | "receiptNothing";

export type Built<T> = { ok: true; body: T } | { ok: false; problem: InputProblem };

const bad = (problem: InputProblem) => ({ ok: false, problem }) as const;

export const nextAttemptNo = (phieu: Pick<OrderReturnDto, "lastRefundAttemptNo">) => (phieu.lastRefundAttemptNo ?? 0) + 1;

export const nextReceiptRevision = (phieu: Pick<OrderReturnDto, "lastReceiptRevision">) =>
  (phieu.lastReceiptRevision ?? 0) + 1;

/** Lý do từ chối/huỷ: 3–512 ký tự. */
export function buildReasonInput(reason: string): Built<ReasonInput> {
  const lyDo = reason.trim();
  if (lyDo.length < REASON_MIN) return bad("reasonShort");
  return lyDo.length > REASON_MAX ? bad("reasonLong") : { ok: true, body: { lyDo } };
}

export function buildSettleInput(reason: string): Built<SettleInput> {
  const lyDo = reason.trim();
  if (!lyDo) return bad("reasonRequired");
  return lyDo.length > REASON_MAX ? bad("reasonLong") : { ok: true, body: { lyDo } };
}

/** `raw` là chuỗi số của `MoneyInput`. */
function readAmount(phieu: OrderReturnDto, raw: string | null): Built<number> {
  const amount = raw ? Number(raw) : Number.NaN;
  if (!Number.isFinite(amount) || amount <= 0) return bad("amountRequired");
  return amount > remainingRefund(phieu) ? bad("amountTooHigh") : { ok: true, body: amount };
}

export function buildManualRefund(phieu: OrderReturnDto, raw: string | null, evidence: string): Built<ManualRefundInput> {
  const amount = readAmount(phieu, raw);
  if (!amount.ok) return amount;

  const evidenceReference = evidence.trim();
  if (!evidenceReference) return bad("evidenceRequired");
  if (evidenceReference.length > EVIDENCE_MAX) return bad("evidenceLong");

  return { ok: true, body: { attemptNo: nextAttemptNo(phieu), soTien: amount.body, evidenceReference } };
}

export function buildGatewayRefund(phieu: OrderReturnDto, raw: string | null): Built<GatewayRefundInput> {
  const amount = readAmount(phieu, raw);
  return amount.ok ? { ok: true, body: { attemptNo: nextAttemptNo(phieu), soTien: amount.body } } : amount;
}

export type ReceiptDraft = {
  returnLineId: string;
  sku: string;
  quantity: number;
  received: number;
  /** Số **luỹ kế** đang nhập. */
  count: string;
  disposition: string;
  /** Dòng đã nhận giữ nguyên cách xử lý. */
  locked: string | null;
};

/** Mặc định = số **đã nhận**, không phải số trả: điền sẵn số trả thì một lần bấm là nhập kho hàng chưa về. */
export function receiptDrafts(lines: OrderReturnLineDto[] | null | undefined): ReceiptDraft[] {
  return (lines ?? []).map((line) => {
    const received = line.receivedQuantity ?? 0;
    const locked = received > 0 ? (line.disposition ?? null) : null;
    return {
      returnLineId: line.id ?? "",
      sku: line.sku ?? "",
      quantity: line.quantity ?? 0,
      received,
      count: String(received),
      disposition: locked ?? "Unset",
      locked,
    };
  });
}

export function buildReceiptInput(phieu: OrderReturnDto, drafts: ReceiptDraft[]): Built<ReceiptInput> {
  const lines: ReceiptInput["lines"] = [];
  let grew = false;

  for (const draft of drafts) {
    const count = draft.count.trim() === "" ? Number.NaN : Number(draft.count);
    if (!Number.isInteger(count) || count < draft.received || count > draft.quantity) return bad("receiptRange");

    const disposition = count === 0 ? "Unset" : (draft.locked ?? draft.disposition);
    if (count > 0 && disposition === "Unset") return bad("dispositionRequired");

    grew ||= count > draft.received;
    lines.push({ returnLineId: draft.returnLineId, receivedQuantity: count, disposition });
  }

  return grew ? { ok: true, body: { receiptRevision: nextReceiptRevision(phieu), lines } } : bad("receiptNothing");
}

// ── Gửi và đọc kết quả ──────────────────────────────────────────────────────────────────────────────

export type ReturnWriteResult =
  | { ok: true }
  | { ok: false; error: unknown; correlationId: string | null };

/** Chỉ **`200`** là thành công. Gửi đúng một lần: không tự thử lại, không tự đổi `attemptNo`/`receiptRevision`. */
export async function postReturnAction(
  returnId: string,
  action: ReturnActionId,
  body: unknown,
  send: typeof fetch = fetch,
): Promise<ReturnWriteResult> {
  const url = `/api/proxy${RETURN_API.replace(/^\/api/, "")}/${encodeURIComponent(returnId)}/${RETURN_ACTION_PATHS[action]}`;

  try {
    const res = await send(url, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    if (res.status === 200) return { ok: true };

    let payload: unknown = null;
    try {
      payload = JSON.parse(await res.text());
    } catch {
      payload = null;
    }

    return { ok: false, error: docLoiApi(payload, res.status), correlationId: docCorrelationId(res.headers) };
  } catch (error) {
    return { ok: false, error, correlationId: null };
  }
}

export const RETURN_ERROR_KEYS = [
  "state",
  "conflict",
  "overRefund",
  "noTransaction",
  "unknownRefund",
  "attemptsExhausted",
  "goodsNotReady",
  "moneyNotSettled",
  "evidenceRequired",
  "gatewayDisabled",
  "gatewayRefused",
  "paymentUnresolved",
  "multiplePayments",
  "orderState",
  "orderChanged",
  "warehouseApprove",
  "warehouseReceive",
  "busy",
  "rejected",
  "invalid",
  "notFound",
  "denied",
  "signedOut",
  "unknownOutcome",
] as const;
export type ReturnErrorKey = (typeof RETURN_ERROR_KEYS)[number];

export type ReturnFailure = {
  key: ReturnErrorKey;
  /** Đóng form và tải lại phiếu: dữ liệu đang hiển thị không còn tin được. */
  reload: boolean;
  tone: "danger" | "warning";
  code: string | null;
  /** Câu của server, chỉ cho `invalid` (lỗi trường, không có mã): lỗi `eCommerce:*` không mang câu cho người dùng. */
  detail: string | null;
};

const BY_CODE: Record<string, ReturnErrorKey> = {
  "eCommerce:Return:0001": "state",
  "eCommerce:Return:0002": "conflict",
  "eCommerce:Return:0006": "state",
  "eCommerce:Return:0007": "overRefund",
  "eCommerce:Return:0008": "noTransaction",
  "eCommerce:Return:0009": "unknownRefund",
  "eCommerce:Return:0010": "attemptsExhausted",
  "eCommerce:Return:0011": "goodsNotReady",
  "eCommerce:Return:0012": "moneyNotSettled",
  "eCommerce:Return:0013": "evidenceRequired",
  "eCommerce:Return:0015": "gatewayDisabled",
  "eCommerce:Return:0016": "gatewayRefused",
  "eCommerce:Payment:0011": "paymentUnresolved",
  "eCommerce:Payment:0012": "multiplePayments",
  "eCommerce:Order:0001": "orderState",
  "eCommerce:Order:0002": "orderChanged",
  "eCommerce:Order:0006": "orderState",
  "eCommerce:Order:0010": "orderState",
  "eCommerce:Lock:0001": "busy",
};

/** Kết quả chưa ngã ngũ hoặc cần người đối chiếu: không tô như lỗi thất bại (ADR-08). */
const WARNING_KEYS: ReturnErrorKey[] = ["unknownRefund", "unknownOutcome", "paymentUnresolved", "multiplePayments"];

/** Hai ca không đổi gì ở server và người dùng sửa được ngay trên form. */
const KEEP_FORM_KEYS: ReturnErrorKey[] = ["invalid", "evidenceRequired", "signedOut"];

/**
 * Phân loại theo `error.code`; chỉ lỗi không có mã mới đọc theo HTTP (`D-654`). Mã chưa có câu riêng (kể cả
 * `Sales:0010`) ⇒ câu chung `rejected` + mã. Kho ngừng dùng: việc cần làm khác nhau theo thao tác (`D-682`).
 */
export function describeReturnFailure(error: unknown, action: ReturnActionId): ReturnFailure {
  const e = readReturnError(error);

  let key: ReturnErrorKey;
  // Duyệt không được thì huỷ, không từ chối: đơn bị từ chối không tạo được phiếu khác (SRS §3.1 #3).
  if (e.code === "eCommerce:Inventory:0002") key = action === "approve" ? "warehouseApprove" : "warehouseReceive";
  else if (e.kind === "business") key = BY_CODE[e.code ?? ""] ?? "rejected";
  else if (e.kind === "system") key = e.status === 401 ? "signedOut" : "unknownOutcome";
  else key = e.kind;

  return {
    key,
    reload: !KEEP_FORM_KEYS.includes(key),
    tone: WARNING_KEYS.includes(key) ? "warning" : "danger",
    code: e.code,
    detail: key === "invalid" ? e.message : null,
  };
}
