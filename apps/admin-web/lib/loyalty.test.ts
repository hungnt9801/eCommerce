/**
 * Test màn Điểm thưởng (`LOY-001` / `W31-3` lượt 1): hàm thuần + render SSR bằng `messages/vi.json` thật
 * (thiếu khoá i18n ⇒ đỏ) + đối chiếu `vi` = `en` cho mọi khoá mới.
 */
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, describe, expect, it, vi } from "vitest";

import enMessages from "../messages/en.json";
import viMessages from "../messages/vi.json";
import {
  LOYALTY_TABS,
  QUYEN,
  chongBamLap,
  chuanHoaLocTrangThai,
  chuanHoaTab,
  coLech,
  dinhDangDiemCoDau,
  dinhDangSoDiem,
  hienSapHetHan,
  hrefThamChieu,
  huongBienDong,
  khoaEntryType,
  khoaLoi,
  khoaLoiGhi,
  kiemDieuChinh,
  kiemLyDoTuChoi,
  trangThaiDoiSoat,
  trangThaiTabChoDuyet,
  khoaTrangThaiTaiKhoan,
  laKhongTimThayKhach,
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
import { LoyaltyAdjustForm } from "../components/loyalty/LoyaltyAdjustForm";
import { LoyaltyPendingTable } from "../components/loyalty/LoyaltyPendingTable";
import { TabChoDuyet, TabDoiSoat, TabTraCuu } from "../components/loyalty/LoyaltyTabs";
import { guiDieuChinhCoKiem, guiDuyet, guiTuChoiCoKiem } from "./loyalty-client";

(globalThis as { React?: unknown }).React = ReactRuntime;
vi.setConfig({ testTimeout: 90_000 });

const api = vi.hoisted(() => ({
  apiGet: vi.fn(),
  ApiError: class ApiError extends Error {
    constructor(
      public readonly status: number,
      message: string,
      public readonly code: string | null = null,
    ) {
      super(message);
    }
  },
}));
vi.mock("@/lib/api", () => api);

beforeEach(() => api.apiGet.mockReset());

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

const khongTimThayKhach = "eCommerce:Loyalty:0004";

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

  it("Loyalty:0004 là KHÔNG TÌM THẤY KHÁCH (≠ rỗng, ≠ lỗi có Thử lại), mã khác là lỗi (D-503 Q4, TC-59)", () => {
    expect(laKhongTimThayKhach(khongTimThayKhach)).toBe(true);
    expect(laKhongTimThayKhach("eCommerce:Loyalty:0001")).toBe(false);
    expect(laKhongTimThayKhach(null)).toBe(false);
    const kq = phanLoaiLoi(khongTimThayKhach, 404);
    expect(kq).toEqual({ kieu: "khongTimThayKhach" });
    // Không phải rỗng cũ, không phải lỗi (lỗi mới có nút Thử lại + mã lỗi).
    expect(kq.kieu).not.toBe("chuaCoTaiKhoan");
    expect(kq.kieu).not.toBe("loi");
    expect(phanLoaiLoi(khongTimThayKhach, null)).toEqual({ kieu: "khongTimThayKhach" });
    expect(phanLoaiLoi("eCommerce:Loyalty:0009", 409)).toEqual({ kieu: "loi", maLoi: "eCommerce:Loyalty:0009", status: 409 });
    expect(phanLoaiLoi(null, null)).toEqual({ kieu: "loi", maLoi: null, status: null });
  });

  it("copy L0004 = không tìm thấy khách (không còn ghi 'chưa có tài khoản'); L0003 không nhắc trần đơn (D-500, D-503 Q4)", () => {
    for (const m of [viMessages, enMessages]) {
      const l4 = String(tra(m, "common.loyalty.errors.L0004"));
      const l3 = String(tra(m, "common.loyalty.errors.L0003"));
      expect(l4).not.toMatch(/chưa có tài khoản|no points account/i);
      expect(l3).not.toMatch(/vượt|above the order/i);
    }
    expect(String(tra(viMessages, "common.loyalty.errors.L0004"))).toMatch(/Không tìm thấy khách hàng/);
    expect(String(tra(enMessages, "common.loyalty.errors.L0004"))).toMatch(/No customer found/);
    expect(tra(viMessages, "common.loyalty.comingSoon")).toBeUndefined();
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
    expect(tabHienThi(new Set([QUYEN.view, QUYEN.adjust]))).toEqual(["lookup", "reconciliation", "adjust", "pending"]);
    // Chỉ có Approve: thấy tab Chờ duyệt (để biết thiếu quyền đọc), KHÔNG thấy tab Điều chỉnh.
    expect(tabHienThi(new Set([QUYEN.view, QUYEN.approve]))).toEqual(["lookup", "reconciliation", "pending"]);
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
    expect(out).toContain("Sổ khách và lô điểm lệch");
    expect(out).toContain("+5");
    expect(out).not.toMatch(/<input|<button|<form/);
  });

  it("đối soát: khớp + quét đủ ⇒ không đỏ, hiện 'Khớp'", () => {
    const data: LoyaltyReconciliationDto = {
      customerId: null,
      pointsFromDirectory: 100,
      pointsFromLots: 100,
      difference: 0,
      customersChecked: 3,
      truncated: false,
      items: [],
    };
    const out = html(createElement(LoyaltyReconciliation, { business: "shop", data }));
    expect(out).toContain("Khớp — không có chênh lệch.");
    expect(out).not.toContain('data-state="mismatch"');
    expect(out).toContain("Không có khách nào lệch.");
  });
});

// ── Lượt 2 (GHI): đối soát D-502, ma trận quyền, điều chỉnh, duyệt/từ chối ───────────────────────────────────
const KHACH = "3fa85f64-5717-4562-b3fc-2c963f66afa6";

describe("D-502: đối soát — truncated cấm 'khớp', lệch ⇒ đỏ, không nút ticket/sửa", () => {
  const nen = { customerId: null, pointsFromDirectory: 100, pointsFromLots: 100, customersChecked: 500 };

  it("trạng thái: lệch (kể cả tổng bù trừ về 0) > chưa kết luận (truncated) > khớp", () => {
    expect(trangThaiDoiSoat({ difference: 5, truncated: false, items: [] })).toBe("lech");
    expect(trangThaiDoiSoat({ difference: 5, truncated: true, items: [] })).toBe("lech");
    expect(trangThaiDoiSoat({ difference: 0, truncated: false, items: [{ difference: 3 }, { difference: -3 }] })).toBe("lech");
    expect(trangThaiDoiSoat({ difference: 0, truncated: true, items: [] })).toBe("khongKetLuan");
    expect(trangThaiDoiSoat({ difference: 0, truncated: false, items: [] })).toBe("khop");
  });

  it("(i) difference != 0 ⇒ ô đỏ + cảnh báo D-502, 0 nút ticket/sửa", () => {
    const data: LoyaltyReconciliationDto = { ...nen, difference: -4, truncated: false, items: [] };
    const out = html(createElement(LoyaltyReconciliation, { business: "shop", data }));
    expect(out).toContain('data-state="mismatch"');
    expect(out).toContain("không sửa tay số dư");
    expect(out).not.toMatch(/<button|<input|<form|ticket/i);
  });

  it("(ii) truncated + difference = 0 ⇒ có cảnh báo, KHÔNG hiện 'Khớp'", () => {
    const data: LoyaltyReconciliationDto = { ...nen, difference: 0, truncated: true, items: [] };
    const out = html(createElement(LoyaltyReconciliation, { business: "shop", data }));
    expect(out).toContain("Chỉ quét một phần tài khoản của cửa hàng");
    expect(out).toContain("Chưa kết luận khớp");
    expect(out).not.toContain("Khớp — không có chênh lệch.");
    expect(out).not.toContain('data-state="mismatch"');
  });
});

describe("(iii) ma trận quyền tab Chờ duyệt (D-502 Q4)", () => {
  const quyen = (...q: string[]) => new Set(q);
  const trang = { items: [{ id: "r1", customerId: KHACH, amount: 50, reason: "x", ticketId: "T-1", status: "PendingApproval", createdAtUtc: "2026-12-10T03:00:00Z" }], total: 1, page: 1, pageSize: 50 };

  it("4 ca thuần", () => {
    expect(trangThaiTabChoDuyet(quyen(QUYEN.view))).toBe("an");
    expect(trangThaiTabChoDuyet(quyen(QUYEN.adjust))).toBe("xem");
    expect(trangThaiTabChoDuyet(quyen(QUYEN.adjust, QUYEN.approve))).toBe("xemVaDuyet");
    expect(trangThaiTabChoDuyet(quyen(QUYEN.approve))).toBe("thieuQuyenDoc");
  });

  it("không quyền ⇒ ẩn tab, 0 lời gọi GET adjustments", async () => {
    expect(tabHienThi(quyen(QUYEN.view))).not.toContain("pending");
    const el = await TabChoDuyet({ business: "shop", granted: quyen(QUYEN.view), status: "", page: 1 });
    expect(el).toBeNull();
    expect(api.apiGet).not.toHaveBeenCalled();
  });

  it("chỉ Approve ⇒ thông báo thiếu quyền đọc, 0 lời gọi GET adjustments", async () => {
    const out = html((await TabChoDuyet({ business: "shop", granted: quyen(QUYEN.approve), status: "", page: 1 })) as ReactRuntime.ReactElement);
    expect(out).toContain("Thiếu quyền xem danh sách yêu cầu");
    expect(api.apiGet).not.toHaveBeenCalled();
  });

  it("có Adjust ⇒ gọi GET adjustments lọc mặc định PendingApproval; KHÔNG nút Duyệt/Từ chối", async () => {
    api.apiGet.mockResolvedValue(trang);
    const out = html((await TabChoDuyet({ business: "shop", granted: quyen(QUYEN.adjust), status: "", page: 1 })) as ReactRuntime.ReactElement);
    expect(api.apiGet).toHaveBeenCalledTimes(1);
    expect(api.apiGet.mock.calls[0][0]).toContain("/api/v1/loyalty/adjustments?");
    expect(api.apiGet.mock.calls[0][0]).toContain("Status=PendingApproval");
    expect(out).toContain("Chờ duyệt");
    expect(out).not.toContain(">Duyệt<");
    expect(out).not.toContain(">Từ chối<");
  });

  it("có Adjust + Approve ⇒ có nút Duyệt/Từ chối (chỉ dòng PendingApproval)", async () => {
    api.apiGet.mockResolvedValue({ ...trang, items: [...trang.items, { ...trang.items[0], id: "r2", status: "Applied" }], total: 2 });
    const out = html((await TabChoDuyet({ business: "shop", granted: quyen(QUYEN.adjust, QUYEN.approve), status: "all", page: 1 })) as ReactRuntime.ReactElement);
    expect(api.apiGet.mock.calls[0][0]).not.toContain("Status=");
    expect(out.match(/>Duyệt</g)?.length).toBe(1);
    expect(out.match(/>Từ chối</g)?.length).toBe(1);
  });

  it("lỗi tải ⇒ khối lỗi (không phải rỗng); danh sách rỗng ⇒ thông điệp rỗng", async () => {
    api.apiGet.mockRejectedValue(new api.ApiError(500, "x", null));
    const loi = html((await TabChoDuyet({ business: "shop", granted: quyen(QUYEN.adjust), status: "", page: 1 })) as ReactRuntime.ReactElement);
    expect(loi).toContain("Không tải được danh sách yêu cầu.");
    api.apiGet.mockResolvedValue({ items: [], total: 0, page: 1, pageSize: 50 });
    const rong = html((await TabChoDuyet({ business: "shop", granted: quyen(QUYEN.adjust), status: "", page: 1 })) as ReactRuntime.ReactElement);
    expect(rong).toContain("Không có yêu cầu điều chỉnh nào ở trạng thái này.");
    expect(rong).not.toContain("Không tải được danh sách yêu cầu.");
  });

  it("lọc trạng thái: lạ ⇒ PendingApproval, all giữ nguyên", () => {
    expect(chuanHoaLocTrangThai(undefined)).toBe("PendingApproval");
    expect(chuanHoaLocTrangThai("bậy")).toBe("PendingApproval");
    expect(chuanHoaLocTrangThai("all")).toBe("all");
    expect(chuanHoaLocTrangThai("Applied")).toBe("Applied");
  });
});

describe("(v) ô GUID — sai định dạng ⇒ lỗi tại chỗ, 0 lời gọi balance/ledger", () => {
  it("GUID sai", async () => {
    const out = html((await TabTraCuu({ business: "shop", customerId: "khong-phai-guid", page: 1 })) as ReactRuntime.ReactElement);
    expect(out).toContain("Mã khách hàng không hợp lệ");
    expect(api.apiGet).not.toHaveBeenCalled();
  });

  it("đối soát có lọc GUID sai ⇒ 0 lời gọi reconciliation", async () => {
    const out = html((await TabDoiSoat({ business: "shop", customerId: "abc" })) as ReactRuntime.ReactElement);
    expect(out).toContain("Mã khách hàng không hợp lệ");
    expect(api.apiGet).not.toHaveBeenCalled();
  });

  it("GUID đúng ⇒ gọi balance + ledger", async () => {
    api.apiGet.mockImplementation(async (...args: unknown[]) => {
      const url = String(args[0]);
      return url.includes("/balance")
        ? { customerId: KHACH, balance: 0, hasAccount: false }
        : { items: [], total: 0, page: 1, pageSize: 50 };
    });
    await TabTraCuu({ business: "shop", customerId: KHACH, page: 1 });
    const urls = api.apiGet.mock.calls.map((c) => c[0] as string);
    expect(urls.some((u) => u.startsWith("/api/v1/loyalty/balance?customerId="))).toBe(true);
    expect(urls.some((u) => u.startsWith("/api/v1/loyalty/ledger?"))).toBe(true);
  });
});

function phanHoi(status: number, body: unknown): Response {
  return { ok: status >= 200 && status < 300, status, json: async () => body } as unknown as Response;
}

describe("điều chỉnh điểm (POST adjust)", () => {
  const hopLe = { customerId: KHACH, amount: "-20,5", reason: "  Khách khiếu nại  ", ticketId: " T-100 " };

  it("kiểm client: trim, amount ≠ 0, GUID, reason/ticketId bắt buộc", () => {
    const ok = kiemDieuChinh(hopLe);
    expect(ok).toEqual({ ok: true, body: { customerId: KHACH, amount: -20.5, reason: "Khách khiếu nại", ticketId: "T-100" } });
    expect(kiemDieuChinh({ ...hopLe, amount: "0" })).toMatchObject({ ok: false, loi: { amount: "invalid" } });
    expect(kiemDieuChinh({ ...hopLe, amount: "" })).toMatchObject({ ok: false, loi: { amount: "required" } });
    expect(kiemDieuChinh({ ...hopLe, amount: "1,234" })).toMatchObject({ ok: false, loi: { amount: "invalid" } });
    expect(kiemDieuChinh({ ...hopLe, customerId: "x" })).toMatchObject({ ok: false, loi: { customerId: "invalid" } });
    expect(kiemDieuChinh({ ...hopLe, reason: "   " })).toMatchObject({ ok: false, loi: { reason: "required" } });
    expect(kiemDieuChinh({ ...hopLe, ticketId: "" })).toMatchObject({ ok: false, loi: { ticketId: "required" } });
  });

  it("thiếu reason hoặc ticketId ⇒ 0 POST adjust", async () => {
    const f = vi.fn();
    expect((await guiDieuChinhCoKiem({ ...hopLe, reason: " " }, f)).kieu).toBe("khongHopLe");
    expect((await guiDieuChinhCoKiem({ ...hopLe, ticketId: "" }, f)).kieu).toBe("khongHopLe");
    expect(f).not.toHaveBeenCalled();
  });

  it("hợp lệ ⇒ đúng 1 POST /api/proxy/v1/loyalty/adjust, body đã trim, trả trạng thái DTO", async () => {
    const f = vi.fn(async () => phanHoi(200, { id: "r1", status: "PendingApproval", amount: -20.5 }));
    const kq = await guiDieuChinhCoKiem(hopLe, f);
    expect(f).toHaveBeenCalledTimes(1);
    const [url, init] = f.mock.calls[0] as unknown as [string, RequestInit];
    expect(url).toBe("/api/proxy/v1/loyalty/adjust");
    expect(init.method).toBe("POST");
    expect(JSON.parse(String(init.body))).toEqual({ customerId: KHACH, amount: -20.5, reason: "Khách khiếu nại", ticketId: "T-100" });
    expect(kq).toMatchObject({ kieu: "ok", yeuCau: { status: "PendingApproval" } });
  });

  it("bấm đúp ⇒ 1 POST (single-flight)", async () => {
    let xong!: () => void;
    const f = vi.fn(
      () => new Promise<Response>((resolve) => { xong = () => resolve(phanHoi(200, { id: "r1", status: "Applied" })); }),
    );
    const gui = chongBamLap(() => guiDieuChinhCoKiem(hopLe, f));
    const lan1 = gui();
    const lan2 = gui();
    xong();
    const [a, b] = await Promise.all([lan1, lan2]);
    expect(f).toHaveBeenCalledTimes(1);
    expect(a).toMatchObject({ kieu: "ok" });
    expect(b).toBeUndefined();
    // xong rồi thì gửi lại được
    const f2 = vi.fn(async () => phanHoi(200, { status: "Applied" }));
    const gui2 = chongBamLap(() => guiDieuChinhCoKiem(hopLe, f2));
    await gui2();
    await gui2();
    expect(f2).toHaveBeenCalledTimes(2);
  });

  it("lỗi 0017/0009/0005/403 ⇒ khoá thông điệp", async () => {
    for (const [ma, khoa] of [["0017", "L0017"], ["0009", "L0009"], ["0005", "L0005"]] as const) {
      const f = vi.fn(async () => phanHoi(409, { error: { code: `eCommerce:Loyalty:${ma}`, message: "m" } }));
      const kq = await guiDieuChinhCoKiem(hopLe, f);
      expect(kq.kieu).toBe("loi");
      if (kq.kieu === "loi") expect(khoaLoiGhi(kq.maLoi, kq.status)).toBe(khoa);
    }
    const f403 = vi.fn(async () => phanHoi(403, {}));
    const kq = await guiDieuChinhCoKiem(hopLe, f403);
    if (kq.kieu === "loi") expect(khoaLoiGhi(kq.maLoi, kq.status)).toBe("forbidden");
    expect(khoaLoiGhi("eCommerce:Loyalty:0099", 409)).toBeNull();
  });

  it("mất mạng ⇒ lỗi, không ném", async () => {
    const f = vi.fn(async () => { throw new Error("net"); });
    expect(await guiDieuChinhCoKiem(hopLe, f)).toMatchObject({ kieu: "loi", status: null });
  });
});

describe("(iv) duyệt / từ chối", () => {
  it("reason rỗng/khoảng trắng ⇒ 0 POST reject", async () => {
    const f = vi.fn();
    expect(kiemLyDoTuChoi("   ")).toBeNull();
    expect((await guiTuChoiCoKiem("r1", "", f)).kieu).toBe("khongHopLe");
    expect((await guiTuChoiCoKiem("r1", " \t ", f)).kieu).toBe("khongHopLe");
    expect(f).not.toHaveBeenCalled();
  });

  it("reason hợp lệ ⇒ 1 POST reject, reason CHỈ trong body (không trên URL)", async () => {
    const f = vi.fn(async () => phanHoi(200, { id: "r1", status: "Rejected" }));
    await guiTuChoiCoKiem("r1", "  Sai phiếu  ", f);
    expect(f).toHaveBeenCalledTimes(1);
    const [url, init] = f.mock.calls[0] as unknown as [string, RequestInit];
    expect(url).toBe("/api/proxy/v1/loyalty/adjustments/r1/reject");
    expect(url).not.toContain("Sai");
    expect(JSON.parse(String(init.body))).toEqual({ reason: "Sai phiếu" });
  });

  it("duyệt ⇒ POST approve không body; lỗi 0016/403 trả mã", async () => {
    const f = vi.fn(async () => phanHoi(409, { error: { code: "eCommerce:Loyalty:0016", message: "sai trạng thái" } }));
    const kq = await guiDuyet("r1", f);
    const [url, init] = f.mock.calls[0] as unknown as [string, RequestInit];
    expect(url).toBe("/api/proxy/v1/loyalty/adjustments/r1/approve");
    expect(init.body).toBeUndefined();
    expect(kq).toMatchObject({ kieu: "loi", maLoi: "eCommerce:Loyalty:0016" });
    const f403 = vi.fn(async () => phanHoi(403, { error: { message: "Người duyệt phải khác người tạo" } }));
    const k2 = await guiDuyet("r1", f403);
    expect(k2).toMatchObject({ kieu: "loi", status: 403, thongDiep: "Người duyệt phải khác người tạo" });
  });
});

describe("render lượt 2", () => {
  it("form điều chỉnh: đủ nhãn + nút gửi, thiếu khoá i18n sẽ ném", () => {
    const out = html(createElement(LoyaltyAdjustForm, { initialCustomerId: KHACH }));
    expect(out).toContain("Điều chỉnh điểm");
    expect(out).toContain("Mã phiếu hỗ trợ");
    expect(out).toContain("Lý do");
    expect(out).toContain("Gửi điều chỉnh");
  });

  it("bảng chờ duyệt: coTheDuyet=false ⇒ không có cột/nút thao tác", () => {
    const rows = [{ id: "r1", customerId: KHACH, amount: 50, reason: "x", ticketId: "T", status: "PendingApproval", createdAtUtc: "2026-12-10T03:00:00Z" }];
    const props = { business: "shop", rows, page: 1, total: 1, pageSize: 50, status: "PendingApproval" };
    expect(html(createElement(LoyaltyPendingTable, { ...props, coTheDuyet: false }))).not.toContain(">Duyệt<");
    expect(html(createElement(LoyaltyPendingTable, { ...props, coTheDuyet: true }))).toContain(">Duyệt<");
  });
});
