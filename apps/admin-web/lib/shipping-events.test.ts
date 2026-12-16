import { describe, expect, it } from "vitest";
import en from "../messages/en.json";
import vi from "../messages/vi.json";
import {
  khoaNguonTrangThai,
  khoaSuKien,
  mocSuKien,
  sapXepSuKienMoiNhatTruoc,
  toneSuKien,
  type KhoaNguonTrangThai,
  type KhoaSuKien,
} from "./shipping-events";

describe("khoaNguonTrangThai (D-537 (i))", () => {
  it("map đủ 5 giá trị ShipmentStatusSource", () => {
    expect([0, 1, 2, 3, 4].map(khoaNguonTrangThai)).toEqual(["webhook", "reconciliation", "manual", "pull", "command"]);
  });
  it("giá trị lạ/thiếu ⇒ unknown, không ném lỗi", () => {
    expect(khoaNguonTrangThai(99)).toBe("unknown");
    expect(khoaNguonTrangThai(-1)).toBe("unknown");
    expect(khoaNguonTrangThai(undefined)).toBe("unknown");
    expect(khoaNguonTrangThai(null)).toBe("unknown");
  });
});

describe("khoaSuKien + toneSuKien (D-537 (ii))", () => {
  it("map đủ 7 giá trị ShipmentEventStatus", () => {
    expect([0, 1, 2, 3, 4, 5, 6].map(khoaSuKien)).toEqual([
      "received",
      "applied",
      "duplicate",
      "ignoredStale",
      "rejected",
      "unmatched",
      "pendingConfirmation",
    ]);
    expect(khoaSuKien(42)).toBe("unknown");
    expect(khoaSuKien(undefined)).toBe("unknown");
  });
  it("PendingConfirmation và IgnoredStale KHÁC màu; Rejected là lỗi", () => {
    expect(toneSuKien("pendingConfirmation")).toBe("warning");
    expect(toneSuKien("ignoredStale")).toBe("info");
    expect(toneSuKien("pendingConfirmation")).not.toBe(toneSuKien("ignoredStale"));
    expect(toneSuKien("rejected")).toBe("danger");
    expect(toneSuKien("applied")).toBe("success");
    expect(toneSuKien("unknown")).toBe("info");
  });
});

describe("sapXepSuKienMoiNhatTruoc", () => {
  it("mới nhất trước, ưu tiên giờ hãng, mốc hỏng xuống cuối, không đổi mảng gốc", () => {
    const goc = [
      { id: "a", providerOccurredAtUtc: "2026-12-01T01:00:00Z", receivedAtUtc: "2026-12-01T01:05:00Z" },
      { id: "b", providerOccurredAtUtc: null, receivedAtUtc: "2026-12-03T00:00:00Z" },
      { id: "c", providerOccurredAtUtc: "khong-phai-ngay", receivedAtUtc: "" },
      { id: "d", providerOccurredAtUtc: "2026-12-02T00:00:00Z", receivedAtUtc: "2026-12-02T00:01:00Z" },
    ];
    const copy = [...goc];
    expect(sapXepSuKienMoiNhatTruoc(goc).map((x) => x.id)).toEqual(["b", "d", "a", "c"]);
    expect(goc).toEqual(copy);
    expect(mocSuKien(goc[1]!)).toBe("2026-12-03T00:00:00Z");
  });
});

describe("khoá i18n shipping.source / shipping.events có đủ ở vi + en", () => {
  const nguon: KhoaNguonTrangThai[] = ["webhook", "reconciliation", "manual", "pull", "command", "unknown"];
  const suKien: KhoaSuKien[] = [
    "received",
    "applied",
    "duplicate",
    "ignoredStale",
    "rejected",
    "unmatched",
    "pendingConfirmation",
    "unknown",
  ];
  describe.each([
    ["vi", vi.common.shipping],
    ["en", en.common.shipping],
  ])("%s", (_l, s) => {
    it.each(nguon)("source.%s", (k) => {
      expect(s.source[k]).toBeTruthy();
    });
    it.each(suKien)("events.kind.%s", (k) => {
      expect(s.events.kind[k]).toBeTruthy();
    });
  });
});
