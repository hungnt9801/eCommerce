import { describe, expect, it, vi as vitest } from "vitest";
import en from "../messages/en.json";
import vi from "../messages/vi.json";
import type { OrderReturnDto } from "./order-return";
import {
  RETURN_ACTION_PATHS,
  RETURN_ACTION_PERMISSIONS,
  RETURN_ERROR_KEYS,
  availableReturnActions,
  buildGatewayRefund,
  buildManualRefund,
  buildReasonInput,
  buildReceiptInput,
  buildSettleInput,
  describeReturnFailure,
  nextAttemptNo,
  nextReceiptRevision,
  postReturnAction,
  receiptDrafts,
  remainingRefund,
  type ReturnActionId,
} from "./order-return-actions";

const ALL: ReadonlySet<string> = new Set(Object.values(RETURN_ACTION_PERMISSIONS));

/** Phiếu hàng đã về đủ, chờ hoàn, cổng bật: mọi thao tác tiền đều được. */
const refundable: OrderReturnDto = {
  id: "r1",
  status: "Received",
  goodsStatus: "Received",
  refundStatus: "Pending",
  refundProposedAmount: 100000,
  refundedAmount: 30000,
  lastRefundAttemptNo: 2,
  lastReceiptRevision: 1,
  gatewayRefundEnabled: true,
  gatewayRefundAttemptsExhausted: false,
  lines: [{ id: "l1", sku: "A", quantity: 3, receivedQuantity: 3, disposition: "Restock", taxAmount: 0 }],
  refunds: [{ status: "Failed" }],
};

const actions = (patch: Partial<OrderReturnDto> = {}, granted = ALL) =>
  availableReturnActions({ ...refundable, ...patch }, granted);

const MONEY: ReturnActionId[] = ["refundManual", "refundGateway", "settle"];
const fresh: Partial<OrderReturnDto> = {
  status: "Requested",
  goodsStatus: "Awaiting",
  refundedAmount: 0,
  refunds: [],
};

describe("nút theo trạng thái và quyền", () => {
  it("phiếu chờ hoàn đủ điều kiện: đúng ba thao tác tiền", () => {
    expect(actions()).toEqual(MONEY);
    expect(actions({ refundStatus: "Failed" })).toEqual(MONEY);
  });

  it.each<[string, Partial<OrderReturnDto>]>([
    ["phiếu đã đóng", { status: "Closed" }],
    ["phiếu đã huỷ", { status: "Cancelled" }],
    ["phiếu bị từ chối", { status: "Rejected" }],
    ["không phải hoàn", { refundStatus: "NotRequired" }],
    ["đang hoàn", { refundStatus: "Processing" }],
    ["đã hoàn xong", { refundStatus: "Succeeded" }],
    ["chưa rõ", { refundStatus: "Unknown" }],
    ["lần hoàn còn chạy", { refunds: [{ status: "Processing" }] }],
    ["lần hoàn chưa rõ", { refunds: [{ status: "Unknown" }] }],
    ["phiếu cũ sai tiền", { lines: [{ taxAmount: null }] }],
  ])("không thao tác tiền khi %s", (_, patch) => {
    expect(actions(patch).filter((a) => MONEY.includes(a))).toEqual([]);
  });

  it.each(["Awaiting", "PartiallyReceived", "NotReturned"])("hàng %s thì không hoàn và không chốt", (goodsStatus) => {
    expect(actions({ status: "Approved", goodsStatus }).filter((a) => MONEY.includes(a))).toEqual([]);
  });

  it("miễn trả hàng: chốt được, không hoàn (thiết lập mặc định đòi hàng về đủ)", () => {
    expect(actions({ status: "Approved", goodsStatus: "Waived" })).toEqual(["settle"]);
  });

  it("đã hoàn đủ số đề nghị thì không còn nút hoàn", () => {
    expect(actions({ refundedAmount: 100000 })).toEqual(["settle"]);
  });

  it.each<[string, Partial<OrderReturnDto>]>([
    ["cờ tắt", { gatewayRefundEnabled: false }],
    ["thiếu cờ", { gatewayRefundEnabled: undefined }],
    ["hết lượt", { gatewayRefundAttemptsExhausted: true }],
    ["thiếu cờ hết lượt", { gatewayRefundAttemptsExhausted: undefined }],
  ])("ẩn hoàn qua cổng khi %s, vẫn còn hoàn tay", (_, patch) => {
    expect(actions(patch)).toEqual(["refundManual", "settle"]);
  });

  it("chờ duyệt: duyệt, từ chối, huỷ", () => {
    expect(actions(fresh)).toEqual(["approve", "reject", "cancel"]);
  });

  it("đã duyệt chờ hàng: nhận hàng, huỷ", () => {
    expect(actions({ ...fresh, status: "Approved" })).toEqual(["receive", "cancel"]);
  });

  it("đã nhận một phần: chỉ nhận tiếp", () => {
    expect(actions({ ...fresh, status: "Approved", goodsStatus: "PartiallyReceived" })).toEqual(["receive"]);
  });

  it("khách không gửi hàng: chỉ huỷ", () => {
    expect(actions({ ...fresh, status: "Approved", goodsStatus: "NotReturned" })).toEqual(["cancel"]);
  });

  it.each<[string, Partial<OrderReturnDto>]>([
    ["đã hoàn một phần", { refundedAmount: 1 }],
    ["đang hoàn", { refundStatus: "Processing" }],
    ["hoàn lỗi", { refundStatus: "Failed" }],
  ])("không huỷ khi %s", (_, patch) => {
    expect(actions({ ...fresh, ...patch })).not.toContain("cancel");
  });

  it("đóng chỉ khi hàng và tiền đã ngã ngũ, không phải phiếu cũ sai tiền", () => {
    expect(actions({ refundStatus: "Succeeded" })).toEqual(["close"]);
    expect(actions({ refundStatus: "NotRequired" })).toEqual(["close"]);
    expect(actions({ refundStatus: "Succeeded", status: "Closed" })).toEqual([]);
    expect(actions({ refundStatus: "Succeeded", status: "Approved", goodsStatus: "Awaiting" })).not.toContain("close");
    expect(actions({ refundStatus: "Succeeded", lines: [{ taxAmount: null }] })).toEqual([]);
  });

  it.each<[string, Partial<OrderReturnDto>, ReturnActionId[]]>([
    [RETURN_ACTION_PERMISSIONS.approve, fresh, ["approve", "reject"]],
    [RETURN_ACTION_PERMISSIONS.request, fresh, ["cancel"]],
    [RETURN_ACTION_PERMISSIONS.receive, { ...fresh, status: "Approved" }, ["receive"]],
    [RETURN_ACTION_PERMISSIONS.refundManual, {}, ["refundManual", "settle"]],
    [RETURN_ACTION_PERMISSIONS.refundGateway, {}, ["refundGateway"]],
    [RETURN_ACTION_PERMISSIONS.approve, { refundStatus: "Succeeded" }, ["close"]],
  ])("thiếu %s thì mất đúng nút của nó", (permission, patch, lost) => {
    const without = new Set([...ALL].filter((p) => p !== permission));
    expect(actions(patch, without)).toEqual(actions(patch).filter((a) => !lost.includes(a)));
  });

  it("thiếu quyền module Orders thì không có nút nào", () => {
    const without = new Set([...ALL].filter((p) => p !== RETURN_ACTION_PERMISSIONS.orders));
    expect(actions({}, without)).toEqual([]);
  });
});

describe("số lần, số đợt và payload", () => {
  it("lần kế tiếp theo phiếu đang hiển thị", () => {
    expect(nextAttemptNo({})).toBe(1);
    expect(nextAttemptNo({ lastRefundAttemptNo: 2 })).toBe(3);
    expect(nextReceiptRevision({ lastReceiptRevision: null })).toBe(1);
    expect(nextReceiptRevision({ lastReceiptRevision: 4 })).toBe(5);
  });

  it("số còn lại không âm và không dính sai số số thực", () => {
    expect(remainingRefund(refundable)).toBe(70000);
    expect(remainingRefund({ refundProposedAmount: 0.3, refundedAmount: 0.1 })).toBe(0.2);
    expect(remainingRefund({ refundProposedAmount: 1, refundedAmount: 2 })).toBe(0);
  });

  it("hoàn tay: gửi attemptNo, số tiền, chứng từ đã cắt trắng", () => {
    expect(buildManualRefund(refundable, "70000", "  UNC-1  ")).toEqual({
      ok: true,
      body: { attemptNo: 3, soTien: 70000, evidenceReference: "UNC-1" },
    });
  });

  it.each([
    [null, "UNC", "amountRequired"],
    ["0", "UNC", "amountRequired"],
    ["-1", "UNC", "amountRequired"],
    ["70001", "UNC", "amountTooHigh"],
    ["1", "   ", "evidenceRequired"],
    ["1", "x".repeat(129), "evidenceLong"],
  ])("hoàn tay số %s chứng từ %j → %s", (amount, evidence, problem) => {
    expect(buildManualRefund(refundable, amount, evidence)).toEqual({ ok: false, problem });
  });

  it("chứng từ đúng 128 ký tự được nhận", () => {
    expect(buildManualRefund(refundable, "1", "x".repeat(128)).ok).toBe(true);
  });

  it("hoàn qua cổng: chỉ attemptNo và số tiền, chặn vượt số còn lại", () => {
    expect(buildGatewayRefund(refundable, "5000")).toEqual({ ok: true, body: { attemptNo: 3, soTien: 5000 } });
    expect(buildGatewayRefund(refundable, "70001")).toEqual({ ok: false, problem: "amountTooHigh" });
    expect(buildGatewayRefund(refundable, null)).toEqual({ ok: false, problem: "amountRequired" });
  });

  it("lý do từ chối/huỷ 3–512, lý do chốt 1–512", () => {
    expect(buildReasonInput("  ab ")).toEqual({ ok: false, problem: "reasonShort" });
    expect(buildReasonInput(" abc ")).toEqual({ ok: true, body: { lyDo: "abc" } });
    expect(buildReasonInput("x".repeat(513))).toEqual({ ok: false, problem: "reasonLong" });
    expect(buildSettleInput("   ")).toEqual({ ok: false, problem: "reasonRequired" });
    expect(buildSettleInput("a")).toEqual({ ok: true, body: { lyDo: "a" } });
    expect(buildSettleInput("x".repeat(512)).ok).toBe(true);
    expect(buildSettleInput("x".repeat(513))).toEqual({ ok: false, problem: "reasonLong" });
  });
});

describe("nhận hàng", () => {
  const phieu: OrderReturnDto = {
    lastReceiptRevision: 1,
    lines: [
      { id: "da", sku: "A", quantity: 5, receivedQuantity: 2, disposition: "Damaged" },
      { id: "chua", sku: "B", quantity: 4, receivedQuantity: 0, disposition: "Unset" },
    ],
  };
  const drafts = (a: string, b: string, dispositionB = "Unset") => {
    const [da, chua] = receiptDrafts(phieu.lines);
    return [
      { ...da, count: a },
      { ...chua, count: b, disposition: dispositionB },
    ];
  };

  it("mặc định = số đã nhận, không phải số trả; dòng đã nhận khoá cách xử lý", () => {
    expect(receiptDrafts(phieu.lines).map((d) => [d.count, d.disposition, d.locked])).toEqual([
      ["2", "Damaged", "Damaged"],
      ["0", "Unset", null],
    ]);
    expect(buildReceiptInput(phieu, receiptDrafts(phieu.lines))).toEqual({ ok: false, problem: "receiptNothing" });
  });

  it("gửi số luỹ kế + đợt kế tiếp; dòng chưa về gửi 0 + Unset", () => {
    expect(buildReceiptInput(phieu, drafts("3", "0", "Restock"))).toEqual({
      ok: true,
      body: {
        receiptRevision: 2,
        lines: [
          { returnLineId: "da", receivedQuantity: 3, disposition: "Damaged" },
          { returnLineId: "chua", receivedQuantity: 0, disposition: "Unset" },
        ],
      },
    });
  });

  it("cách xử lý đã khoá không đổi được qua form", () => {
    const [da, chua] = drafts("3", "0");
    const built = buildReceiptInput(phieu, [{ ...da, disposition: "Restock" }, chua]);
    expect(built.ok && built.body.lines[0].disposition).toBe("Damaged");
  });

  it.each([
    ["1", "0", "Unset", "receiptRange"],
    ["6", "0", "Unset", "receiptRange"],
    ["2.5", "0", "Unset", "receiptRange"],
    ["", "1", "Restock", "receiptRange"],
    ["2", "1", "Unset", "dispositionRequired"],
  ])("số %j/%j cách xử lý %s → %s", (a, b, disposition, problem) => {
    expect(buildReceiptInput(phieu, drafts(a, b, disposition))).toEqual({ ok: false, problem });
  });
});

describe("gửi thao tác", () => {
  const reply = (status: number, body: unknown, headers: Record<string, string> = {}) =>
    vitest.fn(async () => new Response(JSON.stringify(body), { status, headers }));

  it("gọi đúng route qua BFF, đúng một lần", async () => {
    const send = reply(200, {});
    await expect(postReturnAction("r1", "refundGateway", { attemptNo: 3 }, send)).resolves.toEqual({ ok: true });
    expect(send).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledWith("/api/proxy/v1/order-returns/r1/refund", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: '{"attemptNo":3}',
    });
    expect(RETURN_ACTION_PATHS).toMatchObject({
      receive: "receipt",
      refundManual: "refund/manual",
      settle: "refund/settle",
    });
  });

  it.each([202, 409, 500, 502])("HTTP %i không được coi là xong và không gửi lại", async (status) => {
    const send = reply(status, {}, { "X-Correlation-Id": "abc-1" });
    const result = await postReturnAction("r1", "refundGateway", {}, send);
    expect(result).toMatchObject({ ok: false, correlationId: "abc-1" });
    expect(send).toHaveBeenCalledTimes(1);
  });

  it("mất mạng ⇒ chưa rõ kết quả, tải lại, không gửi lại", async () => {
    const send = vitest.fn(async () => Promise.reject(new TypeError("fetch failed")));
    const result = await postReturnAction("r1", "refundGateway", {}, send);
    expect(result.ok).toBe(false);
    expect(send).toHaveBeenCalledTimes(1);
    expect(describeReturnFailure(!result.ok && result.error, "refundGateway")).toMatchObject({ key: "unknownOutcome", reload: true });
  });
});

describe("lỗi → thông điệp", () => {
  const failure = (status: number, code: string | null = null) =>
    describeReturnFailure({ status, code, message: "m" }, "receive");

  it.each([
    [409, "eCommerce:Return:0001", "state"],
    [409, "eCommerce:Return:0002", "conflict"],
    [409, "eCommerce:Return:0006", "state"],
    [409, "eCommerce:Return:0007", "overRefund"],
    [409, "eCommerce:Return:0008", "noTransaction"],
    [502, "eCommerce:Return:0009", "unknownRefund"],
    [400, "eCommerce:Return:0010", "attemptsExhausted"],
    [409, "eCommerce:Return:0011", "goodsNotReady"],
    [409, "eCommerce:Return:0012", "moneyNotSettled"],
    [409, "eCommerce:Return:0015", "gatewayDisabled"],
    [409, "eCommerce:Return:0016", "gatewayRefused"],
    [409, "eCommerce:Payment:0011", "paymentUnresolved"],
    [409, "eCommerce:Payment:0012", "multiplePayments"],
    [403, "eCommerce:Order:0001", "orderState"],
    [403, "eCommerce:Order:0006", "orderState"],
    [403, "eCommerce:Order:0010", "orderState"],
    [409, "eCommerce:Sales:0010", "rejected"],
    [409, "eCommerce:Lock:0001", "busy"],
    [403, "eCommerce:Khac:0001", "rejected"],
    [404, null, "notFound"],
    [403, null, "denied"],
    [500, null, "unknownOutcome"],
    [502, null, "unknownOutcome"],
  ])("%i %s → %s, tải lại phiếu", (status, code, key) => {
    expect(failure(status, code)).toMatchObject({ key, reload: true });
  });

  it("chưa rõ kết quả không tô như thất bại", () => {
    expect(failure(502, "eCommerce:Return:0009").tone).toBe("warning");
    expect(failure(502).tone).toBe("warning");
    expect(failure(409, "eCommerce:Return:0016").tone).toBe("danger");
  });

  it("giữ form khi lỗi trường, thiếu chứng từ hoặc hết phiên", () => {
    expect(failure(400)).toMatchObject({ key: "invalid", reload: false, detail: "m" });
    expect(failure(400, "eCommerce:Return:0013")).toMatchObject({ key: "evidenceRequired", reload: false });
    expect(failure(401, "auth.unauthorized")).toMatchObject({ key: "signedOut", reload: false });
  });

  it("mọi khoá lỗi có câu ở cả hai ngôn ngữ; câu chưa rõ kết quả không nói thất bại", () => {
    for (const messages of [vi, en]) {
      const errors = messages.common.orderReturns.actions.errors;
      expect(Object.keys(errors).sort()).toEqual([...RETURN_ERROR_KEYS].sort());
    }
    expect(vi.common.orderReturns.actions.errors.unknownRefund).not.toMatch(/thất bại/i);
    expect(en.common.orderReturns.actions.errors.unknownRefund).not.toMatch(/fail/i);
  });
});

/** `SAL-006` §10, TC-60: thân lỗi đúng hình dạng Host trả — `message` là câu chung của ABP, lý do ở `data.lyDo`. */
describe("thân lỗi thật của Host (TC-60)", () => {
  const GENERIC = "An internal error occurred during your request!";

  const sendFailing = async (action: ReturnActionId, code: string) => {
    const body = {
      error: { code, message: GENERIC, details: null, data: { lyDo: "Kho đã NGỪNG dùng." }, validationErrors: null },
    };
    const send = async () => new Response(JSON.stringify(body), { status: 403 });
    const result = await postReturnAction("r1", action, undefined, send);
    return describeReturnFailure(!result.ok && result.error, action);
  };

  it.each<[ReturnActionId, string, string]>([
    ["approve", "eCommerce:Inventory:0002", "warehouseApprove"],
    ["receive", "eCommerce:Inventory:0002", "warehouseReceive"],
    ["approve", "eCommerce:Order:0002", "orderChanged"],
    ["receive", "eCommerce:Order:0002", "orderChanged"],
    ["receive", "eCommerce:Money:0001", "rejected"],
    ["settle", "eCommerce:Sales:0010", "rejected"],
  ])("%s gặp %s → %s, chỉ câu của màn + mã", async (action, code, key) => {
    await expect(sendFailing(action, code)).resolves.toMatchObject({ key, code, detail: null, tone: "danger" });
  });

  it("kho ngừng khi duyệt khuyên huỷ, không khuyên từ chối; khi nhận hàng báo quản lý kho", () => {
    const viErrors = vi.common.orderReturns.actions.errors;
    const enErrors = en.common.orderReturns.actions.errors;
    expect(viErrors.warehouseApprove).toMatch(/huỷ phiếu/i);
    expect(viErrors.warehouseApprove).not.toMatch(/từ chối/i);
    expect(enErrors.warehouseApprove).toMatch(/cancel/i);
    expect(enErrors.warehouseApprove).not.toMatch(/reject/i);
    expect(viErrors.warehouseReceive).toMatch(/quản lý kho/i);
    expect(enErrors.warehouseReceive).toMatch(/warehouse manager/i);
  });
});
