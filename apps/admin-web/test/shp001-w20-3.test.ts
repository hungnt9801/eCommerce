import { afterEach, describe, expect, it, vi } from "vitest";
import { chonHeaderPhanHoi, docCorrelationId, TEN_HEADER_CORRELATION } from "../lib/correlation";
import { docCsvBangGia, khoiCauHinhHang, TOI_DA_DONG_NHAP } from "../lib/shipping-catalog";

// `lib/api.ts` kéo `next-auth` qua `./auth`; thay bằng session giả để chạy `apiGet` → `taoApiError` THẬT trong môi trường node.
vi.mock("../lib/auth", () => ({ auth: async () => ({ accessToken: "tok" }) }));
import { ApiError, apiGet } from "../lib/api";

/**
 * **SHP-001 `W20-4` (QA)** — nợ `N243` §5 #2 + `D-531` ⑥ (a)(b)(c): mã tra cứu `X-Correlation-Id`, nhãn khối cấu hình hãng,
 * đọc CSV bảng giá. Hàm thuần/đường lỗi THẬT, không mock hàm đang test.
 */
const h = (v: string | null, extra: Record<string, string> = {}) => {
  const hd = new Headers(extra);
  if (v !== null) hd.set(TEN_HEADER_CORRELATION, v);
  return hd;
};

describe("D-531 ⑥(a) — chonHeaderPhanHoi / docCorrelationId (BFF chuyển tiếp ĐÚNG MỘT header)", () => {
  it("hợp lệ ⇒ có đúng một khoá X-Correlation-Id", () => {
    expect(chonHeaderPhanHoi(h("abc-123-DEF"))).toEqual({ "X-Correlation-Id": "abc-123-DEF" });
    expect(docCorrelationId(h("0af7651916cd43dd8448eb211c80319c"))).toBe("0af7651916cd43dd8448eb211c80319c");
  });

  it("đúng 64 ký tự lọt, 65 ký tự bị bỏ", () => {
    expect(docCorrelationId(h("a".repeat(64)))).toBe("a".repeat(64));
    expect(chonHeaderPhanHoi(h("a".repeat(65)))).toEqual({});
  });

  it.each(["", "a b", "a_b", "a/b", "<script>", "abé", "a.b", "a:b"])("giá trị lạ %j ⇒ bỏ", (v) => {
    // `Headers` từ chối ký tự điều khiển, nên dùng đối tượng `get` tối giản để thử cả giá trị xấu.
    expect(chonHeaderPhanHoi({ get: () => v })).toEqual({});
    expect(docCorrelationId({ get: () => v })).toBeNull();
  });

  it("thiếu header / headers null ⇒ {} và null", () => {
    expect(chonHeaderPhanHoi(h(null))).toEqual({});
    expect(docCorrelationId(null)).toBeNull();
    expect(docCorrelationId(undefined)).toBeNull();
  });

  it("Set-Cookie và header nội bộ KHÔNG lọt dù có mặt ở upstream", () => {
    const out = chonHeaderPhanHoi(h("ok-1", { "Set-Cookie": "sid=1; HttpOnly", "X-Internal": "x", Authorization: "Bearer z" }));
    expect(Object.keys(out)).toEqual(["X-Correlation-Id"]);
    expect(JSON.stringify(out)).not.toMatch(/cookie|sid=|internal|bearer/i);
  });
});

describe("D-531 ⑥(b) — taoApiError (qua apiGet) mang correlationId", () => {
  afterEach(() => vi.unstubAllGlobals());
  const stub = (res: Response) => vi.stubGlobal("fetch", vi.fn(async () => res));

  it("có header hợp lệ ⇒ err.correlationId đúng (thân JSON lỗi ABP và thân text)", async () => {
    stub(new Response(JSON.stringify({ error: { code: "eCommerce:Shipping:0103", message: "boom" } }), { status: 500, headers: h("trace-42") }));
    const e1 = (await apiGet("/x").catch((e) => e)) as ApiError;
    expect(e1).toBeInstanceOf(ApiError);
    expect(e1.status).toBe(500);
    expect(e1.correlationId).toBe("trace-42");

    stub(new Response("upstream down", { status: 502, headers: h("trace-43") }));
    const e2 = (await apiGet("/x").catch((e) => e)) as ApiError;
    expect(e2.correlationId).toBe("trace-43");
    expect(e2.code).toBeNull();
  });

  it("không header hoặc header sai dạng ⇒ correlationId = null", async () => {
    stub(new Response(JSON.stringify({ error: { code: "eCommerce:Shipping:0101", message: "m" } }), { status: 400 }));
    expect(((await apiGet("/x").catch((e) => e)) as ApiError).correlationId).toBeNull();

    stub(new Response("bad", { status: 500, headers: h("a".repeat(65)) }));
    expect(((await apiGet("/x").catch((e) => e)) as ApiError).correlationId).toBeNull();
  });

  it("ApiError dựng cũ (3 tham số) vẫn dùng được: correlationId mặc định null (additive)", () => {
    expect(new ApiError(404, "m", "c").correlationId).toBeNull();
  });
});

describe("D-531 ⑥(c) — khoiCauHinhHang (Q27 (a): ConfigKey == providerCode viết thường)", () => {
  it('" GHN " ⇒ ShippingHub:Providers:ghn', () => {
    expect(khoiCauHinhHang(" GHN ")).toBe("ShippingHub:Providers:ghn");
    expect(khoiCauHinhHang("ghn")).toBe("ShippingHub:Providers:ghn");
  });
  it("null/undefined ⇒ khối rỗng, không ném", () => {
    expect(khoiCauHinhHang(null)).toBe("ShippingHub:Providers:");
    expect(khoiCauHinhHang(undefined)).toBe("ShippingHub:Providers:");
  });
});

describe("docCsvBangGia — CSV nhập bảng giá (SRS §10 v0.5.18)", () => {
  const TD = "providerServiceId,fromProvinceCode,toProvinceCode,weightFromGrams,weightToGrams,baseFee,baseFeeCurrency,extraFeePerKg,effectiveFrom,effectiveTo";
  it("dòng hợp lệ (có BOM, CRLF) ⇒ rows đúng kiểu, 0 lỗi, không làm tròn phí", () => {
    const kq = docCsvBangGia(`\uFEFF${TD}\r\n53320,201,202,0,500,66000.5,vnd,9000,2026-12-01,\r\n`);
    expect(kq.loiTep).toBeNull();
    expect(kq.loi).toEqual([]);
    expect(kq.rows).toEqual([
      {
        providerServiceId: "53320", fromProvinceCode: "201", toProvinceCode: "202", weightFromGrams: 0, weightToGrams: 500,
        baseFee: 66000.5, baseFeeCurrency: "VND", extraFeePerKg: 9000, effectiveFrom: "2026-12-01", effectiveTo: null,
      },
    ]);
  });
  it("rỗng ⇒ emptyFile; thiếu cột bắt buộc ⇒ missingHeader", () => {
    expect(docCsvBangGia("  \n \n").loiTep).toBe("emptyFile");
    expect(docCsvBangGia("providerServiceId,baseFee\n1,2").loiTep).toBe("missingHeader");
  });
  it("vượt trần dòng ⇒ tooManyRows", () => {
    const dong = Array.from({ length: TOI_DA_DONG_NHAP + 1 }, () => "1,201,,0,,1,VND,,2026-12-01,").join("\n");
    expect(docCsvBangGia(`${TD}\n${dong}`).loiTep).toBe("tooManyRows");
  });
  it("lỗi theo dòng + trường: thiếu/sai kiểu/phí dấu nghìn/ngày sai; dòng lỗi không vào rows", () => {
    const kq = docCsvBangGia([TD, ",201,,0,,66000,VND,,2026-12-01,", "1,201,,0,,66,000,VND,,2026-12-01,", "1,201,,0,,abc,VND,,2026-12-01,", "1,201,,0,,5,VN,,01/12/2026,", "1,201,,0,,5,VND,,2026-12-01,"].join("\n"));
    expect(kq.rows).toHaveLength(1);
    expect(kq.loi).toEqual(expect.arrayContaining([
      { dong: 2, truong: "providerServiceId", loai: "required" },
      { dong: 4, truong: "baseFee", loai: "invalid" },
      { dong: 5, truong: "baseFeeCurrency", loai: "invalid" },
      { dong: 5, truong: "effectiveFrom", loai: "invalid" },
    ]));
  });
});
