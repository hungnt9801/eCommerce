import { describe, expect, it } from "vitest";
import { MA_KHO_DA_TON_TAI, laLoiMaKhoDaTonTai, maLoiAbp, timKhoTheoMa } from "../e2e/support/api";

/**
 * **Hồi quy `D-423` / `U52-b8` — `taoKho` chỉ coi ĐÚNG `403 + Inventory:0003` là "đã tạo".**
 *
 * 🚨 Bối cảnh: retry/lượt seed trước đã tạo kho cùng mã ⇒ ABP trả `403` + `eCommerce:Inventory:0003`. Harness
 * phải coi đó là *đã tồn tại*, tra lại kho theo `code` khớp **chính xác**. Mọi 403 khác (thiếu quyền, hết
 * phiên, mã lỗi khác) **phải** ném — nuốt chúng sẽ che lỗi quyền/quyền hạn đúng như `D-423` ⑥(5) cấm.
 *
 * 📌 Test hàm thuần (`laLoiMaKhoDaTonTai`/`maLoiAbp`/`timKhoTheoMa`) — `taoKho` nằm trong `e2e/` cần server
 * thật nên không chạy ở Vitest. Negative control `NC-UI52-4` đột biến chính dòng guard trong `api.ts` để chứng
 * minh các ca dưới đỏ được.
 */

describe("maLoiAbp", () => {
  it("đọc đúng `error.code` của khung lỗi ABP", () => {
    expect(maLoiAbp(JSON.stringify({ error: { code: MA_KHO_DA_TON_TAI, message: "..." } }))).toBe(
      MA_KHO_DA_TON_TAI,
    );
  });

  it("body không phải JSON / thiếu `error.code` ⇒ `undefined` (không ném)", () => {
    expect(maLoiAbp("")).toBeUndefined();
    expect(maLoiAbp("<html>403</html>")).toBeUndefined();
    expect(maLoiAbp("null")).toBeUndefined();
    expect(maLoiAbp(JSON.stringify({ error: { message: "no code" } }))).toBeUndefined();
    expect(maLoiAbp(JSON.stringify({ error: { code: 123 } }))).toBeUndefined();
  });
});

describe("laLoiMaKhoDaTonTai (D-423 ⑥(5))", () => {
  const body0003 = JSON.stringify({ error: { code: MA_KHO_DA_TON_TAI } });

  it("ĐÚNG 403 + đúng mã 0003 ⇒ true", () => {
    expect(laLoiMaKhoDaTonTai(403, body0003)).toBe(true);
  });

  it("403 mã KHÁC ⇒ false (không nuốt 403 khác — ca chính của NC-UI52-4)", () => {
    expect(laLoiMaKhoDaTonTai(403, JSON.stringify({ error: { code: "eCommerce:Inventory:0004" } }))).toBe(false);
    expect(laLoiMaKhoDaTonTai(403, JSON.stringify({ error: { code: "Volo.Authorization:010001" } }))).toBe(false);
  });

  it("mã gần giống (tiền tố/đuôi) ⇒ false — so khớp CHÍNH XÁC, không `includes`", () => {
    expect(laLoiMaKhoDaTonTai(403, JSON.stringify({ error: { code: "eCommerce:Inventory:00030" } }))).toBe(false);
    expect(laLoiMaKhoDaTonTai(403, JSON.stringify({ error: { code: "XOeCommerce:Inventory:0003" } }))).toBe(false);
  });

  it("status KHÔNG phải 403 ⇒ false dù mã 0003 (401/400/500 không phải 'đã tồn tại')", () => {
    expect(laLoiMaKhoDaTonTai(401, body0003)).toBe(false);
    expect(laLoiMaKhoDaTonTai(400, body0003)).toBe(false);
    expect(laLoiMaKhoDaTonTai(500, body0003)).toBe(false);
  });

  it("403 body không phải JSON ⇒ false (không bịa 'đã tạo' từ body rỗng)", () => {
    expect(laLoiMaKhoDaTonTai(403, "")).toBe(false);
    expect(laLoiMaKhoDaTonTai(403, "<html>Forbidden</html>")).toBe(false);
  });
});

describe("timKhoTheoMa", () => {
  const ds = [
    { id: "1", code: "E2E-20261206-001-Q", name: "Quầy A" },
    { id: "2", code: "E2E-20261206-001", name: "Quầy không hậu tố" },
  ];

  it("khớp CHÍNH XÁC `code` (không tiền tố/`includes`)", () => {
    expect(timKhoTheoMa(ds, "E2E-20261206-001")?.id).toBe("2");
    expect(timKhoTheoMa(ds, "E2E-20261206-001-Q")?.id).toBe("1");
  });

  it("không có mã khớp ⇒ `undefined` (người gọi phải NÉM lại, không coi là thành công)", () => {
    expect(timKhoTheoMa(ds, "E2E-20261206-002-Q")).toBeUndefined();
    expect(timKhoTheoMa([], "E2E-20261206-001-Q")).toBeUndefined();
  });
});
