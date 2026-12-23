/**
 * `SHP-003` FE (`W28-3`) — logic trạng thái/nút/định dạng/lời gọi ghi + render khối Tiền thu hộ bằng dữ liệu giả kiểu
 * từ `schema.d.ts` (`D-630`: không có adapter COD mô phỏng, không thêm route giả ở Host).
 *
 * 📌 `environment: node` (không DOM): render bằng `renderToStaticMarkup`, **không** phủ tương tác bấm/hộp thoại.
 */
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, describe, expect, it, vi } from "vitest";

import en from "../messages/en.json";
import viMessages from "../messages/vi.json";
import {
  LOAI_LECH_COD,
  OTP_HOP_LE,
  TONE_COD,
  TT,
  chenhLechCod,
  demNguocOtp,
  guiDoiCod,
  guiDoiSoatCod,
  guiDongUnknown,
  guiOtp,
  guiTuChoi,
  hanhDongCod,
  idVanDonCanTra,
  khoaLoiCod,
  lyDoHopLe,
  nhanVanDon,
  tienCod,
  traVanDon,
  type CodAdjustmentDto,
  type CodAdjustmentStatus,
  type CodDto,
  type DiscrepancyDto,
  type QuyenCod,
  type VanDonTraCuu,
} from "./cod";

(globalThis as { React?: unknown }).React = ReactRuntime;
// Nạp động lần đầu transform cả `@ecommerce/ui` (Windows nguội > 30 s) — thời gian NẠP module, không nới ngưỡng hành vi.
vi.setConfig({ testTimeout: 90_000 });

const apiMock = vi.hoisted(() => {
  class ApiError extends Error {
    constructor(
      public readonly status: number,
      message: string,
      public readonly code: string | null = null,
      public readonly correlationId: string | null = null,
    ) {
      super(message);
    }
  }
  return { apiGet: vi.fn(), getGrantedPermissions: vi.fn(), ApiError };
});

function boDich(ns?: string) {
  return (key: string, vars?: Record<string, unknown>) => `${ns ?? ""}.${key}${vars ? `:${JSON.stringify(vars)}` : ""}`;
}

vi.mock("@/lib/api", () => apiMock);
vi.mock("next-intl/server", () => ({ getTranslations: async (ns?: string) => boDich(ns) }));
vi.mock("next-intl", () => ({ useTranslations: (ns?: string) => boDich(ns) }));
vi.mock("next/link", async () => {
  const react = await import("react");
  return {
    default: ({ href, children, ...rest }: { href?: string; children?: unknown }) =>
      react.createElement("a", { href, ...rest }, children as never),
  };
});
vi.mock("next/navigation", () => ({ useRouter: () => ({ push() {}, refresh() {} }) }));

const DU_QUYEN: QuyenCod = { adjust: true, approve: true, reconcile: true, closeUnknown: true };
const KHONG_QUYEN: QuyenCod = { adjust: false, approve: false, reconcile: false, closeUnknown: false };
const ID_VAN_DON = "11111111-1111-1111-1111-111111111111";

function yeuCau(status: CodAdjustmentStatus, over: Partial<CodAdjustmentDto> = {}): CodAdjustmentDto {
  return {
    id: `a-${status}`,
    shipmentId: ID_VAN_DON,
    attemptNo: 1,
    status,
    oldCodAmount: 500000,
    newCodAmount: 350000,
    currency: "VND",
    reason: "Khách bớt một sản phẩm",
    requiresOtp: true,
    otpAttemptCount: 0,
    requestedBy: "99999999-0000-0000-0000-000000000000",
    requestedAtUtc: "2026-12-23T03:00:00Z",
    ...over,
  };
}

function cod(over: Partial<CodDto> = {}): CodDto {
  return { shipmentId: ID_VAN_DON, codAmount: 500000, codCurrency: "VND", collectionStatus: 0, ...over };
}

async function renderView(props: { cod?: CodDto; items?: CodAdjustmentDto[]; quyen?: QuyenCod; coMaHang?: boolean }) {
  const { CodView } = await import("@/components/shipping/CodView");
  const items = props.items ?? [];
  return renderToStaticMarkup(
    createElement(CodView, {
      shipmentId: ID_VAN_DON,
      cod: props.cod ?? cod(),
      items,
      total: items.length,
      historyError: null,
      coMaHang: props.coMaHang ?? true,
      quyen: props.quyen ?? DU_QUYEN,
      retryHref: "/x",
    }),
  );
}

const NUT_GHI = ["cod-change", "cod-enter-otp", "cod-review", "cod-close-unknown", "cod-reconcile"] as const;
const nutHien = (html: string) => NUT_GHI.filter((n) => html.includes(`data-testid="${n}"`));

describe("hành động theo trạng thái + quyền (§3.2, §9)", () => {
  it("mỗi trạng thái mở đúng một hành động; trạng thái hấp thụ / Requested không có", () => {
    expect([0, 1, 2, 3, 4, 5, 6, 7, 8].map((s) => hanhDongCod(s as CodAdjustmentStatus, DU_QUYEN))).toEqual([
      null, "duyet", "otp", "otp", null, null, "dong", null, null,
    ]);
    for (let s = 0; s <= 8; s++) expect(hanhDongCod(s as CodAdjustmentStatus, KHONG_QUYEN)).toBeNull();
  });

  it("Resolve/Adjust/Approve KHÔNG mở được nút đóng Unknown (D-562)", () => {
    expect(hanhDongCod(TT.unknown, { ...DU_QUYEN, closeUnknown: false })).toBeNull();
  });

  it("OtpFailed và Unknown không dùng màu lỗi", () => {
    expect([TONE_COD[TT.otpFailed], TONE_COD[TT.unknown]]).not.toContain("danger");
    expect(TONE_COD[TT.otpFailed]).not.toBe(TONE_COD[TT.unknown]);
  });
});

describe("tiền, OTP, lý do", () => {
  it("vi-VN, VND 0 chữ số thập phân; thiếu số ⇒ dash (0 vẫn là 0)", () => {
    expect(tienCod(1250000, "VND", "-")).toBe("1.250.000 VND");
    expect(tienCod(0, "VND", "-")).toBe("0 VND");
    expect(tienCod(null, "VND", "-")).toBe("-");
  });

  it("chênh lệch tính trên số nguyên; số lẻ/thiếu ⇒ null", () => {
    expect(chenhLechCod(500000, 350000)).toEqual({ huong: "giam", soTien: "150.000" });
    expect(chenhLechCod(0, 1)).toEqual({ huong: "tang", soTien: "1" });
    expect(chenhLechCod(5, 5)).toEqual({ huong: "khong", soTien: "0" });
    expect(chenhLechCod(0.1, 0.3)).toBeNull();
    expect(chenhLechCod(undefined, 1)).toBeNull();
  });

  it("đếm ngược mm:ss; quá hạn ⇒ 00:00 hetHan; thiếu mốc ⇒ null", () => {
    const moc = "2026-12-23T03:02:05Z";
    expect(demNguocOtp(moc, Date.parse("2026-12-23T03:00:00Z"))).toEqual({ conLai: "02:05", hetHan: false });
    expect(demNguocOtp(moc, Date.parse("2026-12-23T04:00:00Z"))).toEqual({ conLai: "00:00", hetHan: true });
    expect(demNguocOtp(null, 0)).toBeNull();
  });

  it("OTP đúng 6 chữ số: 6 qua; 5, 7, rỗng, có chữ hoặc khoảng trắng bị từ chối (§10)", () => {
    expect(OTP_HOP_LE.test("123456")).toBe(true);
    expect(OTP_HOP_LE.test("000000")).toBe(true);
    for (const sai of ["12345", "1234567", "", "12345a", "abcdef", "123 456", " 123456", "123456 ", "123456\n"]) {
      expect(OTP_HOP_LE.test(sai), JSON.stringify(sai)).toBe(false);
    }
  });

  it("lý do ≥ 10 ký tự sau khi cắt khoảng trắng", () => {
    expect(lyDoHopLe("  123456789  ")).toBe(false);
    expect(lyDoHopLe("1234567890")).toBe(true);
  });
});

describe("lời gọi ghi qua BFF", () => {
  const ok = () => vi.fn<typeof fetch>(async () => new Response("{}", { status: 200 }));

  it("gửi lại cùng form ⇒ cùng requestKey trong body, đúng route, không tự thêm header Idempotency-Key", async () => {
    const f = ok();
    const body = { requestKey: "k-1", newCodAmount: 350000, currency: "VND", reason: "Khách bớt một sản phẩm" };
    await guiDoiCod(ID_VAN_DON, body, f);
    await guiDoiCod(ID_VAN_DON, body, f);
    expect(f.mock.calls.map((c) => c[0])).toEqual(Array(2).fill(`/api/proxy/v1/shipping/shipments/${ID_VAN_DON}/cod-adjustments`));
    expect(f.mock.calls.map((c) => JSON.parse(String(c[1]?.body)).requestKey)).toEqual(["k-1", "k-1"]);
    expect(f.mock.calls[0]![1]?.headers).toEqual({ "Content-Type": "application/json" });
  });

  it("OTP chỉ nằm trong body của verify — không ở URL, không ghi console", async () => {
    const log = vi.spyOn(console, "log");
    const err = vi.spyOn(console, "error");
    const f = ok();
    await guiOtp("a1", "123456", f);
    expect(f.mock.calls[0]![0]).toBe("/api/proxy/v1/shipping/cod-adjustments/a1/verify");
    expect(JSON.parse(String(f.mock.calls[0]![1]?.body))).toEqual({ otp: "123456" });
    expect(log).not.toHaveBeenCalled();
    expect(err).not.toHaveBeenCalled();
  });

  it("từ chối / đóng Unknown / đối soát đúng route, lý do đã cắt khoảng trắng", async () => {
    const f = ok();
    await guiTuChoi("a1", "  lý do từ chối đủ dài ", f);
    await guiDongUnknown("a1", "lý do đóng đủ dài", f);
    await guiDoiSoatCod(ID_VAN_DON, f);
    expect(f.mock.calls.map((c) => String(c[0]).replace("/api/proxy/v1/shipping", ""))).toEqual([
      "/cod-adjustments/a1/reject",
      "/cod-adjustments/a1/close-unknown",
      `/shipments/${ID_VAN_DON}/cod-reconcile`,
    ]);
    expect(JSON.parse(String(f.mock.calls[0]![1]?.body))).toEqual({ reason: "lý do từ chối đủ dài" });
  });

  it("lỗi ⇒ mã + status + mã tra cứu; rớt mạng ⇒ status null", async () => {
    const loi = vi.fn<typeof fetch>(async () =>
      new Response(JSON.stringify({ error: { code: "eCommerce:Shipping:0313" } }), {
        status: 409,
        headers: { "X-Correlation-Id": "corr-1" },
      }),
    );
    expect(await guiOtp("a1", "1", loi)).toMatchObject({ kieu: "loi", maLoi: "eCommerce:Shipping:0313", status: 409, correlationId: "corr-1" });
    const rot = vi.fn<typeof fetch>(async () => {
      throw new Error("x");
    });
    expect(await guiOtp("a1", "1", rot)).toMatchObject({ kieu: "loi", status: null });
  });
});

describe.each([
  ["vi", viMessages.common.cod],
  ["en", en.common.cod],
])("i18n %s đủ khoá động", (_l, m) => {
  it("mã lỗi, trạng thái, sổ COD, kết quả đối soát, loại lệch", () => {
    const errors = m.errors as Record<string, string>;
    const codes = ["eCommerce:Shipping:0101", "eCommerce:Shipping:0111", "eCommerce:Messaging:0001", "eCommerce:Messaging:0002", "eCommerce:Lock:0001"];
    for (let i = 1; i <= 15; i++) codes.push(`eCommerce:Shipping:03${String(i).padStart(2, "0")}`);
    for (const c of codes) expect(errors[khoaLoiCod(c) ?? "?"], c).toBeTruthy();
    expect(khoaLoiCod("eCommerce:Shipping:0316")).toBeNull();
    expect(Object.keys(m.status)).toHaveLength(9);
    expect(Object.keys(m.collection).filter((k) => /^\d$/.test(k))).toHaveLength(5);
    expect(Object.keys(m.reconcile.outcome)).toHaveLength(6);
    for (const k of LOAI_LECH_COD) expect((m.discrepancy.kinds as Record<string, string>)[k]).toBeTruthy();
  });
});

describe("CodView — khối Tiền thu hộ (§10)", () => {
  const ca: [string, CodAdjustmentStatus, string[]][] = [
    ["PendingApproval", TT.pendingApproval, ["cod-review", "cod-reconcile"]],
    ["OtpSent", TT.otpSent, ["cod-enter-otp", "cod-reconcile"]],
    ["OtpFailed", TT.otpFailed, ["cod-enter-otp", "cod-reconcile"]],
    ["Unknown", TT.unknown, ["cod-close-unknown", "cod-reconcile"]],
  ];

  it.each(ca)("%s: hiện yêu cầu đang mở thay form, đúng nút", async (_ten, status, nut) => {
    const a = yeuCau(status);
    const html = await renderView({ cod: cod({ openAdjustment: a }), items: [a] });
    expect(nutHien(html)).toEqual(nut);
    expect(html).toContain('data-testid="cod-open"');
    expect(html).toContain(`data-testid="cod-status-${status}"`);
    expect(html.includes('data-testid="cod-unknown-note"')).toBe(status === TT.unknown);
  });

  it.each([
    ["Confirmed", TT.confirmed],
    ["Failed", TT.failed],
  ] as const)("%s (hấp thụ): được tạo yêu cầu mới; timeline không có nút sửa/xoá", async (_ten, status) => {
    const html = await renderView({ items: [yeuCau(status, { failureCode: "eCommerce:Shipping:0302" })] });
    expect(nutHien(html)).toEqual(["cod-change", "cod-reconcile"]);
    expect(html).not.toContain('data-testid="cod-open"');
    const bang = html.slice(html.indexOf('data-testid="cod-history"'));
    expect(bang).not.toContain("data-testid=\"cod-close-unknown\"");
    expect(bang).toContain("500.000 VND");
    expect(bang).toContain("350.000 VND");
  });

  it("không quyền ⇒ không nút ghi nào; chưa có mã hãng ⇒ không đổi/đối soát", async () => {
    const a = yeuCau(TT.pendingApproval);
    expect(nutHien(await renderView({ cod: cod({ openAdjustment: a }), items: [a], quyen: KHONG_QUYEN }))).toEqual([]);
    const html = await renderView({ coMaHang: false });
    expect(nutHien(html)).toEqual([]);
    expect(html).toContain('data-testid="cod-no-tracking"');
  });

  it("phân biệt Đã xác nhận / Chưa xác nhận với hãng; lịch sử rỗng không phải lỗi", async () => {
    const chua = await renderView({});
    expect(chua).toContain("common.cod.unconfirmed");
    expect(chua).not.toContain('data-testid="cod-confirmed-at"');
    expect(chua).toContain('data-testid="cod-history-empty"');
    expect(chua).not.toContain('role="alert"');
    const roi = await renderView({ cod: cod({ codLastConfirmedAtUtc: "2026-12-23T03:00:00Z" }) });
    expect(roi).toContain("common.cod.confirmed");
    expect(roi).toContain("23/12/2026");
  });
});

describe("CodPanel (RSC) — quyền và lỗi", () => {
  beforeEach(() => {
    apiMock.apiGet.mockReset();
    apiMock.getGrantedPermissions.mockReset();
    apiMock.getGrantedPermissions.mockResolvedValue(new Set(["eCommerce.Shipping.Cod.View"]));
  });

  async function render() {
    const { CodPanel } = await import("@/components/shipping/CodPanel");
    return renderToStaticMarkup(await CodPanel({ shipmentId: ID_VAN_DON, coMaHang: true, retryHref: "/x" }));
  }

  it("thiếu .Cod.View ⇒ thông báo, 0 lời gọi API", async () => {
    apiMock.getGrantedPermissions.mockResolvedValue(new Set<string>());
    expect(await render()).toContain('data-testid="cod-view-denied"');
    expect(apiMock.apiGet).not.toHaveBeenCalled();
  });

  it("GET cod lỗi ⇒ error + mã tra cứu + thử lại", async () => {
    apiMock.apiGet.mockRejectedValue(new apiMock.ApiError(500, "boom", null, "corr-9"));
    const html = await render();
    expect(html).toContain('data-testid="cod-error"');
    expect(html).toContain("corr-9");
    expect(html).toContain('data-testid="cod-retry"');
  });

  it("chỉ lịch sử lỗi ⇒ số tiền vẫn hiện", async () => {
    apiMock.apiGet.mockImplementation(async (path: string) => {
      if (path.includes("cod-adjustments")) throw new apiMock.ApiError(500, "boom", null, "corr-h");
      return cod();
    });
    const html = await render();
    expect(html).toContain("500.000 VND");
    expect(html).toContain('data-testid="cod-history-error"');
    expect(html).toContain("corr-h");
  });
});

describe("DiscrepancyTable — màn lệch tiền (§10)", () => {
  const dong: DiscrepancyDto = {
    id: "d1",
    shipmentId: ID_VAN_DON,
    kind: 3,
    expectedAmount: 500000,
    actualAmount: 350000,
    currency: "VND",
    detectedAtUtc: "2026-12-23T03:00:00Z",
  };

  async function render(items: DiscrepancyDto[], canResolve: boolean, vanDon: VanDonTraCuu = {}) {
    const { DiscrepancyTable } = await import("@/components/shipping/DiscrepancyTable");
    return renderToStaticMarkup(createElement(DiscrepancyTable, { items, canResolve, vanDon, business: "shop" }));
  }

  it("D-643: tra được ⇒ mã vận đơn + liên kết đơn; không tra được ⇒ 8 ký tự đầu, không liên kết", async () => {
    const co = await render([dong], false, { [ID_VAN_DON]: { providerTrackingCode: "GHN-9", orderId: "o-1" } });
    expect(co).toContain("GHN-9");
    expect(co).toContain('href="/shop/order/manage/o-1"');
    const khong = await render([dong], false);
    expect(khong).toContain(">11111111</code>");
    expect(khong).not.toContain("discrepancy-order-link");
  });

  it("AmountMismatch badge đỏ, tiền đã format; 6/7 có nhãn riêng; nút chỉ khi có .Resolve", async () => {
    const co = await render([dong], true);
    expect(co).toContain("ui-badge--danger");
    expect(co).toContain("500.000 VND");
    expect(co).toContain("350.000 VND");
    expect(co).toContain('data-testid="discrepancy-resolve"');
    expect(await render([dong], false)).not.toContain('data-testid="discrepancy-resolve"');
    const codKhac = await render([{ ...dong, id: "d6", kind: 6 }, { ...dong, id: "d7", kind: 7 }], false);
    expect(codKhac).toContain("discrepancy.kinds.6");
    expect(codKhac).toContain("discrepancy.kinds.7");
  });
});

describe("tra vận đơn của dòng lệch (D-643 (2))", () => {
  const dong = (shipmentId: string | undefined): DiscrepancyDto => ({ shipmentId });

  it("gộp id trùng, bỏ id rỗng, giữ thứ tự, tối đa 20", () => {
    expect(idVanDonCanTra([dong("b"), dong("a"), dong("b"), dong(undefined), dong("")])).toEqual(["b", "a"]);
    const nhieu = Array.from({ length: 25 }, (_, i) => dong(`s${i}`));
    expect(idVanDonCanTra(nhieu)).toHaveLength(20);
    expect(idVanDonCanTra(nhieu).at(-1)).toBe("s19");
  });

  it("mỗi vận đơn đọc một lần; một vận đơn lỗi không làm mất vận đơn khác", async () => {
    const doc = vi.fn(async (id: string) => {
      if (id === "loi") throw new Error("404");
      return { providerTrackingCode: `T-${id}`, orderId: `o-${id}` };
    });
    const bang = await traVanDon([dong("a"), dong("loi"), dong("a")], true, doc);
    expect(doc.mock.calls.map((c) => c[0])).toEqual(["a", "loi"]);
    expect(bang).toEqual({ a: { providerTrackingCode: "T-a", orderId: "o-a" } });
  });

  it("thiếu quyền Shipments.View ⇒ 0 lời gọi", async () => {
    const doc = vi.fn();
    expect(await traVanDon([dong("a")], false, doc)).toEqual({});
    expect(doc).not.toHaveBeenCalled();
  });

  it("đường lùi: không có trong bảng / chưa có mã hãng ⇒ 8 ký tự đầu; thiếu cả id ⇒ dash", () => {
    expect(nhanVanDon(ID_VAN_DON, {}, "shop", "-")).toEqual({ text: "11111111", href: null });
    expect(nhanVanDon("abcdefghij", { abcdefghij: { providerTrackingCode: null, orderId: "o-2" } }, "shop", "-")).toEqual({
      text: "abcdefgh",
      href: "/shop/order/manage/o-2",
    });
    expect(nhanVanDon(undefined, {}, "shop", "-")).toEqual({ text: "-", href: null });
  });
});
