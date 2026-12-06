/**
 * **BR-17 — in không phụ thuộc JavaScript; BR-30 — tôn trọng `prefers-reduced-motion`**
 * (`UI-49` / `U49-4`, `docs/ui/09-chuyen-dot-2.md` §1.4).
 *
 * 🔑 Đo bằng trình duyệt **thật** (Chromium của Playwright), không jsdom:
 *  ① BR-17: mở **2 route in** (`print/bill/[id]`, `inventory/bill/print?ids=…`) trong một context
 *     `javaScriptEnabled: false` — HTML do server render phải còn **số chứng từ + tổng tiền + dòng hàng**;
 *     nút In được phép **không chạy** (nó là client component), điều đó không làm hỏng bản in.
 *     Phiên đăng nhập lấy từ một context JS bật (`storageState`) — bản thân trang in vẫn chạy không JS.
 *     🔴 Ghi nhận khi đo `N169`: `app/[business]/loading.tsx` bọc **mọi** route con, nên lần tải đầu
 *     với JS tắt hiển thị skeleton (Next chỉ thay bằng nội dung qua inline script). **Nội dung in vẫn nằm
 *     trong HTML server-render** (khẳng định `toBeAttached` + `content()`), đúng câu chữ BR-17 "trong HTML";
 *     phần "không skeleton trước khi in" của §3.12 là nợ sản phẩm — ghi testplan §5, KHÔNG sửa mã ở đây.
 *  ② BR-30: `page.emulateMedia({ reducedMotion: "reduce" })` trên route báo cáo; `.ui-chart` phải **không
 *     chuyển động** — `animation-name: none` và `transition-duration` ≤ 0.01ms (luật riêng trong
 *     `Chart.css` + luật toàn cục `tokens.css`).
 *
 * 📌 Dữ liệu dựng bằng **API thật** (`support/fixtures.ts`) — cùng luật `02-dong.spec.ts`; không mock,
 * không thêm SQL ngoài ngoại lệ `D-49`. Route nào không dựng được dữ liệu ⇒ `test.skip` + ghi lý do
 * (`D-333` ⑥), **không** khẳng định trên trang lỗi rồi báo "đạt".
 */
import { expect, test } from "@playwright/test";
import { timHoaDon } from "../../support/api";
import { WEB } from "../../support/env";
import { dangNhap, duong, soVn } from "../../support/ui";
import { type Fixture, taoFixture } from "../support/fixtures";

let fixture: Fixture;

test.beforeAll(async () => {
  fixture = await taoFixture();
});

test("BR-17 · print/bill/[id] — số hoá đơn + tổng tiền + dòng hàng khi TẮT JavaScript", async ({
  page,
  browser,
}) => {
  const hoaDon = fixture.retailBill;

  if (!hoaDon) {
    test.skip(true, fixture.loi["15-print-bill"] ?? "không dựng được hoá đơn bán lẻ");
    return;
  }

  // Số tiền khẳng định theo **chứng từ** (API), không hardcode công thức thuế/giảm giá của lượt chạy.
  const doc = await timHoaDon(hoaDon.number);

  if (!doc) {
    test.skip(true, `không đọc lại được hoá đơn ${hoaDon.number} từ API`);
    return;
  }

  // ① Đăng nhập bằng JS bật rồi chuyển **cookie phiên** sang context tắt JS.
  await dangNhap(page);
  const phien = await page.context().storageState();

  const ctx = await browser.newContext({
    javaScriptEnabled: false,
    storageState: phien,
    baseURL: WEB,
    locale: "vi-VN",
    timezoneId: "Asia/Ho_Chi_Minh",
  });

  try {
    const inPage = await ctx.newPage();
    await inPage.goto(duong(`/print/bill/${hoaDon.id}`));

    // Nội dung nằm trong HTML server-render: `toBeAttached` (không đòi hiển thị — xem lý do ở đầu tệp).
    await expect(inPage.getByText("HOÁ ĐƠN BÁN LẺ", { exact: true })).toBeAttached();
    await expect(inPage.getByText(hoaDon.number, { exact: false }).first()).toBeAttached();
    await expect(inPage.getByText(`${soVn(doc.totalPayment)} ₫`, { exact: true })).toBeAttached();

    const dongHang = inPage.locator("table tbody tr");
    await expect(dongHang.first()).toBeAttached();
    await expect(dongHang.first()).toContainText("15.000");

    // Bằng chứng nguyên văn: chuỗi có thật trong HTML server gửi (không phải do JS dựng sau).
    const html = await inPage.content();
    expect(html).toContain("HOÁ ĐƠN BÁN LẺ");
    expect(html).toContain(hoaDon.number);
    expect(html).toContain(`${soVn(doc.totalPayment)} ₫`);
    expect(html).toContain("15.000");

    // Nút In được render (client component SSR) — chạy hay không không ảnh hưởng nội dung in.
    await expect(inPage.getByRole("button", { name: "In" })).toBeAttached();
  } finally {
    await ctx.close();
  }
});

test("BR-17 · inventory/bill/print?ids= — số phiếu + tổng tiền + dòng hàng khi TẮT JavaScript", async ({
  page,
  browser,
}) => {
  const phieu = fixture.stockBill;

  if (!phieu) {
    test.skip(true, fixture.loi["11-inventory-bill-print"] ?? "không dựng được phiếu kho");
    return;
  }

  await dangNhap(page);
  const phien = await page.context().storageState();

  const ctx = await browser.newContext({
    javaScriptEnabled: false,
    storageState: phien,
    baseURL: WEB,
    locale: "vi-VN",
    timezoneId: "Asia/Ho_Chi_Minh",
  });

  try {
    const inPage = await ctx.newPage();
    await inPage.goto(duong(`/inventory/bill/print?ids=${phieu.id}`));

    await expect(inPage.getByText("PHIẾU NHẬP KHO", { exact: true })).toBeAttached();
    // Dòng "Số: <số phiếu> · Ngày … · <trạng thái>" — số phiếu server-render.
    await expect(inPage.getByText(phieu.number, { exact: false }).first()).toBeAttached();
    // Fixture: 10 × 15.000 = 150.000 — tổng tiền dòng "Tổng" của mẫu in.
    await expect(inPage.getByText("150.000", { exact: true }).first()).toBeAttached();

    const dongHang = inPage.locator("table tbody tr");
    await expect(dongHang.first()).toBeAttached();
    await expect(dongHang.first()).toContainText("10");

    const html = await inPage.content();
    expect(html).toContain("PHIẾU NHẬP KHO");
    expect(html).toContain(phieu.number);
    expect(html).toContain("150.000");

    await expect(inPage.getByRole("button", { name: "In" })).toBeAttached();
  } finally {
    await ctx.close();
  }
});

test("BR-30 · .ui-chart tắt animation/transition khi prefers-reduced-motion: reduce", async ({
  page,
}) => {
  await dangNhap(page);
  await page.emulateMedia({ reducedMotion: "reduce" });

  // Route báo cáo luôn render `.ui-chart` (kể cả nhánh empty) — không phụ thuộc read-model đã tổng hợp.
  await page.goto(duong("/report/revenue"));

  const bieuDo = page.locator(".ui-chart").first();
  await expect(bieuDo).toBeVisible();

  const doDuoc = await bieuDo.evaluate((el) => {
    const goc = getComputedStyle(el);
    const svg = el.querySelector("svg");
    const con = svg ? getComputedStyle(svg) : null;

    return {
      reducedMotion: window.matchMedia("(prefers-reduced-motion: reduce)").matches,
      transitionDuration: goc.transitionDuration,
      animationName: goc.animationName,
      transitionProperty: goc.transitionProperty,
      conTransitionDuration: con?.transitionDuration ?? null,
      conAnimationName: con?.animationName ?? null,
    };
  });

  expect(doDuoc.reducedMotion, "trình duyệt phải báo prefers-reduced-motion: reduce").toBe(true);

  // `tokens.css` toàn cục ép `transition-duration: 0.01ms` (≈ 1e-05s) khi giảm chuyển động; `Chart.css`
  // đặt `transition: none`. Cả hai đều "không chuyển động" ⇒ đo bằng **số giây**, ngưỡng ≤ 0.01ms.
  const giay = (giaTri: string): number =>
    giaTri.trim().endsWith("ms")
      ? Number.parseFloat(giaTri) / 1000
      : Number.parseFloat(giaTri);

  expect(giay(doDuoc.transitionDuration), `transition-duration thực tế: ${doDuoc.transitionDuration}`).toBeLessThanOrEqual(
    0.00001,
  );
  expect(doDuoc.animationName, "animation-name của .ui-chart phải là none").toBe("none");

  if (doDuoc.conTransitionDuration !== null) {
    expect(
      giay(doDuoc.conTransitionDuration),
      `transition-duration phần tử con thực tế: ${doDuoc.conTransitionDuration}`,
    ).toBeLessThanOrEqual(0.00001);
  }
  if (doDuoc.conAnimationName !== null) {
    expect(doDuoc.conAnimationName, "animation-name phần tử con của .ui-chart phải là none").toBe("none");
  }
});
