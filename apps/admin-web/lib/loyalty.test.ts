/**
 * Test màn Điểm thưởng (`LOY-001` / `W31-3` lượt 1): hàm thuần + render SSR bằng `messages/vi.json` thật
 * (thiếu khoá i18n ⇒ đỏ) + đối chiếu `vi` = `en` cho mọi khoá mới.
 */
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it, vi } from "vitest";

import enMessages from "../messages/en.json";
import viMessages from "../messages/vi.json";
import {
  LOYALTY_TABS,
  QUYEN,
  chuanHoaTab,
  coLech,
  dinhDangDiemCoDau,
  dinhDangSoDiem,
  hienSapHetHan,
  hrefThamChieu,
  huongBienDong,
  khoaEntryType,
  khoaLoi,
  khoaTrangThaiTaiKhoan,
  laChuaCoTaiKhoan,
  laGuid,
  phanLoaiLoi,
  tabHienThi,
  toPage,
  type LoyaltyBalanceDto,
  type LoyaltyLedgerEntryDto,
  type LoyaltyReconciliationDto,
} from "./loyalty";
import { LoyaltyAccountCard } from "../components/loyalty/LoyaltyAccountCard";
import { LoyaltyLedgerTable } from "../components/loyalty/LoyaltyLedgerTable";
import { LoyaltyReconciliation } from "../components/loyalty/LoyaltyReconciliation";

(globalThis as { React?: unknown }).React = ReactRuntime;
vi.setConfig({ testTimeout: 90_000 });

function tra(messages: unknown, path: string): unknown {
  return path.split(".").reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], messages);
}

function dich(ns: string) {
  return (key: string, vars?: Record<string, unknown>) => {
    const value = tra(viMessages, `${ns}.${key}`);
    if (typeof value !== "string") throw new Error(`Thiếu khoá i18n: ${ns}.${key}`);
    return value.replace(/\{(\w+)\}/g, (_, name: string) => String(vars?.[name] ?? `{${name}}`));
  };
}

vi.mock("next-intl", () => ({ useTranslations: (ns: string) => dich(ns), useLocale: () => "vi" }));
vi.mock("next-intl/server", () => ({ getTranslations: async (ns: string) => dich(ns) }));
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push() {}, refresh() {}, replace() {} }),
  usePathname: () => "/",
  useSearchParams: () => new URLSearchParams(),
}));
vi.mock("next/link", async () => {
  const react = await import("react");
  return {
    default: ({ href, children }: { href: string; children?: unknown }) =>
      react.createElement("a", { href }, children as never),
  };
});

const khongPhaiLoi = "eCommerce:Loyalty:0004";

describe("định dạng điểm (vi-VN)", () => {
  it("số điểm không dấu: nhóm nghìn '.' và tối đa 2 số lẻ ',' (không làm tròn khác Floor2)", () => {
    expect(dinhDangSoDiem(1234.5)).toBe("1.234,5");
    expect(dinhDangSoDiem(0)).toBe("0");
    expect(dinhDangSoDiem(12.34)).toBe("12,34");
    expect(dinhDangSoDiem(null)).toBe("—");
    expect(dinhDangSoDiem(undefined)).toBe("—");
    expect(dinhDangSoDiem(Number.NaN)).toBe("—");
    expect(dinhDangSoDiem(-0)).toBe("0");
  });

  it("dấu +/− rõ ràng cho amountDelta; 0 không dấu", () => {
    expect(dinhDangDiemCoDau(150)).toBe("+150");
    expect(dinhDangDiemCoDau(-20.5)).toBe("−20,5");
    expect(dinhDangDiemCoDau(0)).toBe("0");
    expect(dinhDangDiemCoDau(null)).toBe("—");
  });

  it("hướng biến động", () => {
    expect(huongBienDong(5)).toBe("tang");
    expect(huongBienDong(-5)).toBe("giam");
    expect(huongBienDong(0)).toBe("khong");
    expect(huongBienDong(null)).toBe("khong");
  });
});

describe("nhãn + khoá", () => {
  it("entryType/trạng thái tài khoản: chỉ nhận tên enum đã biết", () => {
    expect(khoaEntryType("Earn")).toBe("Earn");
    expect(khoaEntryType("Adjust")).toBe("Adjust");
    expect(khoaEntryType("Lạ")).toBeNull();
    expect(khoaEntryType(null)).toBeNull();
    expect(khoaTrangThaiTaiKhoan("Suspended")).toBe("Suspended");
    expect(khoaTrangThaiTaiKhoan("x")).toBeNull();
  });

  it("mã lỗi → khoá i18n; Customers:0018 coi như Loyalty:0001 (D-501)", () => {
    expect(khoaLoi("eCommerce:Loyalty:0001")).toBe("L0001");
    expect(khoaLoi("eCommerce:Customers:0018")).toBe("L0001");
    expect(khoaLoi("eCommerce:Loyalty:0017")).toBe("L0017");
    expect(khoaLoi("eCommerce:Loyalty:0099")).toBeNull();
    expect(khoaLoi("eCommerce:Messaging:0001")).toBeNull();
    expect(khoaLoi(null)).toBeNull();
  });

  it("Loyalty:0004 là rỗng bình thường, mã khác là lỗi", () => {
    expect(laChuaCoTaiKhoan(khongPhaiLoi)).toBe(true);
    expect(laChuaCoTaiKhoan("eCommerce:Loyalty:0001")).toBe(false);
    expect(phanLoaiLoi(khongPhaiLoi, 404)).toEqual({ kieu: "chuaCoTaiKhoan" });
    expect(phanLoaiLoi("eCommerce:Loyalty:0009", 409)).toEqual({ kieu: "loi", maLoi: "eCommerce:Loyalty:0009", status: 409 });
    expect(phanLoaiLoi(null, null)).toEqual({ kieu: "loi", maLoi: null, status: null });
  });

  it("mọi khoá lỗi/nhãn dùng trong UI có trong vi và en", () => {
    const khoa = [
      ...["L0001", "L0002", "L0003", "L0004", "L0005", "L0009", "L0016", "L0017"].map((k) => `common.loyalty.errors.${k}`),
      ...["Earn", "Redeem", "VoidRedeem", "Reversal", "Expire", "Adjust"].map((k) => `common.loyalty.entryType.${k}`),
      ...["Active", "Suspended", "Closed"].map((k) => `common.loyalty.account.statuses.${k}`),
      ...LOYALTY_TABS.map((t) => `common.loyalty.tabs.${t.key}`),
      "menu.item.loyalty",
    ];
    for (const k of khoa) {
      expect(typeof tra(viMessages, k), `vi ${k}`).toBe("string");
      expect(typeof tra(enMessages, k), `en ${k}`).toBe("string");
    }
  });
});

describe("tham chiếu, GUID, phân trang", () => {
  it("referenceId là liên kết chỉ với đơn Sales; loại khác không bịa link", () => {
    expect(hrefThamChieu("shop", "Order", "abc")).toBe("/shop/order/manage/abc");
    expect(hrefThamChieu("shop", "RetailBill", "abc")).toBeNull();
    expect(hrefThamChieu("shop", "Order", null)).toBeNull();
  });

  it("GUID hợp lệ/không hợp lệ", () => {
    expect(laGuid("3fa85f64-5717-4562-b3fc-2c963f66afa6")).toBe(true);
    expect(laGuid("3FA85F64-5717-4562-B3FC-2C963F66AFA6")).toBe(true);
    expect(laGuid("abc")).toBe(false);
    expect(laGuid("")).toBe(false);
  });

  it("toPage chịu null", () => {
    expect(toPage(null)).toEqual({ items: [], total: 0, page: 1, pageSize: 0 });
    expect(toPage({ items: [1], total: 9, page: 2, pageSize: 50 })).toEqual({ items: [1], total: 9, page: 2, pageSize: 50 });
  });
});

describe("quyền → tab", () => {
  it("tab hiện đúng quyền; tab lạ về lookup", () => {
    expect(tabHienThi(new Set([QUYEN.view]))).toEqual(["lookup", "reconciliation"]);
    expect(tabHienThi(new Set([QUYEN.view, QUYEN.adjust]))).toEqual(["lookup", "reconciliation", "adjust"]);
    expect(tabHienThi(new Set([QUYEN.view, QUYEN.adjust, QUYEN.approve]))).toEqual([
      "lookup",
      "reconciliation",
      "adjust",
      "pending",
    ]);
    expect(tabHienThi(new Set())).toEqual([]);
    expect(chuanHoaTab("pending")).toBe("pending");
    expect(chuanHoaTab("bậy")).toBe("lookup");
    expect(chuanHoaTab(undefined)).toBe("lookup");
  });
});

describe("sắp hết hạn + đối soát", () => {
  it("expiringSoon chỉ hiện khi > 0 và có N ngày", () => {
    expect(hienSapHetHan({ expiringSoon: 40, expiringSoonWindowDays: 30 })).toEqual({ diem: 40, ngay: 30 });
    expect(hienSapHetHan({ expiringSoon: 0, expiringSoonWindowDays: 30 })).toBeNull();
    expect(hienSapHetHan({ expiringSoon: 40, expiringSoonWindowDays: 0 })).toBeNull();
    expect(hienSapHetHan({})).toBeNull();
  });

  it("lệch != 0 ⇒ true", () => {
    expect(coLech(0)).toBe(false);
    expect(coLech(null)).toBe(false);
    expect(coLech(-0.01)).toBe(true);
    expect(coLech(5)).toBe(true);
  });
});

const html = (el: ReactRuntime.ReactElement) => renderToStaticMarkup(el);

describe("render", () => {
  const sd = (them: Partial<LoyaltyBalanceDto> = {}): LoyaltyBalanceDto => ({
    customerId: "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    balance: 1234.5,
    hasAccount: true,
    status: "Active",
    expiringSoon: 0,
    expiringSoonWindowDays: 30,
    ...them,
  });

  it("thẻ tài khoản: điểm tích luỹ, KHÔNG 'khả dụng', KHÔNG công nợ, ẩn sắp hết hạn khi 0", async () => {
    const out = html(await LoyaltyAccountCard({ business: "shop", balance: sd() }));
    expect(out).toContain("1.234,5");
    expect(out).toContain("Điểm tích luỹ");
    expect(out).not.toContain("loyalty-expiring");
    expect(out.toLowerCase()).not.toContain("công nợ");
    expect(out.toLowerCase()).not.toContain("debt");
    expect(out).not.toMatch(/Số dư khả dụng/);
  });

  it("thẻ tài khoản: sắp hết hạn có nhãn 'trong N ngày'", async () => {
    const out = html(await LoyaltyAccountCard({ business: "shop", balance: sd({ expiringSoon: 40, expiringSoonWindowDays: 30 }) }));
    expect(out).toContain("40 điểm sắp hết hạn trong 30 ngày");
  });

  it("chưa có tài khoản ⇒ rỗng bình thường, không phải lỗi", async () => {
    const out = html(await LoyaltyAccountCard({ business: "shop", balance: sd({ hasAccount: false, balance: 0 }) }));
    expect(out).toContain("Bạn chưa có điểm — mua đơn đầu tiên để bắt đầu tích điểm");
    expect(out).not.toContain('role="alert"');
  });

  it("bảng lịch sử: dấu +/−, liên kết đơn, không hiện RuleId", () => {
    const row = (them: Partial<LoyaltyLedgerEntryDto>): LoyaltyLedgerEntryDto => ({
      id: "e1",
      entryType: "Earn",
      amountDelta: 150,
      balanceAfter: 150,
      referenceType: "Order",
      referenceId: "11111111-2222-3333-4444-555555555555",
      occurredAtUtc: "2026-12-10T03:00:00Z",
      ...them,
    });
    const out = html(
      createElement(LoyaltyLedgerTable, {
        business: "shop",
        customerId: "3fa85f64-5717-4562-b3fc-2c963f66afa6",
        rows: [row({}), row({ id: "e2", entryType: "Redeem", amountDelta: -20, balanceAfter: 130, referenceType: "Redemption" })],
        page: 1,
        total: 2,
        pageSize: 50,
      }),
    );
    expect(out).toContain("+150");
    expect(out).toContain("−20");
    expect(out).toContain("Tích điểm");
    expect(out).toContain("Dùng điểm");
    expect(out).toContain('href="/shop/order/manage/11111111-2222-3333-4444-555555555555"');
    expect(out.toLowerCase()).not.toContain("ruleid");
  });

  it("bảng lịch sử rỗng ⇒ thông điệp rỗng (không phải lỗi)", () => {
    const out = html(
      createElement(LoyaltyLedgerTable, { business: "shop", customerId: "x", rows: [], page: 1, total: 0, pageSize: 50 }),
    );
    expect(out).toContain("Chưa có bút toán điểm nào.");
    expect(out).not.toContain("Không tải được");
  });

  it("đối soát: lệch != 0 ⇒ ô đỏ + cảnh báo; không có nút sửa số dư", () => {
    const data: LoyaltyReconciliationDto = {
      customerId: null,
      pointsFromDirectory: 100,
      pointsFromLots: 95,
      difference: 5,
      customersChecked: 3,
      truncated: false,
      items: [{ customerId: "3fa85f64-5717-4562-b3fc-2c963f66afa6", pointsFromDirectory: 100, pointsFromLots: 95, difference: 5 }],
    };
    const out = html(createElement(LoyaltyReconciliation, { business: "shop", data }));
    expect(out).toContain('data-state="mismatch"');
    expect(out).toContain("Có chênh lệch");
    expect(out).toContain("+5");
    expect(out).not.toMatch(/<input|<button|<form/);
  });

  it("đối soát: khớp ⇒ không đỏ", () => {
    const data: LoyaltyReconciliationDto = {
      customerId: null,
      pointsFromDirectory: 100,
      pointsFromLots: 100,
      difference: 0,
      customersChecked: 3,
      truncated: true,
      items: [],
    };
    const out = html(createElement(LoyaltyReconciliation, { business: "shop", data }));
    expect(out).not.toContain('data-state="mismatch"');
    expect(out).toContain("Khớp — không có chênh lệch.");
    expect(out).toContain("Không có khách nào lệch.");
    expect(out).toContain("Kết quả bị cắt bớt");
  });
});
