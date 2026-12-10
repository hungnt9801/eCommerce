/**
 * `WEB-001` §14.1 — đổi mật khẩu lần đầu qua **BFF thật + Host thật + trình duyệt thật**:
 * `TC-07`, `TC-24` (a)(b2)(c), `TC-25` (a)(c), `TC-26`, `TC-27`, và `BR-WEB-001-009` ở màn đăng nhập.
 *
 * Độc lập với chuỗi 8 luồng bán hàng: dùng tài khoản thử riêng (`support/tai-khoan-thu.ts`) và một BFF riêng
 * đứng sau proxy trước Host (`support/bff-rieng.ts`). Không đụng tài khoản `admin`.
 */
import { expect, test, type Page, type Request } from "@playwright/test";
import { moBffRieng, type BffRieng } from "../support/bff-rieng";
import { API, BUSINESS, OAUTH_CLIENT_ID, OAUTH_CLIENT_SECRET, OAUTH_SCOPE } from "../support/env";
import { coBuocDoi, datCoBuocDoi, ngauNhien, taoTaiKhoanThu, xoaTaiKhoanThu } from "../support/tai-khoan-thu";

const COOKIE_TOKEN = "ecommerce.pwchange";
const THONG_DIEP_HET_HAN = "Phiên đổi mật khẩu đã hết hạn. Vui lòng đăng nhập lại.";

let bff: BffRieng;

test.beforeAll(async () => {
  bff = await moBffRieng();
});
test.beforeEach(() => bff.lamSach());
test.afterAll(async () => {
  await bff?.dong();
  xoaTaiKhoanThu("tc");
});

async function dangNhap(page: Page, email: string, matKhau: string, query = ""): Promise<void> {
  await page.goto(`${bff.url}/login${query}`);
  await page.locator('input[name="username"]').fill(email);
  await page.locator('input[name="password"]').fill(matKhau);
  await page.getByRole("button", { name: "Đăng nhập" }).click();
}

async function dienDoiMatKhau(page: Page, hienTai: string, moi: string, xacNhan = moi): Promise<void> {
  await page.locator('input[name="currentPassword"]').fill(hienTai);
  await page.locator('input[name="newPassword"]').fill(moi);
  await page.locator('input[name="confirmPassword"]').fill(xacNhan);
}

const nutDoi = (page: Page) => page.getByRole("button", { name: /Đổi mật khẩu|Đang đổi mật khẩu/ });

/** POST của server action đổi mật khẩu. */
const laPostDoi = (r: Request) => r.method() === "POST" && new URL(r.url()).pathname === "/login/change-password";

async function bamDoiVaLayPhanHoi(page: Page) {
  const cho = page.waitForResponse((r) => laPostDoi(r.request()));
  await nutDoi(page).click();
  const phanHoi = await cho;
  return { request: phanHoi.request(), setCookie: (await phanHoi.allHeaders())["set-cookie"] ?? "" };
}

const cacCookie = async (page: Page) => page.context().cookies();
const cookiePhien = async (page: Page) => (await cacCookie(page)).filter((c) => c.name.includes("session-token"));
const cookieToken = async (page: Page) => (await cacCookie(page)).filter((c) => c.name === COOKIE_TOKEN);

function khangDinhXoaCookieToken(setCookie: string): void {
  const dong = setCookie.split("\n").filter((d) => d.startsWith(`${COOKIE_TOKEN}=;`));
  expect(dong, `Set-Cookie: ${setCookie}`).toHaveLength(1);
  expect(dong[0]).toContain("Path=/login/change-password");
  expect(dong[0]).toContain("Max-Age=0");
}

/** Grant `password` gọi **thẳng Host** (không qua BFF) — để đo mật khẩu/cờ sau khi đi luồng. */
async function grantTaiHost(email: string, matKhau: string) {
  const res = await fetch(`${API}/connect/token`, {
    method: "POST",
    headers: { "Content-Type": "application/x-www-form-urlencoded" },
    body: new URLSearchParams({
      grant_type: "password",
      username: email,
      password: matKhau,
      client_id: OAUTH_CLIENT_ID,
      client_secret: OAUTH_CLIENT_SECRET,
      scope: OAUTH_SCOPE,
    }),
  });
  return { status: res.status, body: (await res.json()) as Record<string, unknown> };
}

const loiGoiDoi = () => bff.loiGoi.filter((l) => l.doiMatKhau);
const demDong = (mau: string) => bff.log().split(/\r?\n/).filter((d) => d.includes(mau)).length;

/** Gửi lại đúng request server action đã bắt được; `suaThan` đổi ô trong body, `cookie` ép header Cookie. */
async function guiLai(
  page: Page,
  goc: Request,
  opts: { truong?: Record<string, string>; cookie?: string } = {},
) {
  const headers = await goc.allHeaders();
  for (const k of Object.keys(headers)) {
    if (k.startsWith(":") || k === "cookie" || k === "content-length") delete headers[k];
  }
  if (opts.cookie !== undefined) headers.cookie = opts.cookie;

  let than = goc.postData() ?? "";
  for (const [ten, giaTri] of Object.entries(opts.truong ?? {})) {
    const mau = new RegExp(`(name="[^"]*${ten}"\\r\\n\\r\\n)[^\\r]*`);
    expect(than).toMatch(mau);
    than = than.replace(mau, `$1${giaTri}`);
  }

  const res = await page.context().request.post(goc.url(), { headers, data: than, maxRedirects: 0 });
  const h = res.headers();
  return { status: res.status(), dich: h["x-action-redirect"] ?? h["location"] ?? "" };
}

test.describe("TC-07 — cờ buộc đổi mật khẩu chặn mọi route khác (BR-WEB-001-011)", () => {
  test("mật khẩu đúng ⇒ màn đổi mật khẩu, 0 cookie phiên, route nghiệp vụ về /login", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc07a" });

    await dangNhap(page, tk.email, tk.matKhau);

    await expect(page).toHaveURL(`${bff.url}/login/change-password`);
    await expect(page.locator('input[type="password"]')).toHaveCount(3);
    expect(await cookiePhien(page)).toEqual([]);
    const giu = await cookieToken(page);
    expect(giu).toHaveLength(1);
    expect(giu[0]).toMatchObject({ httpOnly: true, sameSite: "Strict", path: "/login/change-password" });

    for (const duong of [`/${BUSINESS}`, `/${BUSINESS}/product/item`, `/${BUSINESS}/pos/bill`]) {
      await page.goto(`${bff.url}${duong}`);
      await expect(page).toHaveURL(new RegExp(`^${bff.url}/login(\\?|$)`));
    }
    expect(await cookiePhien(page)).toEqual([]);
  });

  test("Host trả body thiếu token (giả lập) ⇒ eCommerce:Web:0024, vẫn 0 phiên", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc07b" });
    bff.cheDo("bo-token");

    await dangNhap(page, tk.email, tk.matKhau);

    await expect(page).toHaveURL(`${bff.url}/login?error=pwchange-contact`);
    await expect(page.getByText("Tài khoản cần đổi mật khẩu. Vui lòng liên hệ quản trị.")).toBeVisible();
    // Host thật có trả token; proxy là chỗ gỡ nó.
    expect(bff.loiGoi.map((l) => typeof l.body.changePasswordToken)).toEqual(["string"]);
    expect(await cookiePhien(page)).toEqual([]);
    expect(await cookieToken(page)).toEqual([]);
    await expect.poll(() => demDong("eCommerce:Web:0024")).toBe(1);

    await page.goto(`${bff.url}/${BUSINESS}`);
    await expect(page).toHaveURL(new RegExp(`^${bff.url}/login(\\?|$)`));
  });
});

test.describe("TC-24 — token sai/hết hạn ⇒ đăng nhập lại (BR-WEB-001-021)", () => {
  async function khangDinhTuChoi(page: Page, hienTai: string, email: string): Promise<void> {
    await dienDoiMatKhau(page, hienTai, `MatKhauMoi${ngauNhien()}Bb2!`);
    const { setCookie } = await bamDoiVaLayPhanHoi(page);

    await expect(page).toHaveURL(`${bff.url}/login?error=pwchange-expired`);
    await expect(page.getByText(THONG_DIEP_HET_HAN)).toBeVisible();
    khangDinhXoaCookieToken(setCookie);
    expect(await cookieToken(page)).toEqual([]);
    // Đúng một lời gọi đổi (không tự thử lại), và chính Host thật từ chối.
    expect(loiGoiDoi()).toHaveLength(1);
    expect(loiGoiDoi()[0]).toMatchObject({
      status: 400,
      body: { error: "invalid_grant", error_description: "Invalid authenticator code!" },
    });
    await expect.poll(() => demDong("eCommerce:Web:0020 status=400")).toBe(1);
    expect(coBuocDoi(email)).toBe(true);
  }

  test("(a) token bị sửa 1 ký tự trong JWE hợp lệ", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc24a" });
    bff.cheDo("sua-token");
    await dangNhap(page, tk.email, tk.matKhau);
    await expect(page).toHaveURL(`${bff.url}/login/change-password`);
    bff.cheDo("thang");

    await khangDinhTuChoi(page, tk.matKhau, tk.email);
  });

  test("(b2) JWE còn hạn nhưng Host từ chối token (đã bị thu hồi bởi lần cấp sau)", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc24b" });
    await dangNhap(page, tk.email, tk.matKhau);
    await expect(page).toHaveURL(`${bff.url}/login/change-password`);
    // Cấp token mới thẳng tại Host ⇒ token BFF đang giữ mất hiệu lực (`WEB-001` §100.2).
    expect(typeof (await grantTaiHost(tk.email, tk.matKhau)).body.changePasswordToken).toBe("string");

    await khangDinhTuChoi(page, tk.matKhau, tk.email);
  });

  test("(c) không có token, mở thẳng URL ⇒ /login, không form, không log 0020", async ({ page }) => {
    await page.goto(`${bff.url}/login/change-password`);

    await expect(page).toHaveURL(`${bff.url}/login?error=pwchange-expired`);
    await expect(page.getByText(THONG_DIEP_HET_HAN)).toBeVisible();
    await expect(page.getByTestId("change-password-form")).toHaveCount(0);
    await expect(page.locator('input[name="newPassword"]')).toHaveCount(0);
    expect(bff.loiGoi).toHaveLength(0);
    expect(demDong("eCommerce:Web:0020")).toBe(0);
  });
});

test.describe("TC-25 — mật khẩu vi phạm chính sách (BR-WEB-001-022, BR-WEB-001-021)", () => {
  test("(a) 0021 + lý do nguyên văn, lỗi kết thúc; (c) gửi lại ⇒ 0020, 0 lời gọi Host", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc25" });
    await dangNhap(page, tk.email, tk.matKhau);
    await expect(page).toHaveURL(`${bff.url}/login/change-password`);

    await dienDoiMatKhau(page, tk.matKhau, "a");
    const { request, setCookie } = await bamDoiVaLayPhanHoi(page);

    expect(loiGoiDoi()).toHaveLength(1);
    const lyDo = loiGoiDoi()[0].body.error_description;
    expect(loiGoiDoi()[0]).toMatchObject({ status: 400, body: { error: "invalid_grant" } });
    expect(typeof lyDo === "string" && lyDo.length > 0).toBe(true);

    const canhBao = page.getByRole("alert").filter({ hasText: "Mật khẩu mới chưa đạt yêu cầu:" });
    await expect(canhBao.getByText(lyDo as string, { exact: true })).toBeVisible();
    await expect(canhBao).toContainText("Mật khẩu chưa được đổi. Vui lòng đăng nhập lại để thử lại.");
    await expect(page.locator('input[type="password"]')).toHaveCount(0);
    await expect(page.locator("form")).toHaveCount(0);
    await expect(page.getByRole("button", { name: "Đổi mật khẩu" })).toHaveCount(0);
    await expect(page.locator("main a")).toHaveCount(1);
    await expect(page.getByRole("link", { name: "Đăng nhập lại" })).toHaveAttribute("href", "/login");
    khangDinhXoaCookieToken(setCookie);
    expect(await cookieToken(page)).toEqual([]);
    // Mật khẩu cũ vẫn đúng và vẫn bị buộc đổi.
    const cu = await grantTaiHost(tk.email, tk.matKhau);
    expect(cu.status).toBe(400);
    expect(typeof cu.body.changePasswordToken).toBe("string");

    // (c) — cùng phiên trình duyệt, gửi lại server action với mật khẩu mới hợp lệ.
    bff.lamSach();
    const hopLe = `MatKhauMoi${ngauNhien()}Bb2!`;
    const lai = await guiLai(page, request, { truong: { newPassword: hopLe, confirmPassword: hopLe } });

    expect(lai.dich).toContain("/login?error=pwchange-expired");
    expect(bff.loiGoi).toHaveLength(0);
    await expect.poll(() => demDong("eCommerce:Web:0020 source=action-no-token")).toBe(1);
    expect(bff.log()).not.toContain(hopLe);
    expect(bff.log()).not.toContain(tk.matKhau);
    expect((await grantTaiHost(tk.email, hopLe)).body.access_token).toBeUndefined();
  });
});

test.describe("TC-26 — bấm lặp không đổi mật khẩu hai lần (BR-WEB-001-023)", () => {
  test("(a) bấm nhanh hai lần ⇒ nút khoá, đúng 1 request", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc26a" });
    await dangNhap(page, tk.email, tk.matKhau);
    await expect(page).toHaveURL(`${bff.url}/login/change-password`);
    bff.cheDo("tre");
    let soPost = 0;
    page.on("request", (r) => {
      if (laPostDoi(r)) soPost += 1;
    });

    const moi = `MatKhauMoi${ngauNhien()}Bb2!`;
    await dienDoiMatKhau(page, tk.matKhau, moi);
    await nutDoi(page).dblclick();

    await expect(nutDoi(page)).toBeDisabled({ timeout: 1000 });
    await expect(nutDoi(page)).toHaveText(/Đang đổi mật khẩu…/, { timeout: 1000 });
    await expect(page.locator('input[name="newPassword"]')).toHaveAttribute("readonly", "");
    await nutDoi(page).click({ force: true });

    await expect(page).toHaveURL(`${bff.url}/login?notice=password-changed`);
    // Chờ thêm quá một nhịp trễ: một request xếp hàng sau request đầu sẽ lộ ra ở đây.
    await page.waitForTimeout(2500);
    expect(soPost).toBe(1);
    expect(loiGoiDoi()).toHaveLength(1);
    expect(typeof (await grantTaiHost(tk.email, moi)).body.access_token).toBe("string");
  });

  test("(b) gửi lại cùng token sau khi đã đổi ⇒ 0020, mật khẩu giữ giá trị lần một", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc26b" });
    await dangNhap(page, tk.email, tk.matKhau);
    await expect(page).toHaveURL(`${bff.url}/login/change-password`);
    const giu = await cookieToken(page);
    expect(giu).toHaveLength(1);
    const cookieCu = `${COOKIE_TOKEN}=${giu[0].value}`;

    const lanMot = `MatKhauMot${ngauNhien()}Bb2!`;
    await dienDoiMatKhau(page, tk.matKhau, lanMot);
    const { request, setCookie } = await bamDoiVaLayPhanHoi(page);
    await expect(page).toHaveURL(`${bff.url}/login?notice=password-changed`);
    await expect(page.getByText("Đã đổi mật khẩu, vui lòng đăng nhập lại.")).toBeVisible();
    khangDinhXoaCookieToken(setCookie);
    expect(await cookiePhien(page)).toEqual([]);
    expect(coBuocDoi(tk.email)).toBe(false);
    const token = loiGoiDoi()[0].params.get("ChangePasswordToken");

    // Gửi lại đúng request đó (trình duyệt không còn cookie token).
    bff.lamSach();
    expect((await guiLai(page, request)).dich).toContain("/login?error=pwchange-expired");
    expect(bff.loiGoi).toHaveLength(0);

    // Kẻ giữ bản sao cookie: cùng token tới Host. Bật lại cờ để Host thật sự xét token (§100.2).
    datCoBuocDoi(tk.email, true);
    const lanHai = `MatKhauHai${ngauNhien()}Cc3!`;
    const lai = await guiLai(page, request, {
      cookie: cookieCu,
      truong: { currentPassword: lanMot, newPassword: lanHai, confirmPassword: lanHai },
    });

    expect(lai.dich).toContain("/login?error=pwchange-expired");
    expect(loiGoiDoi()).toHaveLength(1);
    expect(loiGoiDoi()[0].params.get("ChangePasswordToken")).toBe(token);
    expect(loiGoiDoi()[0].body.error_description).toBe("Invalid authenticator code!");
    await expect.poll(() => demDong("eCommerce:Web:0020 status=400")).toBe(1);

    datCoBuocDoi(tk.email, false);
    expect(typeof (await grantTaiHost(tk.email, lanMot)).body.access_token).toBe("string");
    expect((await grantTaiHost(tk.email, lanHai)).body.access_token).toBeUndefined();
  });
});

test.describe("TC-27 — không enumerate tài khoản (BR-WEB-001-024)", () => {
  test("email không tồn tại và mật khẩu sai cho cùng kết quả; màn đổi mật khẩu không mở", async ({ page }) => {
    const tk = taoTaiKhoanThu({ nhan: "tc27" });
    const ketQua: { url: string; thongDiep: string }[] = [];

    for (const [email, matKhau] of [
      [`khong_ton_tai_${ngauNhien()}@thu.invalid`, tk.matKhau],
      [tk.email, `Sai${ngauNhien()}Aa1!`],
    ]) {
      await dangNhap(page, email, matKhau);
      await expect(page).toHaveURL(/\/login\?error=/);
      ketQua.push({ url: page.url(), thongDiep: await page.locator('form [role="alert"]').innerText() });

      // (c) — thử mở màn đổi mật khẩu sau lần đăng nhập đó.
      await page.goto(`${bff.url}/login/change-password`);
      await expect(page).toHaveURL(`${bff.url}/login?error=pwchange-expired`);
      await expect(page.getByTestId("change-password-form")).toHaveCount(0);
      await expect(page.locator('form [role="alert"]')).toHaveText(THONG_DIEP_HET_HAN);
    }

    expect(ketQua[0]).toEqual({
      url: `${bff.url}/login?error=invalid&next=${encodeURIComponent(`/${BUSINESS}`)}`,
      thongDiep: "Sai email hoặc mật khẩu.",
    });
    expect(ketQua[1]).toEqual(ketQua[0]);
    expect(await cookieToken(page)).toEqual([]);
    expect(await cookiePhien(page)).toEqual([]);
  });
});

test.describe("BR-WEB-001-009 — tham số next ngoài origin bị bỏ", () => {
  for (const dich of ["https://evil.example/lay-phien", "//evil.example/lay-phien"]) {
    test(`đăng nhập với next=${dich} ⇒ ở lại origin của BFF`, async ({ page }) => {
      const tk = taoTaiKhoanThu({ nhan: "tcbr9", buocDoi: false });
      const raNgoai: string[] = [];
      await page.route(/^https?:\/\/evil\.example\//, async (route) => {
        raNgoai.push(route.request().url());
        await route.fulfill({ status: 200, body: "ngoai" });
      });

      await dangNhap(page, tk.email, tk.matKhau, `?next=${encodeURIComponent(dich)}`);

      await expect.poll(async () => (await cookiePhien(page)).length).toBeGreaterThan(0);
      await page.waitForLoadState("networkidle");
      expect(new URL(page.url()).origin).toBe(bff.url);
      expect(raNgoai).toEqual([]);
    });
  }
});
