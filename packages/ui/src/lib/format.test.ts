import { describe, expect, it } from "vitest";
import { amount, dateOnly, dateTime, int, money, qty } from "./format";

/**
 * Định dạng theo locale (`packages/ui/src/lib/format.ts`).
 *
 * Nhánh `vi` phải giữ **y hệt** `apps/admin-web/lib/format.ts` cũ (dấu chấm nghìn,
 * phẩy lẻ, `dd/MM/YYYY`, `HH:mm`) để ảnh `vi` 0 pixel. Nhánh `en` đổi dấu phân cách
 * (số `en-US`) nhưng giữ thứ tự ngày `dd/MM` + 24h (ngày `en-GB`), tiền vẫn VND.
 */
describe("format — số/tiền theo locale", () => {
  it("vi: giữ nguyên output cũ (chấm nghìn, phẩy lẻ)", () => {
    expect(qty(10)).toBe("10");
    expect(qty(1.5)).toBe("1,5");
    expect(qty(0.001)).toBe("0,001");
    expect(qty(1000)).toBe("1.000");
    expect(qty(1234.567)).toBe("1.234,567");
    expect(amount(1234.5)).toBe("1.234,5");
    expect(amount(1234)).toBe("1.234");
    expect(money(1470000)).toBe("1.470.000");
    expect(int(1234567)).toBe("1.234.567");
  });

  it("en: số kiểu en-US (phẩy nghìn, chấm lẻ)", () => {
    expect(qty(1234.567, "en")).toBe("1,234.567");
    expect(amount(1234.5, "en")).toBe("1,234.5");
    expect(money(1470000, "en")).toBe("1,470,000");
    expect(int(1234567, "en")).toBe("1,234,567");
  });

  it("qty 3 lẻ · amount 2 lẻ · money/int 0 lẻ (cả 2 locale)", () => {
    expect(qty(1.23456)).toBe("1,235");
    expect(amount(1.23456)).toBe("1,23");
    expect(money(1234.56)).toBe("1.235");
    expect(int(1234.56)).toBe("1.235");
    expect(qty(1.23456, "en")).toBe("1.235");
    expect(amount(1.23456, "en")).toBe("1.23");
  });

  it("null/NaN ⇒ —, và -0 không in ra “-0”", () => {
    expect(qty(null)).toBe("—");
    expect(amount(undefined)).toBe("—");
    expect(int(Number.NaN)).toBe("—");
    expect(money(null)).toBe("—");
    expect(qty(-0)).toBe("0");
    expect(amount(0 - 0)).toBe("0");
  });

  it("locale lạ/thiếu ⇒ rơi về vi-VN", () => {
    expect(money(1470000, "fr")).toBe("1.470.000");
    expect(money(1470000, "zz")).toBe("1.470.000");
    expect(money(1470000)).toBe("1.470.000");
  });
});

describe("format — ngày theo locale (Asia/Ho_Chi_Minh)", () => {
  it("dateOnly dd/MM/YYYY cho CẢ 2 locale, không đổi thứ tự", () => {
    expect(dateOnly("2026-11-04T00:30:00+07:00")).toBe("04/11/2026");
    expect(dateOnly("2026-11-04T00:30:00+07:00", "en")).toBe("04/11/2026");
  });

  it("en-GB KHÔNG ra MM/DD (ngày > 12 là ca quyết định)", () => {
    // 25/11/2026: nếu là en-US sẽ thành 11/25/2026.
    expect(dateOnly("2026-11-25T00:00:00+07:00", "en")).toBe("25/11/2026");
    expect(dateOnly("2026-11-25T00:00:00+07:00", "en")).not.toBe("11/25/2026");
  });

  it("dateTime giữ 24h + múi giờ VN ở cả 2 locale", () => {
    const vi = dateTime("2026-11-04T17:30:00.000Z");
    const en = dateTime("2026-11-04T17:30:00.000Z", "en");
    for (const value of [vi, en]) {
      expect(value).toContain("05/11/2026");
      expect(value).toContain("00:30");
    }
  });

  it("giá trị hỏng ⇒ —", () => {
    expect(dateOnly(null)).toBe("—");
    expect(dateTime(undefined)).toBe("—");
    expect(dateOnly("không-phải-ngày")).toBe("—");
    expect(dateTime("2026-13-99")).toBe("—");
  });
});
