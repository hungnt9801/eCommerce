/**
 * **Bộ ảnh `en` MỚI + axe `en`** (`UI-43` / `U43-3`, SRS `docs/ui/03-i18n.md` §7.2).
 *
 * SRS §7.2: chỉ **2** route nằm trọn trong phạm vi i18n `WP-43` (shell + login + home):
 *   - **E1** `/login` (cookie `NEXT_LOCALE=en`) — `auth.*` + `{APP_NAME} Admin`;
 *   - **E2** `/{business}` (cookie `NEXT_LOCALE=en`) — `shell.*` + `menu.*` + `dashboard.*`.
 * Ảnh mang **tiền tố `en-`** (`en-02-login.png` / `en-03-dashboard.png`) — **không** ghi đè ảnh `vi`
 * (`02-login.png` / `03-dashboard.png`).
 *
 * ⚠️ `snapshotPathTemplate` của harness chèn `{arg}` vào `__screenshots__/`, và Playwright **chuẩn hoá ký tự
 * đường dẫn `/` → `-`** trong tên snapshot ⇒ truyền `"en/02-login.png"` sẽ ra `en-02-login.png` (KHÔNG tạo được
 * thư mục con nếu không sửa `playwright.visual.config.ts` — tệp này QA **không** được sửa). Vì vậy dùng thẳng
 * tên phẳng `en-*` — vẫn là tệp RIÊNG, tuyệt đối không đụng ảnh `vi`, đúng bất biến của SRS §7.2.
 *
 * 🔒 LOCALE qua **cookie `NEXT_LOCALE`** (SRS BR-01/§3.5): KHÔNG tiền tố URL, KHÔNG middleware. Một hằng
 * duy nhất `const LOCALE_EN = "en";` — negative control `NC-U43-3-2` đột biến đúng chuỗi này (`"en"`→`"vi"`)
 * để chứng minh phép so ảnh `en` thật sự đọc locale (ảnh en đỏ khi cookie thành `vi`).
 *
 * 📌 Mỗi ca khẳng định **nội dung THẬT tiếng Anh** (không phải ca rỗng) TRƯỚC `toHaveScreenshot`;
 * `chup()` chạy GUARD CSS trên mọi ca ⇒ trang trần (CSS 404) đỏ ngay.
 *
 * 📌 Axe `en` (cho vai `a11y` đọc): quét E1 + E2, ghi `e2e/visual/.run/axe-en-summary.json` (gitignore).
 * Vi phạm axe **KHÔNG** làm đỏ ca (đây là bản đồ nợ a11y, `D-333`); ca chỉ đỏ khi axe **không chạy được**.
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Locator, type Page } from "@playwright/test";
import { dangNhap, duong } from "../../support/ui";
import { WEB } from "../../support/env";
import { chup, maskChung } from "../support/manhinh";
import { type MucAxe, duongAxe, tomTatAxe } from "../support/axe";

// 🔑 Hằng DUY NHẤT cho locale en — `NC-U43-3-2` đột biến đúng chuỗi này (`"en"` → `"vi"`) ⇒ ảnh en đỏ.
const LOCALE_EN = "en";

const TEP_AXE = path.resolve(__dirname, "..", ".run", "axe-en-summary.json");

/** Đặt cookie `NEXT_LOCALE=en` cho context hiện tại (server đọc cookie ở `i18n/request.ts`). */
async function datCookieEn(page: Page): Promise<void> {
  await page.context().addCookies([{ name: "NEXT_LOCALE", value: LOCALE_EN, url: WEB }]);
}

/**
 * Mặt nạ KPI của dashboard `en` — **cùng bố cục** với `01-tinh.spec.ts` ca `#3 dashboard`,
 * nhưng nhánh chữ `en` (`revenue7dSummary` = "total … · N documents", `card.notAggregated` = "not aggregated").
 */
function maskKpiEn(page: Page): Locator[] {
  return [
    page.locator("main .grid.grid-cols-4"),
    page.locator('main svg[role="img"]'),
    page.locator("main p b"),
    page.getByText(/^total .* documents?$|^not aggregated$/),
    // D-386 (`U49-5`): dòng mô tả + câu tổng hợp 7 ngày là nút văn bản GHÉP ngày+tiền ⇒ mask đúng 3 node
    // (cùng bố cục với `#3` trong `01-tinh.spec.ts`), không mask h1/h2/nhãn/KPI grid.
    page.locator("main .ui-page-header__description"),
    page.locator("#dashboard-revenue-chart-summary"),
    page.locator(".ui-card:has(#dashboard-revenue-chart) > div:first-child > span"),
  ];
}

// ─────────────────────────── axe `en` ───────────────────────────
type ViPham = { id: string; impact: string | null; help: string; nodes: unknown[] };
type KqRouteEn = {
  slug: string;
  url: string;
  lang: string;
  dem: Record<MucAxe, number>;
  soViPham: number;
  viol: Array<{ id: string; impact: string | null; help: string; nodes: number }>;
};

const ketQuaAxe: KqRouteEn[] = [];

/** Quét axe một route `en`; khẳng định axe **chạy được** (mảng violations) rồi ghi vào `ketQuaAxe`. */
async function quetAxeEn(page: Page, slug: string, url: string, coPhien: boolean): Promise<void> {
  if (coPhien) {
    await dangNhap(page);
  }
  await datCookieEn(page);
  await page.goto(url);
  await page.waitForLoadState("networkidle").catch(() => {});
  await page.locator("body").waitFor({ state: "visible" });

  const lang = (await page.locator("html").getAttribute("lang")) ?? "";

  await page.addScriptTag({ path: duongAxe() });
  const tho = await page.evaluate(async (): Promise<ViPham[]> => {
    const axe = (
      window as unknown as { axe?: { run: (ctx: Document, o: unknown) => Promise<{ violations: ViPham[] }> } }
    ).axe;
    if (!axe) {
      throw new Error("axe chưa được inject vào trang — addScriptTag thất bại.");
    }
    const r = await axe.run(document, {
      resultTypes: ["violations"],
      runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"] },
    });
    return r.violations.map((v) => ({
      id: v.id,
      impact: v.impact,
      help: v.help,
      nodes: v.nodes.map((n: unknown) => String((n as { target?: unknown }).target ?? "")),
    }));
  });

  // Harness tự kiểm: axe PHẢI trả một mảng (kể cả rỗng) — `undefined` nghĩa là inject/`evaluate` hỏng.
  expect(Array.isArray(tho), "axe.run phải trả mảng violations").toBe(true);
  const { dem, viol } = tomTatAxe(tho);
  ketQuaAxe.push({ slug, url, lang, dem, soViPham: viol.length, viol });
}

test.afterAll(() => {
  const tong: Record<MucAxe, number> = { critical: 0, serious: 0, moderate: 0, minor: 0 };
  let soViPham = 0;
  for (const r of ketQuaAxe) {
    for (const muc of Object.keys(tong) as MucAxe[]) {
      tong[muc] += r.dem[muc];
    }
    soViPham += r.soViPham;
  }
  const baoCao = {
    taoLuc: new Date().toISOString(),
    phamVi: "en: E1 /login + E2 /{business} (cookie NEXT_LOCALE=en)",
    routes: ketQuaAxe,
    tong: { dem: tong, soViPham, soRouteQuet: ketQuaAxe.length },
  };
  fs.mkdirSync(path.dirname(TEP_AXE), { recursive: true });
  fs.writeFileSync(TEP_AXE, `${JSON.stringify(baoCao, null, 2)}\n`, "utf8");
  console.log(`[axe-en] đã quét ${ketQuaAxe.length} route · ghi ${TEP_AXE} · tổng ${JSON.stringify(tong)}`);
});

// ─────────────────────────── Ảnh `en` + axe `en` ───────────────────────────
// LỌC THEO TỆP (`playwright test 04-i18n.spec.ts`) — KHÔNG dùng `-g "en"` vì khớp cả tiêu đề `vi` chứa inventory/revenue ⇒ có thể ghi đè ảnh vi.
test.describe("en", () => {
  test("en · E1 /login — trang đăng nhập tiếng Anh", async ({ page }) => {
    await datCookieEn(page);
    await page.goto("/login");

    // BR-02: <html lang> theo cookie.
    await expect(page.locator("html")).toHaveAttribute("lang", LOCALE_EN);
    // Nội dung THẬT tiếng Anh (auth.subtitle + auth.submit) — không phải ca rỗng.
    await expect(page.getByText("Multi-channel sales management")).toBeVisible();
    await expect(page.getByRole("button", { name: "Sign In" })).toBeVisible();

    await chup(page, "en-02-login.png", []);
  });

  test("en · E2 /{business} — dashboard tiếng Anh", async ({ page }) => {
    // Đăng nhập bằng `vi` để có phiên (form + nút bấm thật), rồi đổi cookie `en` trước khi mở dashboard.
    await dangNhap(page);
    await datCookieEn(page);
    await page.goto(duong(""));

    // BR-02 + BR-01: lang đổi theo cookie, route KHÔNG đổi.
    await expect(page.locator("html")).toHaveAttribute("lang", LOCALE_EN);
    // Nội dung THẬT tiếng Anh (dashboard.title + dashboard.revenue7d).
    await expect(page.getByRole("heading", { name: "Overview", level: 1 })).toBeVisible();
    await expect(page.getByRole("heading", { name: "Revenue (7 Days)" })).toBeVisible();
    // Nhãn KPI (dashboard.card.*) + menu (menu.item.*) — nằm trong vùng bị mask ảnh nhưng vẫn kiểm được ở DOM,
    // bảo đảm ca không "rỗng" ở phần KPI/menu (ảnh chỉ che GIÁ TRỊ, không che việc chuỗi đã dịch đúng).
    await expect(page.getByText("Revenue Today")).toBeVisible();
    await expect(page.getByText("Available Stock")).toBeVisible();
    await expect(page.getByText("Staff & Permissions")).toBeVisible();
    // BR-11/BR-13: không rò khoá thô ra UI.
    await expect(page.getByText(/^(shell|menu|dashboard|auth|common|format)\./)).toHaveCount(0);

    await chup(page, "en-03-dashboard.png", [...maskChung(page), ...maskKpiEn(page)]);
  });

  test("en · axe E1 /login", async ({ page }) => {
    await quetAxeEn(page, "en-02-login", "/login", false);
  });

  test("en · axe E2 /{business}", async ({ page }) => {
    await quetAxeEn(page, "en-03-dashboard", duong(""), true);
  });
});
