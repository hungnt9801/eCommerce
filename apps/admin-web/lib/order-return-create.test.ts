import { describe, expect, it, vi } from "vitest";

import enMessages from "../messages/en.json";
import viMessages from "../messages/vi.json";
import type { OrderDetailDto, OrderLineItemDto } from "./order";
import {
  CREATE_ERROR_KEYS,
  buildCreateReturn,
  canRequestReturn,
  canViewReturns,
  describeCreateFailure,
  liveReturns,
  openCreateForm,
  postCreateReturn,
  returnCreateBlock,
  warehouseChoices,
  type CreateForm,
  type CreateReturnInput,
} from "./order-return-create";

const lines: OrderLineItemDto[] = [
  { id: "l1", sku: "A", quantity: 3, returnedQuantity: 1 },
  { id: "l2", sku: "B", quantity: 2, returnedQuantity: 2 },
];

const delivered: OrderDetailDto = { id: "o1", fulfillmentStatus: 5, returnStatus: 0, isCancelled: false, lines };
const warehouses = [
  { id: "w1", label: "Kho 1" },
  { id: "w2", label: "Kho 2" },
];

const filled = (form: CreateForm, quantity = "2"): CreateForm => ({
  ...form,
  reasonCode: "HANG_LOI",
  lines: form.lines.map((line) => ({ ...line, quantity })),
});

const open = (key: () => string = () => "key-1") => openCreateForm(lines, warehouses, "w2", key);

describe("điều kiện hiện khối và nút", () => {
  it("chỉ hiện nút khi đơn đã giao, trục trả còn mở và còn hàng trả được", () => {
    expect(returnCreateBlock(delivered)).toBeNull();
    expect(returnCreateBlock({ ...delivered, isCancelled: true })).toBe("cancelled");
    expect(returnCreateBlock({ ...delivered, fulfillmentStatus: 4 })).toBe("notDelivered");
    expect(returnCreateBlock({ ...delivered, returnStatus: 1 })).toBe("existing");
    expect(returnCreateBlock({ ...delivered, returnStatus: 6 })).toBe("existing");
    expect(returnCreateBlock({ ...delivered, returnStatus: 3 })).toBe("rejected");
    expect(returnCreateBlock({ ...delivered, lines: [lines[1]!] })).toBe("nothingLeft");
  });

  it("quyền xem và quyền tạo đều cần thêm eCommerce.Orders", () => {
    const view = "eCommerce.Orders.Return.View";
    const request = "eCommerce.Orders.Return.Request";
    expect(canViewReturns(new Set([view]))).toBe(false);
    expect(canViewReturns(new Set(["eCommerce.Orders", view]))).toBe(true);
    expect(canRequestReturn(new Set([request]))).toBe(false);
    expect(canRequestReturn(new Set(["eCommerce.Orders", view]))).toBe(false);
    expect(canRequestReturn(new Set(["eCommerce.Orders", request]))).toBe(true);
  });

  it("phiếu bị từ chối hoặc huỷ không tính là còn hiệu lực", () => {
    expect(liveReturns([{ status: "Rejected" }, { status: "Cancelled" }, { status: "Closed" }])).toEqual([
      { status: "Closed" },
    ]);
  });
});

describe("form và payload", () => {
  it("khoá chống trùng sinh một lần khi mở form, giữ qua mọi lần dựng payload", () => {
    const newKey = vi.fn(() => "key-1");
    const form = open(newKey);

    const first = buildCreateReturn("o1", filled(form, "1"));
    const again = buildCreateReturn("o1", { ...filled(form, "2"), reasonText: "đổi ghi chú" });

    expect(newKey).toHaveBeenCalledTimes(1);
    expect(first.ok && first.body.idempotencyKey).toBe("key-1");
    expect(again.ok && again.body.idempotencyKey).toBe("key-1");
  });

  it("chỉ đưa dòng còn trả được; kho mặc định là kho của đơn", () => {
    const form = open();
    expect(form.warehouseId).toBe("w2");
    expect(form.lines).toEqual([
      { orderLineId: "l1", sku: "A", purchased: 3, returned: 1, returnable: 2, quantity: "0" },
    ]);
    expect(openCreateForm(lines, warehouses, null, () => "k").warehouseId).toBe("");
  });

  it("dựng đúng payload, bỏ ghi chú rỗng", () => {
    expect(buildCreateReturn("o1", { ...filled(open()), reasonText: "  " })).toEqual({
      ok: true,
      body: {
        orderId: "o1",
        warehouseId: "w2",
        reasonCode: "HANG_LOI",
        reasonText: null,
        idempotencyKey: "key-1",
        lines: [{ orderLineId: "l1", quantity: 2 }],
      },
    });
  });

  it.each([
    ["3", "quantityTooHigh"],
    ["1.5", "quantityInvalid"],
    ["-1", "quantityInvalid"],
    ["0", "nothingSelected"],
    ["", "nothingSelected"],
  ])("số lượng %j ⇒ %s", (quantity, problem) => {
    expect(buildCreateReturn("o1", filled(open(), quantity))).toEqual({ ok: false, problem });
  });

  it("bắt buộc kho và mã lý do, ghi chú tối đa 512", () => {
    const form = filled(open());
    expect(buildCreateReturn("o1", { ...form, warehouseId: "" })).toEqual({ ok: false, problem: "warehouseRequired" });
    expect(buildCreateReturn("o1", { ...form, reasonCode: "" })).toEqual({ ok: false, problem: "reasonRequired" });
    expect(buildCreateReturn("o1", { ...form, reasonText: "x".repeat(513) })).toEqual({
      ok: false,
      problem: "reasonTextLong",
    });
  });
});

describe("lý do KHAC (D-678)", () => {
  it.each(["", "   "])("mô tả %j ⇒ chặn gửi", (reasonText) => {
    const form = { ...filled(open()), reasonCode: "KHAC", reasonText };
    expect(buildCreateReturn("o1", form)).toEqual({ ok: false, problem: "reasonTextRequired" });
  });

  it("có mô tả thì gửi, mã khác không đòi mô tả", () => {
    const other = buildCreateReturn("o1", { ...filled(open()), reasonCode: "KHAC", reasonText: " móp hộp " });
    expect(other.ok && other.body).toMatchObject({ reasonCode: "KHAC", reasonText: "móp hộp" });
    expect(buildCreateReturn("o1", filled(open())).ok).toBe(true);
  });
});

describe("chọn kho (D-679)", () => {
  const all = [
    { id: "w1", code: "K1", name: "Kho 1", isActive: true },
    { id: "w2", code: "K2", name: "Kho 2", isActive: false },
  ];

  it("đọc hỏng ⇒ chỉ còn kho của đơn; đơn chưa gán kho thì báo không đọc được", () => {
    expect(warehouseChoices(null, "abcdef1234")).toEqual({
      options: [{ id: "abcdef1234", label: "abcdef12" }],
      missing: null,
    });
    expect(warehouseChoices(null, null)).toEqual({ options: [], missing: "unreadable" });
  });

  it("đọc được mà không có kho hoạt động ⇒ không rơi về kho của đơn", () => {
    expect(warehouseChoices([], "w2")).toEqual({ options: [], missing: "noActive" });
    expect(warehouseChoices([all[1]!], "w2")).toEqual({ options: [], missing: "noActive" });
  });

  it("có kho ⇒ chỉ kho đang hoạt động", () => {
    expect(warehouseChoices(all, "w2")).toEqual({ options: [{ id: "w1", label: "K1 · Kho 1" }], missing: null });
  });
});

describe("gửi và đọc kết quả", () => {
  const body: CreateReturnInput = { orderId: "o1", reasonCode: "HANG_LOI", idempotencyKey: "key-1", lines: [] };
  const reply = (status: number, payload: unknown) =>
    vi.fn(async () => new Response(JSON.stringify(payload), { status })) as unknown as typeof fetch;

  it("200 đọc alreadyExists để không báo tạo mới", async () => {
    const send = reply(200, { id: "r1", returnNumber: "TH1", alreadyExists: true });

    await expect(postCreateReturn(body, send)).resolves.toEqual({
      ok: true,
      id: "r1",
      returnNumber: "TH1",
      alreadyExists: true,
    });
    expect(send).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledWith("/api/proxy/v1/order-returns", expect.objectContaining({ method: "POST" }));
  });

  it("lỗi mạng ⇒ chưa rõ kết quả, giữ form, không tự gửi lại", async () => {
    const send = vi.fn(async () => {
      throw new TypeError("network");
    }) as unknown as typeof fetch;

    const result = await postCreateReturn(body, send);

    expect(send).toHaveBeenCalledTimes(1);
    expect(result.ok).toBe(false);
    expect(!result.ok && describeCreateFailure(result.error)).toMatchObject({ key: "unknownOutcome", close: false });
  });

  it("200 không có phiếu ⇒ chưa rõ kết quả", async () => {
    const result = await postCreateReturn(body, reply(200, {}));
    expect(!result.ok && describeCreateFailure(result.error).key).toBe("unknownOutcome");
  });

  it.each([
    [409, "eCommerce:Messaging:0001", "keyReused", true],
    [403, "eCommerce:Order:0001", "orderState", true],
    [403, "eCommerce:Order:0006", "orderState", true],
    [403, "eCommerce:Order:0010", "orderState", true],
    [409, "eCommerce:Return:0005", "window", false],
    [400, "eCommerce:Sales:0011", "overQuantity", false],
    [409, "eCommerce:Sales:0010", "rejected", false],
    [400, null, "invalid", false],
    [403, null, "denied", false],
    [401, null, "signedOut", false],
    [500, null, "unknownOutcome", false],
  ])("HTTP %i mã %s ⇒ %s", (status, code, key, close) => {
    expect(describeCreateFailure({ status, code, message: "m" })).toMatchObject({ key, close });
  });
});

/** `SAL-006` §10, TC-60: thân lỗi đúng hình dạng Host trả — `message` là câu chung của ABP, lý do ở `data.lyDo`. */
describe("thân lỗi thật của Host (TC-60)", () => {
  const GENERIC = "An internal error occurred during your request!";
  const body: CreateReturnInput = { orderId: "o1", reasonCode: "HANG_LOI", idempotencyKey: "key-1", lines: [] };

  it.each([
    ["eCommerce:Inventory:0002", "warehouseUnavailable"],
    ["eCommerce:Order:0002", "orderChanged"],
    ["eCommerce:Sales:0010", "rejected"],
    ["eCommerce:Money:0001", "rejected"],
  ])("%s → %s, giữ form, chỉ câu của màn + mã", async (code, key) => {
    const payload = {
      error: { code, message: GENERIC, details: null, data: { lyDo: "Kho đã NGỪNG dùng." }, validationErrors: null },
    };
    const send = async () => new Response(JSON.stringify(payload), { status: 403 });

    const result = await postCreateReturn(body, send);

    expect(!result.ok && describeCreateFailure(result.error)).toMatchObject({ key, code, detail: null, close: false });
  });

  it("mọi khoá lỗi có câu ở cả hai ngôn ngữ; kho ngừng khi tạo gợi ý chọn kho khác", () => {
    for (const messages of [viMessages, enMessages]) {
      expect(Object.keys(messages.common.orderReturns.create.errors).sort()).toEqual([...CREATE_ERROR_KEYS].sort());
    }
    expect(viMessages.common.orderReturns.create.errors.warehouseUnavailable).toMatch(/chọn kho khác/i);
    expect(enMessages.common.orderReturns.create.errors.warehouseUnavailable).toMatch(/choose another warehouse/i);
  });
});
