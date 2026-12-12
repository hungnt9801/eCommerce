import { expect, test, type Browser, type BrowserContext, type Page, type Request } from "@playwright/test";
import { BUSINESS } from "../support/env";
import {
  QUYEN_LOY,
  damBaoRuleFixture,
  donDiemThuong,
  ngauNhien,
  taoKhachThu,
  taoNguoiDungThu,
  thuHoiRuleFixture,
  xoaMemKhachThu,
} from "../support/diem-thuong";
import type { TaiKhoanThu } from "../support/tai-khoan-thu";
import { dangNhap } from "../support/ui";

/**
 * **Luồng ⑩ — Điểm thưởng `/loyalty`** (`LOY-001` §10/§14, `D-502`, hàng `W31-4`).
 *
 * 🔑 Hai nguồn thật, không stub "allow all":
 * ① **Quyền** do `AbpPermissionGrants` thật của người dùng thử (không vai trò) — ma trận 4 ca tab "Chờ duyệt" (`D-502` Q4);
 * ② **Dữ liệu** do **API thật** (`POST adjust` qua BFF) trên một khách `e2e_loy_*`; riêng ca "chống bấm lặp" và "403 UI" dùng
 *    `page.route` vì cần đếm/ép phản hồi (lời gọi từ trình duyệt đi qua `/api/proxy`; lời gọi RSC phía server không chặn được).
 *
 * 📌 Tab đọc (`Tra cứu`, `Đối soát`, `Chờ duyệt`) gọi API ở **server** (RSC) ⇒ quan sát được qua **kết quả hiển thị**, không qua
 *    `page.on('request')`. "0 lời gọi GET adjustments" của ca chỉ-có-Approve được khoá ở Vitest (`trangThaiTabChoDuyet`).
 */
test.describe.configure({ mode: "serial" });

const RUN = ngauNhien(4);
const TICKET = `E2E-${RUN}`;
const TICKET_TU_CHOI = `REJ-${RUN}`;
const KHACH_KHONG_CO_TK = "11111111-2222-4333-8444-555555555555";

let khachId = "";
/** `Id` MỌI khách `e2e_loy_*` do CHÍNH spec tạo — `afterAll` xoá mềm đúng các `Id` này (`D-506` ①(2); ảnh chuẩn `#16 customer/list`). */
const khachDaTao: string[] = [];
/** Tạo khách thử và GHI `Id` để `afterAll` xoá mềm. */
function taoKhach(nhan: string): string {
  const id = taoKhachThu(nhan);
  khachDaTao.push(id);
  return id;
}
const nguoi: Record<"khongQuyen" | "chiXem" | "xemVaSua" | "xemVaDuyet" | "dayDu", TaiKhoanThu> = {} as never;

/** `Id` rule fixture do CHÍNH spec chèn (`D-505`); `null` = DB đã có rule hiệu lực ⇒ không chèn, không thu hồi. */
let ruleFixtureId: string | null = null;

test.beforeAll(() => {
  donDiemThuong(); // dọn rác của lượt trước (nếu có)
  ruleFixtureId = damBaoRuleFixture(RUN); // DB dựng bằng DbMigrator Production không seed rule ⇒ TC-FE-11 ném 0002 nếu thiếu
  khachId = taoKhach(RUN);
  nguoi.khongQuyen = taoNguoiDungThu("khong", []);
  nguoi.chiXem = taoNguoiDungThu("xem", [QUYEN_LOY.view]);
  nguoi.xemVaSua = taoNguoiDungThu("sua", [QUYEN_LOY.view, QUYEN_LOY.adjust]);
  nguoi.xemVaDuyet = taoNguoiDungThu("duyet", [QUYEN_LOY.view, QUYEN_LOY.approve]);
  nguoi.dayDu = taoNguoiDungThu("full", [QUYEN_LOY.view, QUYEN_LOY.adjust, QUYEN_LOY.approve]);
});

test.afterAll(() => {
  try {
    donDiemThuong();
  } finally {
    try {
      if (ruleFixtureId) thuHoiRuleFixture(ruleFixtureId); // vô hiệu hoá MỀM — không DELETE (RuleId nằm trong sổ append-only)
    } finally {
      xoaMemKhachThu(khachDaTao); // xoá MỀM đúng khách spec tạo; đọc lại đủ số dòng, khác ⇒ throw (D-506 ①(2))
    }
  }
});

const duongLoy = (q = ""): string => `/${BUSINESS}/loyalty${q}`;
const tabNav = (page: Page) => page.getByRole("navigation", { name: "Các tab điểm thưởng" });
/** Đợi thanh tab xuất hiện RỒI mới đọc (đọc ngay sau `goto` có thể thấy `[]`). */
const tenCacTab = async (page: Page): Promise<string[]> => {
  await expect(tabNav(page)).toBeVisible();
  return (await tabNav(page).getByRole("link").allInnerTexts()).map((s) => s.trim());
};

/** Bấm tab và đợi URL đổi; thử lại cả cặp (bấm → URL) vì bấm trước lúc hydrate đôi khi không điều hướng. */
async function moTab(page: Page, ten: string, re: RegExp): Promise<void> {
  await expect(async () => {
    await tabNav(page).getByRole("link", { name: ten }).click();
    await expect(page).toHaveURL(re, { timeout: 5_000 });
  }).toPass({ timeout: 30_000 });
}

async function dangNhapVoi(browser: Browser, tk: TaiKhoanThu): Promise<{ ctx: BrowserContext; page: Page }> {
  const ctx = await browser.newContext({ baseURL: test.info().project.use.baseURL, locale: "vi-VN" });
  const page = await ctx.newPage();
  await page.goto("/login");
  await page.locator('input[name="username"]').fill(tk.email);
  await page.locator('input[name="password"]').fill(tk.matKhau);
  await page.getByRole("button", { name: "Đăng nhập" }).click();
  await expect(page).not.toHaveURL(/\/login/, { timeout: 30_000 });
  return { ctx, page };
}

const laPostAdjust = (r: Request): boolean =>
  r.method() === "POST" && new URL(r.url()).pathname === "/api/proxy/v1/loyalty/adjust";

test.describe("⑩ Điểm thưởng — admin", () => {
  test("TC-FE-01 · 4 tab hiển thị đủ và mỗi tab render nội dung (không lỗi)", async ({ page }) => {
    await dangNhap(page);
    await page.goto(duongLoy());
    await expect(page.getByRole("heading", { name: "Điểm thưởng", level: 1 })).toBeVisible();
    expect(await tenCacTab(page)).toEqual(["Tra cứu tài khoản", "Đối soát", "Điều chỉnh", "Chờ duyệt"]);

    await expect(page.getByTestId("loyalty-lookup-intro")).toBeVisible();

    await moTab(page, "Đối soát", /tab=reconciliation/);
    await expect(page.getByTestId("loyalty-reconciliation")).toBeVisible();
    await expect(page.getByTestId("loyalty-error")).toHaveCount(0);

    await moTab(page, "Điều chỉnh", /tab=adjust/);
    await expect(page.getByTestId("loyalty-adjust-form")).toBeVisible();

    await moTab(page, "Chờ duyệt", /tab=pending/);
    await expect(page.getByTestId("loyalty-pending")).toBeVisible();
    await expect(page.getByTestId("loyalty-error")).toHaveCount(0);
  });

  test("TC-FE-02 · BR-019 · TC-59 (b) · mã khách KHÔNG tồn tại (API trả Loyalty:0004) ⇒ 'không tìm thấy khách' (cảnh báo), KHÔNG rỗng, KHÔNG lỗi đỏ, KHÔNG nút Thử lại", async ({ page }) => {
    await dangNhap(page);
    await page.goto(duongLoy(`?tab=lookup&customerId=${KHACH_KHONG_CO_TK}`));
    const canhBao = page.getByTestId("loyalty-customer-not-found");
    await expect(canhBao).toBeVisible();
    await expect(canhBao).toContainText("Không tìm thấy khách hàng với mã này");
    // `0004` ≠ rỗng (D-503 Q4): không được hiện trạng thái "chưa có tài khoản — bình thường".
    await expect(page.getByTestId("loyalty-account-empty")).toHaveCount(0);
    await expect(page.getByText("Đây là bình thường, không phải lỗi", { exact: false })).toHaveCount(0);
    // Không phải lỗi tải: không khối `loyalty-error`, không nút "Thử lại" (thử lại không đổi kết quả).
    await expect(page.getByTestId("loyalty-error")).toHaveCount(0);
    await expect(page.getByRole("button", { name: "Thử lại" })).toHaveCount(0);
    await expect(page.getByTestId("loyalty-account")).toHaveCount(0);
  });

  test("TC-59 (c) · BR-019 · khách CÓ THẬT chưa có tài khoản điểm (balance 200 hasAccount=false) ⇒ trạng thái rỗng bình thường, KHÔNG 'không tìm thấy'", async ({ page }) => {
    const khachChuaCoTk = taoKhach(`${RUN}vo`); // dòng CusCustomers thật, 0 điều chỉnh ⇒ 0 tài khoản điểm
    await dangNhap(page);
    await page.goto(duongLoy(`?tab=lookup&customerId=${khachChuaCoTk}`));
    await expect(page.getByTestId("loyalty-account-empty")).toBeVisible();
    await expect(page.getByText("Đây là bình thường, không phải lỗi", { exact: false })).toBeVisible();
    await expect(page.getByTestId("loyalty-customer-not-found")).toHaveCount(0);
    await expect(page.getByTestId("loyalty-error")).toHaveCount(0);
    await expect(page.getByTestId("loyalty-account")).toHaveCount(0);
    // Tab Tra cứu đọc API ở server (RSC) ⇒ không quan sát được ở trình duyệt; khẳng định bằng KẾT QUẢ HIỂN THỊ.
  });

  test("TC-FE-03 · GUID sai định dạng: lỗi tại chỗ trong form, không gọi API (không có thẻ tài khoản/lỗi)", async ({ page }) => {
    await dangNhap(page);
    await page.goto(duongLoy("?tab=lookup&customerId=khong-phai-guid"));
    await expect(page.getByText("Mã khách hàng không hợp lệ", { exact: false }).first()).toBeVisible();
    await expect(page.getByTestId("loyalty-account")).toHaveCount(0);
    await expect(page.getByTestId("loyalty-account-empty")).toHaveCount(0);
    await expect(page.getByTestId("loyalty-error")).toHaveCount(0);
  });

  test("TC-FE-04 · BR-024 · điều chỉnh BẮT BUỘC reason + ticketId: thiếu thì báo lỗi tại chỗ và 0 request POST adjust", async ({ page }) => {
    await dangNhap(page);
    await page.goto(duongLoy("?tab=adjust"));
    const posts: string[] = [];
    page.on("request", (r) => {
      if (laPostAdjust(r)) posts.push(r.url());
    });

    // ① form trống ⇒ cả 4 trường báo lỗi
    await page.getByRole("button", { name: "Gửi điều chỉnh" }).click();
    await expect(page.getByText("Nhập mã khách hàng.")).toBeVisible();
    await expect(page.getByText("Nhập số điểm.")).toBeVisible();
    await expect(page.getByText("Nhập lý do điều chỉnh.")).toBeVisible();
    await expect(page.getByText("Nhập mã phiếu hỗ trợ.")).toBeVisible();

    // ② có khách + số điểm nhưng lý do toàn khoảng trắng + thiếu mã phiếu ⇒ vẫn chặn
    await page.locator("#loy-adj-customer").fill(khachId);
    await page.locator("#loy-adj-amount").fill("50");
    await page.locator("#loy-adj-reason").fill("   ");
    await page.getByRole("button", { name: "Gửi điều chỉnh" }).click();
    await expect(page.getByText("Nhập lý do điều chỉnh.")).toBeVisible();
    await expect(page.getByText("Nhập mã phiếu hỗ trợ.")).toBeVisible();
    await expect(page.getByText("Nhập mã khách hàng.")).toHaveCount(0);

    // ③ số điểm 0 ⇒ không hợp lệ
    await page.locator("#loy-adj-amount").fill("0");
    await page.locator("#loy-adj-reason").fill("co ly do");
    await page.locator("#loy-adj-ticket").fill(TICKET);
    await page.getByRole("button", { name: "Gửi điều chỉnh" }).click();
    await expect(page.getByText("Số điểm phải khác 0 và tối đa 2 số lẻ.")).toBeVisible();

    expect(posts, `đã có POST adjust dù form không hợp lệ: ${posts.join(",")}`).toHaveLength(0);
  });

  test("TC-FE-05 · BR-013 · chống bấm lặp: nhấp đúp 'Gửi điều chỉnh' chỉ gửi ĐÚNG 1 request, nút bị khoá khi đang gửi", async ({ page }) => {
    await dangNhap(page);
    await page.goto(duongLoy("?tab=adjust"));
    let dem = 0;
    await page.route("**/api/proxy/v1/loyalty/adjust", async (route) => {
      dem += 1;
      await new Promise((r) => setTimeout(r, 800));
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ id: crypto.randomUUID(), customerId: khachId, amount: 50, status: "PendingApproval" }),
      });
    });
    await page.locator("#loy-adj-customer").fill(khachId);
    await page.locator("#loy-adj-amount").fill("50");
    await page.locator("#loy-adj-ticket").fill(`${TICKET}-DUP`);
    await page.locator("#loy-adj-reason").fill("thu bam lap");

    const nut = page.getByRole("button", { name: /Gửi điều chỉnh|Đang gửi/ });
    await nut.dblclick();
    await expect(page.getByTestId("loyalty-adjust-result")).toBeVisible();
    expect(dem, "nhấp đúp phải chỉ gửi 1 request").toBe(1);
  });

  test("TC-FE-06 · BR-011 · 403 từ máy chủ hiện thông điệp quyền, không hiện kết quả thành công", async ({ page }) => {
    await dangNhap(page);
    await page.goto(duongLoy("?tab=adjust"));
    await page.route("**/api/proxy/v1/loyalty/adjust", (route) =>
      route.fulfill({ status: 403, contentType: "application/json", body: JSON.stringify({ error: { code: "Volo.Authorization:010001" } }) }),
    );
    await page.locator("#loy-adj-customer").fill(khachId);
    await page.locator("#loy-adj-amount").fill("50");
    await page.locator("#loy-adj-ticket").fill(`${TICKET}-403`);
    await page.locator("#loy-adj-reason").fill("thu 403");
    await page.getByRole("button", { name: "Gửi điều chỉnh" }).click();
    await expect(page.getByTestId("loyalty-adjust-error")).toContainText("Bạn không có quyền thực hiện thao tác này");
    await expect(page.getByTestId("loyalty-adjust-result")).toHaveCount(0);
  });

  test("TC-FE-07 · BR-024 · điều chỉnh THẬT qua BFF: ngưỡng trống ⇒ PendingApproval; hiện ở 'Chờ duyệt' kèm nút; 'Từ chối' thiếu lý do ⇒ nút xác nhận khoá, 0 request", async ({ page }) => {
    await dangNhap(page);
    await page.goto(duongLoy(`?tab=adjust&customerId=${khachId}`));
    const phanHoi = page.waitForResponse((r) => laPostAdjust(r.request()));
    await page.locator("#loy-adj-amount").fill("120,5");
    await page.locator("#loy-adj-ticket").fill(TICKET);
    await page.locator("#loy-adj-reason").fill("e2e dieu chinh that");
    await page.getByRole("button", { name: "Gửi điều chỉnh" }).click();
    const res = await phanHoi;
    console.log(`HTTP STATUS POST adjust = ${res.status()}`);
    expect(res.status(), await res.text()).toBe(200);
    await expect(page.getByTestId("loyalty-adjust-result")).toContainText("đang chờ duyệt");

    // Yêu cầu thứ hai (để TC-FE-11 thử "Từ chối") — cũng đi qua BFF thật
    const hai = await page.request.post("/api/proxy/v1/loyalty/adjust", {
      data: { customerId: khachId, amount: -7, reason: "e2e se tu choi", ticketId: TICKET_TU_CHOI },
    });
    console.log(`HTTP STATUS POST adjust (yeu cau 2) = ${hai.status()}`);
    expect(hai.status(), await hai.text()).toBe(200);

    await page.goto(duongLoy("?tab=pending"));
    const dong = page.getByRole("row").filter({ hasText: TICKET });
    await expect(dong).toHaveCount(1);
    await expect(dong).toContainText("Chờ duyệt");
    await expect(dong.getByRole("button", { name: "Duyệt" })).toBeVisible();
    await expect(dong.getByRole("button", { name: "Từ chối" })).toBeVisible();

    // Từ chối KHÔNG lý do ⇒ chặn tại client, 0 request reject
    let reject = 0;
    page.on("request", (r) => {
      if (r.method() === "POST" && /\/loyalty\/adjustments\/[^/]+\/reject$/.test(new URL(r.url()).pathname)) reject += 1;
    });
    await dong.getByRole("button", { name: "Từ chối" }).click();
    await expect(page.getByRole("dialog").getByText("Lý do từ chối")).toBeVisible();
    await expect(page.getByTestId("loyalty-decision-confirm")).toBeDisabled();
    await page.getByLabel("Lý do từ chối").fill("   ");
    await expect(page.getByTestId("loyalty-decision-confirm")).toBeDisabled();
    await page.getByLabel("Lý do từ chối").fill("co ly do");
    await expect(page.getByTestId("loyalty-decision-confirm")).toBeEnabled();
    expect(reject, "Từ chối thiếu lý do không được gửi request").toBe(0);
  });
});

test.describe("⑩ Điểm thưởng — ma trận quyền thật (D-502 Q4)", () => {
  test("TC-FE-08 · BR-011 · không quyền Loyalty.View ⇒ trang từ chối, không có tab nào", async ({ browser }) => {
    const { ctx, page } = await dangNhapVoi(browser, nguoi.khongQuyen);
    try {
      await page.goto(duongLoy());
      await expect(page.getByTestId("loyalty-denied")).toBeVisible();
      await expect(page.getByText("Bạn không có quyền xem điểm thưởng.")).toBeVisible();
      await expect(tabNav(page)).toHaveCount(0);
    } finally {
      await ctx.close();
    }
  });

  test("TC-FE-09 · BR-011 · chỉ View ⇒ chỉ 2 tab đọc; vào thẳng ?tab=pending/adjust vẫn không thấy tab đó", async ({ browser }) => {
    const { ctx, page } = await dangNhapVoi(browser, nguoi.chiXem);
    try {
      await page.goto(duongLoy());
      expect(await tenCacTab(page)).toEqual(["Tra cứu tài khoản", "Đối soát"]);
      for (const t of ["pending", "adjust"]) {
        await page.goto(duongLoy(`?tab=${t}`));
        expect(await tenCacTab(page)).toEqual(["Tra cứu tài khoản", "Đối soát"]);
        await expect(page.getByTestId("loyalty-pending")).toHaveCount(0);
        await expect(page.getByTestId("loyalty-adjust")).toHaveCount(0);
      }
    } finally {
      await ctx.close();
    }
  });

  test("TC-FE-10 · BR-011/BR-024 · View+Adjust ⇒ thấy danh sách chờ duyệt NHƯNG không có nút Duyệt/Từ chối", async ({ browser }) => {
    const { ctx, page } = await dangNhapVoi(browser, nguoi.xemVaSua);
    try {
      await page.goto(duongLoy("?tab=pending"));
      expect(await tenCacTab(page)).toEqual(["Tra cứu tài khoản", "Đối soát", "Điều chỉnh", "Chờ duyệt"]);
      const dong = page.getByRole("row").filter({ hasText: TICKET });
      await expect(dong).toHaveCount(1);
      await expect(dong.getByRole("button", { name: "Duyệt" })).toHaveCount(0);
      await expect(dong.getByRole("button", { name: "Từ chối" })).toHaveCount(0);
    } finally {
      await ctx.close();
    }
  });

  test("TC-FE-11 · BR-011/BR-024 · View+Adjust+Approve ⇒ danh sách + nút Duyệt/Từ chối; duyệt (200) + từ chối có lý do (200)", async ({ browser }) => {
    const { ctx, page } = await dangNhapVoi(browser, nguoi.dayDu);
    try {
      await page.goto(duongLoy("?tab=pending"));
      const dong = page.getByRole("row").filter({ hasText: TICKET });
      await expect(dong.getByRole("button", { name: "Duyệt" })).toBeVisible();
      await expect(dong.getByRole("button", { name: "Từ chối" })).toBeVisible();

      await dong.getByRole("button", { name: "Duyệt" }).click();
      const pd = page.waitForResponse((r) => r.request().method() === "POST" && /\/loyalty\/adjustments\/[^/]+\/approve$/.test(new URL(r.url()).pathname));
      await page.getByTestId("loyalty-decision-confirm").click();
      const kq = await pd;
      console.log(`HTTP STATUS POST approve (nguoi khac) = ${kq.status()}`);
      expect(kq.status(), await kq.text()).toBe(200);
      await expect(page.getByTestId("loyalty-pending-done")).toContainText("Đã duyệt yêu cầu.");

      // Từ chối yêu cầu còn lại, CÓ lý do ⇒ 200
      await page.goto(duongLoy("?tab=pending"));
      const dongRej = page.getByRole("row").filter({ hasText: TICKET_TU_CHOI });
      await dongRej.getByRole("button", { name: "Từ chối" }).click();
      await page.getByLabel("Lý do từ chối").fill("e2e: khong hop le");
      const pr = page.waitForResponse((r) => r.request().method() === "POST" && /\/loyalty\/adjustments\/[^/]+\/reject$/.test(new URL(r.url()).pathname));
      await page.getByTestId("loyalty-decision-confirm").click();
      const kr = await pr;
      console.log(`HTTP STATUS POST reject = ${kr.status()}`);
      expect(kr.status(), await kr.text()).toBe(200);
      await expect(page.getByTestId("loyalty-pending-done")).toContainText("Đã từ chối yêu cầu.");
    } finally {
      await ctx.close();
    }
  });

  test("TC-FE-12 · BR-011 · chỉ View+Approve (thiếu Adjust) ⇒ tab Chờ duyệt báo thiếu quyền đọc, không có bảng; không có tab Điều chỉnh", async ({ browser }) => {
    const { ctx, page } = await dangNhapVoi(browser, nguoi.xemVaDuyet);
    try {
      await page.goto(duongLoy("?tab=pending"));
      expect(await tenCacTab(page)).toEqual(["Tra cứu tài khoản", "Đối soát", "Chờ duyệt"]);
      await expect(page.getByTestId("loyalty-pending-denied")).toContainText("Thiếu quyền xem danh sách yêu cầu");
      await expect(page.getByTestId("loyalty-pending")).toHaveCount(0);
    } finally {
      await ctx.close();
    }
  });

  test("TC-FE-13 · BR-011 · HTTP thật: chỉ View ⇒ POST adjust = 403; View+Adjust ⇒ POST approve = 403; chưa đăng nhập ⇒ 401", async ({ browser }) => {
    const a = await dangNhapVoi(browser, nguoi.chiXem);
    try {
      const r = await a.page.request.post("/api/proxy/v1/loyalty/adjust", {
        data: { customerId: khachId, amount: 10, reason: "x", ticketId: `${TICKET}-403real` },
      });
      console.log(`HTTP STATUS POST adjust (chi View) = ${r.status()}`);
      expect(r.status()).toBe(403);
    } finally {
      await a.ctx.close();
    }
    const b = await dangNhapVoi(browser, nguoi.xemVaSua);
    try {
      const r = await b.page.request.post(`/api/proxy/v1/loyalty/adjustments/${crypto.randomUUID()}/approve`);
      console.log(`HTTP STATUS POST approve (View+Adjust) = ${r.status()}`);
      expect(r.status()).toBe(403);
    } finally {
      await b.ctx.close();
    }
    const c = await browser.newContext({ baseURL: test.info().project.use.baseURL });
    try {
      const r = await c.request.post("/api/proxy/v1/loyalty/adjust", {
        data: { customerId: khachId, amount: 10, reason: "x", ticketId: `${TICKET}-401` },
      });
      console.log(`HTTP STATUS POST adjust (chua dang nhap) = ${r.status()}`);
      expect(r.status()).toBe(401);
    } finally {
      await c.close();
    }
  });
});
