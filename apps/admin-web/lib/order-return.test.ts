import { describe, expect, it } from "vitest";
import en from "../messages/en.json";
import vi from "../messages/vi.json";
import {
  ACTOR_TYPES,
  DISPOSITIONS,
  HISTORY_AXIS,
  REFUND_ATTEMPT_STATUSES,
  REFUND_METHODS,
  RETURN_AXES,
  RETURN_AXIS_VALUES,
  RETURN_REASONS,
  appliedReturnFilters,
  collectionState,
  enumLabel,
  isLegacyAmount,
  isMissingProviderRefundId,
  isPartiallyRefunded,
  readReturnError,
  readReturnFilter,
  returnApiQuery,
  returnMoney,
  returnOrderLabel,
  returnReasonText,
  returnTone,
  returnUrlParams,
  returnWarehouseName,
} from "./order-return";

describe("bộ lọc phiếu trả", () => {
  it("gửi đúng tên tham số, đổi ngày theo giờ Việt Nam", () => {
    const filter = readReturnFilter({
      status: "Approved",
      goodsStatus: "Received",
      refundStatus: "Unknown",
      from: "2026-12-01",
      to: "2026-12-02",
      page: "3",
    });

    expect(Object.fromEntries(new URLSearchParams(returnApiQuery(filter)))).toEqual({
      Page: "3",
      PageSize: "20",
      Status: "Approved",
      GoodsStatus: "Received",
      RefundStatus: "Unknown",
      FromUtc: "2026-11-30T17:00:00.000Z",
      ToUtc: "2026-12-02T16:59:59.999Z",
    });
  });

  it("giữ giá trị trạng thái lạ để server từ chối, bỏ ngày sai dạng và trang sai", () => {
    const filter = readReturnFilter({ status: "xyz", from: "hôm qua", page: "-2", orderId: ["a", "b"] });

    expect(filter.page).toBe(1);
    expect(appliedReturnFilters(filter)).toEqual([{ key: "status", value: "xyz" }]);
    expect(returnUrlParams(filter)).toEqual({ status: "xyz" });
    expect(returnApiQuery(filter)).toBe("Page=1&PageSize=20&Status=xyz");
  });
});

describe("đọc lỗi phiếu trả", () => {
  it.each([
    [{ status: 409, code: "eCommerce:Return:0002", message: "m" }, "business"],
    [{ status: 403, code: "eCommerce:Order:0010", message: "m" }, "business"],
    [{ status: 404, code: null, message: "m" }, "notFound"],
    [{ status: 400, code: null, message: "m" }, "invalid"],
    [{ status: 403, code: null, message: "m" }, "denied"],
    [{ status: 403, code: "Volo.Authorization:010001", message: "m" }, "denied"],
    [{ status: 502, code: null, message: "m" }, "system"],
    [new TypeError("fetch failed"), "system"],
  ])("%o → %s", (error, kind) => {
    expect(readReturnError(error).kind).toBe(kind);
  });

  it("lỗi mạng không lộ thông điệp nội bộ", () => {
    expect(readReturnError(new TypeError("fetch failed")).message).toBeNull();
  });
});

describe("quy tắc hiển thị", () => {
  it("phiếu cũ sai tiền khi có dòng thiếu thuế; thuế 0 thì không", () => {
    expect(isLegacyAmount({ lines: [{ taxAmount: 0 }, { taxAmount: null }] })).toBe(true);
    expect(isLegacyAmount({ lines: [{ taxAmount: 0 }] })).toBe(false);
  });

  it("chỉ lần qua cổng đã thành công mới báo thiếu mã hoàn", () => {
    expect(isMissingProviderRefundId({ method: "Original", status: "Succeeded", providerRefundId: null })).toBe(true);
    expect(isMissingProviderRefundId({ method: "Original", status: "Failed" })).toBe(false);
    expect(isMissingProviderRefundId({ method: "Manual", status: "Succeeded" })).toBe(false);
  });

  it("đã hoàn một phần", () => {
    expect(isPartiallyRefunded({ refundedAmount: 1, refundProposedAmount: 2 })).toBe(true);
    expect(isPartiallyRefunded({ refundedAmount: 2, refundProposedAmount: 2 })).toBe(false);
    expect(isPartiallyRefunded({ refundedAmount: 0, refundProposedAmount: 2 })).toBe(false);
  });

  it("định dạng tiền theo tiền tệ của phiếu", () => {
    expect(returnMoney(150000, "VND")).toBe("150.000");
    expect(returnMoney(1.5, "USD")).toBe("1,5 USD");
    expect(returnMoney(null, "VND")).toBe("—");
  });

  it("chưa rõ kết quả không tô như thất bại; giá trị lạ hiện nguyên văn", () => {
    expect(returnTone("Unknown")).toBe("warning");
    expect(returnTone("Failed")).toBe("danger");
    expect(enumLabel((key) => `t:${key}`, "status", ["A"], "A")).toBe("t:status.A");
    expect(enumLabel((key) => `t:${key}`, "status", ["A"], "B")).toBe("B");
    expect(enumLabel((key) => key, "status", ["A"], null)).toBe("—");
  });
});

describe("lý do trả (D-678)", () => {
  const t = (key: string) => `dich:${key}`;

  it("mã trong danh mục hiện nhãn, mã lạ hiện nguyên mã", () => {
    expect(RETURN_REASONS.map(({ code }) => code)).toEqual([
      "HANG_LOI",
      "GIAO_SAI",
      "KHONG_DUNG_MO_TA",
      "DOI_Y",
      "KHAC",
    ]);
    expect(returnReasonText(t, "GIAO_SAI")).toBe("dich:create.reasons.wrongItem");
    expect(returnReasonText(t, "SHOPEE_NOT_RECEIVED")).toBe("SHOPEE_NOT_RECEIVED");
  });
});

describe("dữ liệu đọc kèm (D-680)", () => {
  it.each([
    [2, "collected"],
    [3, "collected"],
    [4, "collected"],
    [0, "notCollected"],
    [1, "notCollected"],
    [5, "notCollected"],
  ] as const)("paymentStatus %i ⇒ %s", (paymentStatus, state) => {
    expect(collectionState({ paymentStatus })).toBe(state);
  });

  it("đọc đơn hỏng hoặc thiếu trạng thái ⇒ không đọc được, khác chưa thu", () => {
    expect(collectionState(null)).toBe("unreadable");
    expect(collectionState({})).toBe("unreadable");
  });

  it("số đơn; thiếu thì 8 ký tự đầu của id", () => {
    expect(returnOrderLabel({ orderNumber: "DH001", orderId: "abcdef1234" })).toBe("DH001");
    expect(returnOrderLabel({ orderNumber: null, orderId: "abcdef1234" })).toBe("abcdef12");
    expect(returnOrderLabel({})).toBeNull();
  });

  it("tên kho; không đọc được danh sách thì 8 ký tự đầu", () => {
    const all = [{ id: "abcdef1234", code: "K1", name: "Kho 1", isActive: false }];
    expect(returnWarehouseName(all, "abcdef1234")).toBe("K1 · Kho 1");
    expect(returnWarehouseName([], "abcdef1234")).toBe("abcdef12");
  });
});

describe.each([
  ["vi", vi.common.orderReturns],
  ["en", en.common.orderReturns],
  ["en", en.common.orderReturns],
])("nhãn phiếu trả đủ trong %s.json", (_locale, messages) => {
  const groups: Array<[string, readonly string[]]> = [
    ...RETURN_AXES.map((axis): [string, readonly string[]] => [axis, RETURN_AXIS_VALUES[axis]]),
    ["attemptStatus", REFUND_ATTEMPT_STATUSES],
    ["method", REFUND_METHODS],
    ["disposition", DISPOSITIONS],
    ["actor", ACTOR_TYPES],
    ["axis", Object.values(HISTORY_AXIS)],
  ];

  it.each(groups)("%s", (group, values) => {
    const dictionary = (messages as unknown as Record<string, Record<string, string>>)[group] ?? {};

    expect(values.filter((value) => !dictionary[value])).toEqual([]);
  });
});
