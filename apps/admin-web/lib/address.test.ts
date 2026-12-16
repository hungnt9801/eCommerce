/**
 * Test hai màn `ADDR-003` (§10.1, §10.3): hàm thuần + render SSR bằng `messages/vi.json` thật (thiếu khoá ⇒ đỏ).
 */
import * as ReactRuntime from "react";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import viMessages from "../messages/vi.json";
import {
  type AddressCandidateDto,
  type AddressReviewDto,
  MA_TAI_LAI,
  base64Cua,
  chuoiTuDo,
  goiDiaChi,
  khoaLoi,
  kiemBieuMauNap,
  queryHangDoi,
  sha256Hex,
  taiTrang,
  thanXacNhan,
  thieuSoNha,
  xacNhanDuoc,
} from "./address";

// esbuild biên dịch JSX của page/component Next theo runtime classic ⇒ cần `React` toàn cục.
(globalThis as { React?: unknown }).React = ReactRuntime;
// Lần import đầu phải transform cả `@ecommerce/ui` (chậm khi chạy song song trên Windows).
vi.setConfig({ testTimeout: 90_000 });

const api = vi.hoisted(() => ({ apiGet: vi.fn(), getGrantedPermissions: vi.fn() }));
vi.mock("@/lib/api", () => api);

function dich(ns: string) {
  return (key: string, vars?: Record<string, unknown>) => {
    const value = `${ns}.${key}`
      .split(".")
      .reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], viMessages);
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
  redirect: (href: string) => {
    throw new Error(`REDIRECT ${href}`);
  },
}));
vi.mock("next/link", async () => {
  const react = await import("react");
  return {
    default: ({ href, children }: { href: string; children?: unknown }) =>
      react.createElement("a", { href }, children as never),
  };
});

const review = (them: Partial<AddressReviewDto> = {}): AddressReviewDto => ({
  reviewLedgerId: "11111111-1111-1111-1111-111111111111",
  status: "Pending",
  inputSnapshot: { legacyProvinceCode: "01", legacyProvinceName: "Tỉnh cũ A", legacyWardCode: "00004" },
  trangThaiChuoiTuDo: "KhongCo",
  trangThaiDiaChiNguon: "NghiNgo",
  canNhapSoNhaDuong: false,
  ...them,
});
const xaUngVien: AddressCandidateDto = {
  provinceCode: "79",
  provinceName: "TP Mới",
  wardCode: "26734",
  wardName: "Phường B",
  mappingKind: "Partial",
  coverageNote: "phần còn lại",
  legalBasis: "NQ 1",
  level: 2,
};
const tinhUngVien: AddressCandidateDto = { provinceCode: "79", provinceName: "TP Mới", wardCode: null, level: 1 };

describe("xác nhận địa chỉ — hàm thuần", () => {
  it("mặc định lọc Pending, pageSize 50", () => {
    const q = new URLSearchParams(
      queryHangDoi({ status: "", reasonCode: "", tuNgayUtc: null, denNgayUtc: null, sourceEntityType: "", page: 1 }),
    );
    expect(Object.fromEntries(q)).toEqual({ status: "Pending", page: "1", pageSize: "50" });
  });

  it("ứng viên cấp xã: không gửi chosenProvinceCode, không gửi streetLine khi ô ẩn", () => {
    const chon = { ungVien: xaUngVien, xaDaChon: null, soNha: "12 Đường X" };
    expect(xacNhanDuoc(review(), chon)).toBe(true);
    expect(thanXacNhan(review(), chon)).toEqual({
      reviewLedgerId: "11111111-1111-1111-1111-111111111111",
      chosenWardCode: "26734",
    });
  });

  it("ứng viên cấp tỉnh: chưa chọn xã ⇒ tắt; chọn xã ⇒ gửi chosenProvinceCode", () => {
    expect(xacNhanDuoc(review(), { ungVien: tinhUngVien, xaDaChon: null, soNha: "" })).toBe(false);
    const chon = { ungVien: tinhUngVien, xaDaChon: "26000", soNha: "" };
    expect(xacNhanDuoc(review(), chon)).toBe(true);
    expect(thanXacNhan(review(), chon)).toMatchObject({ chosenWardCode: "26000", chosenProvinceCode: "79" });
  });

  it("chưa chọn ứng viên hoặc review đã kết thúc ⇒ không xác nhận được", () => {
    expect(xacNhanDuoc(review(), { ungVien: null, xaDaChon: null, soNha: "" })).toBe(false);
    expect(xacNhanDuoc(review({ status: "Confirmed" }), { ungVien: xaUngVien, xaDaChon: null, soNha: "" })).toBe(false);
  });

  it("nguồn thô cần số nhà: rỗng ⇒ chặn; có ⇒ gửi đã trim (D-483)", () => {
    const tho = review({ trangThaiDiaChiNguon: "ChuaChuanHoa", canNhapSoNhaDuong: true });
    expect(thieuSoNha(tho, "   ")).toBe(true);
    expect(xacNhanDuoc(tho, { ungVien: xaUngVien, xaDaChon: null, soNha: " " })).toBe(false);
    expect(thanXacNhan(tho, { ungVien: xaUngVien, xaDaChon: null, soNha: " 12 X " }).streetLine).toBe("12 X");
  });

  it("nguồn thô không bắt buộc: rỗng vẫn xác nhận, không gửi streetLine", () => {
    const tho = review({ trangThaiDiaChiNguon: "ChuaChuanHoa" });
    const chon = { ungVien: xaUngVien, xaDaChon: null, soNha: "" };
    expect(xacNhanDuoc(tho, chon)).toBe(true);
    expect(thanXacNhan(tho, chon)).not.toHaveProperty("streetLine");
  });

  it("ba trạng thái chuỗi tự do và mã lỗi buộc tải lại", () => {
    expect(chuoiTuDo(review({ trangThaiChuoiTuDo: "CoChuoi" }))).toBe("co");
    expect(chuoiTuDo(review({ trangThaiChuoiTuDo: "DaXoa" }))).toBe("daXoa");
    expect(chuoiTuDo(review())).toBe("khongCo");
    expect(MA_TAI_LAI).toEqual(["eCommerce:Address:0308", "eCommerce:Address:0103", "eCommerce:Address:0312"]);
    expect(khoaLoi("eCommerce:Address:0105")).toBe("errors.c0105");
    expect(khoaLoi("eCommerce:Messaging:0001")).toBeNull();
    for (const ma of ["0006", "0103", "0105", "0308", "0309", "0311", "0312"]) {
      expect(() => dich("common.addressReview")(khoaLoi(`eCommerce:Address:${ma}`)!)).not.toThrow();
    }
  });
});

describe("đọc trang và gọi API", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("null / thiếu items ⇒ lỗi; items rỗng ⇒ empty; 403 ⇒ từ chối", async () => {
    expect((await taiTrang(async () => null)).loai).toBe("loi");
    expect((await taiTrang(async () => ({ total: 0 }))).loai).toBe("loi");
    expect(await taiTrang(async () => ({ items: [], total: 0 }))).toMatchObject({ loai: "ok", trang: { items: [] } });
    expect((await taiTrang(() => Promise.reject({ status: 403 }))).loai).toBe("tuChoi");
    expect(await taiTrang(() => Promise.reject({ status: 500, message: "x" }))).toEqual({
      loai: "loi",
      chiTiet: "500 · x",
    });
  });

  it("gọi qua BFF, giữ mã lỗi server; mất mạng ⇒ mang", async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ error: { code: "eCommerce:Address:0308", message: "đã xử lý" } }), { status: 409 }),
    );
    vi.stubGlobal("fetch", fetchMock);

    expect(await goiDiaChi("confirm", { a: 1 })).toEqual({
      ok: false,
      mang: false,
      code: "eCommerce:Address:0308",
      message: "đã xử lý",
    });
    expect(fetchMock.mock.calls[0][0]).toBe("/api/proxy/v1/address-normalization/confirm");
    expect(fetchMock.mock.calls[0][1]).toMatchObject({ method: "POST", body: '{"a":1}' });

    fetchMock.mockRejectedValue(new TypeError("offline"));
    expect(await goiDiaChi("candidates?reviewLedgerId=1")).toEqual({ ok: false, mang: true });
  });
});

describe("nạp file ánh xạ — hàm thuần", () => {
  it("FileSha256 và base64 tính trên đúng byte của tệp", async () => {
    const noiDung = new TextEncoder().encode("abc").buffer as ArrayBuffer;
    expect(await sha256Hex(noiDung)).toBe("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
    expect(base64Cua(noiDung)).toBe("YWJj");
  });

  it("base64 không vỡ với tệp lớn hơn một khối", () => {
    const bytes = new Uint8Array(100_000).fill(7);
    expect(base64Cua(bytes.buffer as ArrayBuffer)).toBe(Buffer.from(bytes).toString("base64"));
  });

  it("thiếu trường / quá dài / tệp rỗng", () => {
    expect(kiemBieuMauNap({ sourceName: " ", legalBasis: "", effectiveFrom: "", tep: null })).toEqual({
      sourceName: "required",
      legalBasis: "required",
      effectiveFrom: "required",
      file: "required",
    });
    expect(
      kiemBieuMauNap({
        sourceName: "a".repeat(129),
        legalBasis: "b".repeat(513),
        effectiveFrom: "2025-07-01",
        tep: { name: "a.csv", size: 0 },
      }),
    ).toEqual({ sourceName: "tooLong", legalBasis: "tooLong", file: "required" });
  });
});

describe("render", () => {
  beforeEach(() => {
    api.apiGet.mockReset();
    api.getGrantedPermissions.mockReset();
  });

  const html = (el: ReactRuntime.ReactElement) => renderToStaticMarkup(el);

  it("ứng viên: Partial ⇒ cảnh báo đỏ; thiếu ánh xạ ⇒ gợi ý theo tên, căn cứ '—'; rỗng ⇒ empty", async () => {
    const { CandidateList } = await import("../components/address/CandidateList");
    const render = (candidates: AddressCandidateDto[]) =>
      html(createElement(CandidateList, { candidates, selectedKey: null, onSelect: () => {} }));

    const partial = render([xaUngVien]);
    expect(partial).toContain('role="alert"');
    expect(partial).toContain("phần còn lại");
    expect(partial).not.toContain('aria-checked="true"');

    const theoTen = render([{ ...tinhUngVien, mappingKind: null, legalBasis: null }]);
    expect(theoTen).toContain("gợi ý theo tên — chưa có ánh xạ");
    expect(theoTen).toContain("Toàn tỉnh — CSKH chọn xã");
    expect(theoTen).not.toContain('role="alert"');

    expect(render([])).toContain("Chưa có ánh xạ hợp lệ");
  });

  it("cột trái hiện đúng nhãn chuỗi tự do", async () => {
    const { OriginalAddress } = await import("../components/address/OriginalAddress");
    const render = (r: AddressReviewDto) => html(createElement(OriginalAddress, { review: r }));

    expect(render(review({ trangThaiChuoiTuDo: "DaXoa" }))).toContain("chuỗi tự do đã bị xoá");
    expect(render(review())).toContain("đầu vào không có chuỗi tự do");
    expect(render(review({ trangThaiChuoiTuDo: "CoChuoi", rawText: "số 5 ngõ 2" }))).toContain("số 5 ngõ 2");
  });

  it("ô số nhà chỉ hiện khi nguồn thô, điền sẵn streetLine; Xác nhận tắt khi chưa chọn", async () => {
    const { ReviewDetail } = await import("../components/address/ReviewDetail");
    const render = (r: AddressReviewDto) =>
      html(createElement(ReviewDetail, { review: r, onDone: () => {}, onStale: () => {} }));

    expect(render(review())).not.toContain('data-testid="review-street"');
    const tho = render(review({ trangThaiDiaChiNguon: "ChuaChuanHoa", streetLine: "7 Đường Y" }));
    expect(tho).toContain('data-testid="review-street"');
    expect(tho).toContain('value="7 Đường Y"');
    expect(tho).toMatch(/<button[^>]*disabled=""[^>]*>(?:(?!<\/button>).)*Xác nhận/);
    expect(render(review({ status: "Rejected" }))).not.toContain("Từ chối");
  });

  it("kết quả nạp: hiện số đếm và cảnh báo dòng không còn hiệu lực", async () => {
    const { ImportResult } = await import("../components/address/ImportResult");
    const out = html(createElement(ImportResult, { lo: { sourceName: "S", soDongThem: 12345, soDongKhongConHieuLuc: 3 } }));
    expect(out).toContain("12.345");
    expect(out).toContain("3 dòng của lô này không còn hiệu lực");
  });

  const trangReview = async (traVe: () => Promise<unknown>, sp: Record<string, string> = {}) => {
    api.apiGet.mockImplementation(traVe);
    const { default: Page } = await import("../app/[business]/address/review/page");
    return html(await Page({ params: Promise.resolve({ business: "b" }), searchParams: Promise.resolve(sp) }));
  };

  it("trang xác nhận: null ⇒ lỗi + thử lại; rỗng ⇒ empty; 403 ⇒ không có quyền", async () => {
    const loi = await trangReview(async () => null);
    expect(loi).toContain("Không tải được hàng đợi xác nhận");
    expect(loi).toContain("Thử lại");

    const rong = await trangReview(async () => ({ items: [], total: 0, page: 1, pageSize: 50 }));
    expect(rong).toContain("Không có ca nào chờ xác nhận.");
    expect(rong).toContain("0 ca đang chờ xác nhận");
    expect(rong).not.toContain("Không tải được");
    expect(api.apiGet).toHaveBeenLastCalledWith(
      "/api/v1/address-normalization/review-queue?status=Pending&page=1&pageSize=50",
    );

    const cam = await trangReview(() => Promise.reject({ status: 403 }));
    expect(cam).toContain("Bạn không có quyền xác nhận địa chỉ.");
  });

  it("trang xác nhận: badge = total; trang vượt quá ⇒ về trang 1", async () => {
    const co = await trangReview(async () => ({ items: [review()], total: 1234, page: 1, pageSize: 50 }));
    expect(co).toContain("1.234 ca đang chờ xác nhận");
    expect(co).toContain("Tỉnh cũ A");

    await expect(
      trangReview(async () => ({ items: [], total: 50, page: 2, pageSize: 50 }), { page: "2" }),
    ).rejects.toThrow("REDIRECT /b/address/review?status=Pending");
  });

  const trangMapping = async (quyen: string[]) => {
    api.getGrantedPermissions.mockResolvedValue(new Set(quyen));
    const { default: Page } = await import("../app/[business]/address/mapping/page");
    return html(await Page({ params: Promise.resolve({ business: "b" }), searchParams: Promise.resolve({}) }));
  };

  it("trang ánh xạ: nút nạp chỉ khi có quyền Import; rỗng khác lỗi", async () => {
    api.apiGet.mockResolvedValue({ items: [], total: 0, page: 1, pageSize: 50 });
    const duQuyen = await trangMapping(["eCommerce.Addresses.UnitMapping.Import"]);
    expect(duQuyen).toContain("Nạp file ánh xạ</");
    expect(duQuyen).toContain("Nạp cùng một file sẽ không thêm lô mới.");
    expect(duQuyen).toContain("Chưa nạp lô ánh xạ nào.");
    expect(duQuyen).toContain("Chưa có dòng ánh xạ nào.");

    api.apiGet.mockResolvedValue(null);
    const thieu = await trangMapping([]);
    expect(thieu).toContain("Bạn không có quyền nạp file ánh xạ.");
    expect(thieu).not.toContain('id="mapping-file"');
    expect(thieu).toContain("Không tải được dữ liệu ánh xạ");
    expect(thieu).not.toContain("Chưa nạp lô ánh xạ nào.");
  });
});
