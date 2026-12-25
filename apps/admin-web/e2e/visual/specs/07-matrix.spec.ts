/**
 * **Ma trận audit 27 route × {sáng,tối} × {`vi`,`en`} × axe** (`UI-51` / `U51-3`, `01` §18.4).
 *
 * 🔑 Mục đích: sau khi `fe` bật theme tối app-wide (`@import "@ecommerce/ui/theme.css"` +
 * `DARK_THEME_ENABLED = true`, `D-344` P2-#1/BR-17) và gỡ nốt `.nh-card` (`D-397`/`D-401`),
 * đo **cùng 27 route thật** ở 4 tổ hợp `{light,dark} × {vi,en}` để có bản đồ nợ a11y đầy đủ.
 *
 * 🔒 **KHÔNG đỏ vì vi phạm axe** (`D-333`: đây là bản đồ nợ, không phải hợp đồng "0 vi phạm").
 * Ca chỉ ĐỎ khi harness không chạy được:
 *   - axe không inject / `run` không trả mảng;
 *   - `document.documentElement[data-theme] !== theme` (theme không áp);
 *   - `document.documentElement.lang !== lang` (locale không áp — BR-02).
 * ⚠️ Thiếu 1 trong 3 điều kiện trên ⇒ số liệu `dark`/`en` **vô nghĩa** (quét nhầm giao diện sáng/vi).
 *
 * 📌 Cùng 27 route với `03-axe.spec.ts`: 19 tĩnh (`TINH`) + 8 động dùng `taoFixture()`/`duongPos`.
 * Danh sách + helper **chép** (KHÔNG import từ `*.spec.ts` — Playwright nạp mỗi spec độc lập và
 * import spec khác sẽ đăng ký trùng test).
 *
 * 📌 Kết quả ghi `e2e/visual/.run/axe-matrix-summary.json` (gitignore). Khi chạy chia nhóm bằng
 * `-g`, tệp được **merge theo `slug|theme|lang`** — không ghi đè mất lượt của nhóm trước (yêu cầu
 * của `U51-3`, vì 108 lượt quét vượt timeout công cụ ~10 phút khi chạy một lần).
 *
 * 🔒 Không mask, không `--update`, không đụng `__screenshots__`.
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Page } from "@playwright/test";
import { WEB } from "../../support/env";
import { dangNhap, duong } from "../../support/ui";
import { type Fixture, duongPos, taoFixture } from "../support/fixtures";
import { type MucAxe, duongAxe, tomTatAxe } from "../support/axe";

type Theme = "light" | "dark";
type Lang = "vi" | "en";

type ViPham = { id: string; impact: string | null; help: string; nodes: unknown[] };
type KqLuot = {
  slug: string;
  url: string;
  theme: Theme;
  lang: Lang;
  dem: Record<MucAxe, number>;
  viol: Array<{ id: string; impact: string | null; help: string; nodes: number }>;
};
type BoQua = { slug: string; url: string | null; lyDo: string };

const THEMES: Theme[] = ["light", "dark"];
const LANGS: Lang[] = ["vi", "en"];

const TEP_KQ = path.resolve(__dirname, "..", ".run", "axe-matrix-summary.json");

const ketQua: KqLuot[] = [];
const boQua: BoQua[] = [];

/** Khoá merge giữa các lần chạy chia nhóm (`-g`). */
const khoa = (r: Pick<KqLuot, "slug" | "theme" | "lang">): string => `${r.slug}|${r.theme}|${r.lang}`;

/**
 * Gọi `axe.run` trong trang đã inject `axe.min.js`; trả vi phạm thô để `tomTatAxe` đếm.
 * Giống hệt `03-axe.spec.ts` (cùng `runOnly` tags) để số liệu so được với bản đồ nợ cũ.
 */
async function quetAxe(page: Page): Promise<ReturnType<typeof tomTatAxe>> {
  await page.addScriptTag({ path: duongAxe() });

  const tho = await page.evaluate(async (): Promise<ViPham[]> => {
    const axe = (window as unknown as { axe?: { run: (ctx: Document, o: unknown) => Promise<{ violations: ViPham[] }> } })
      .axe;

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

  // Harness tự kiểm: axe PHẢI trả một mảng (kể cả rỗng) — nếu `undefined` thì inject/`evaluate` hỏng.
  expect(Array.isArray(tho), "axe.run phải trả mảng violations").toBe(true);
  return tomTatAxe(tho);
}

/** Ghi đè cookie theme + locale trên context hiện tại (server đọc ở root layout / `i18n/request.ts`). */
async function datCookie(page: Page, theme: Theme, lang: Lang): Promise<void> {
  await page.context().addCookies([
    { name: "nh-theme", value: theme, url: WEB },
    { name: "NEXT_LOCALE", value: lang, url: WEB },
  ]);
}

/** Đi + quét một route cho 4 tổ hợp; append kết quả vào `ketQua`. */
async function quetMaTran(page: Page, slug: string, url: string, coPhien: boolean): Promise<void> {
  if (coPhien) {
    // Đăng nhập MỘT lần cho cả 4 tổ hợp (đăng nhập theo `vi`/sáng mặc định).
    await dangNhap(page);
  }

  for (const theme of THEMES) {
    for (const lang of LANGS) {
      await datCookie(page, theme, lang);
      await page.goto(url);
      // Chờ mềm: POS là client component tự gọi API sau mount; polling/SSE không bao giờ "idle".
      await page.waitForLoadState("networkidle").catch(() => {});
      await page.locator("body").waitFor({ state: "visible" });

      // ── Harness BẮT BUỘC: theme + locale phải áp đúng trước khi tin số liệu axe ──
      const html = page.locator("html");
      await expect(html, `harness ${slug} [${theme}/${lang}]: data-theme phải "${theme}"`).toHaveAttribute(
        "data-theme",
        theme,
      );
      await expect(html, `harness ${slug} [${theme}/${lang}]: lang phải "${lang}"`).toHaveAttribute("lang", lang);

      const { dem, viol } = await quetAxe(page);
      ketQua.push({ slug, url, theme, lang, dem, viol });
    }
  }
}

// ─────────────────────────── 19 route TĨNH ───────────────────────────
// Cùng danh sách `03-axe.spec.ts` / `01-tinh.spec.ts` (bỏ #1 `/` vì chỉ redirect).
const TINH: Array<{ slug: string; url: string; coPhien: boolean }> = [
  { slug: "02-login", url: "/login", coPhien: false },
  { slug: "03-dashboard", url: duong(""), coPhien: true },
  { slug: "04-product-item", url: duong("/product/item"), coPhien: true },
  { slug: "05-product-inventory", url: duong("/product/inventory"), coPhien: true },
  { slug: "06-order-manage", url: duong("/order/manage"), coPhien: true },
  { slug: "08-inventory-bill", url: duong("/inventory/bill"), coPhien: true },
  { slug: "09-inventory-bill-new", url: duong("/inventory/bill/new"), coPhien: true },
  { slug: "13-pos-bill-list", url: duong("/pos/bill/list"), coPhien: true },
  { slug: "14-pos-return", url: duong("/pos/return"), coPhien: true },
  { slug: "29-order-returns", url: duong("/order/returns"), coPhien: true },
  { slug: "16-customer-list", url: duong("/customer/list"), coPhien: true },
  { slug: "18-settings-staff", url: duong("/settings/staff"), coPhien: true },
  { slug: "19-report-revenue", url: duong("/report/revenue"), coPhien: true },
  { slug: "20-report-inventory", url: duong("/report/inventory"), coPhien: true },
  { slug: "21-promotion", url: duong("/promotion"), coPhien: true },
  { slug: "22-promotion-new", url: duong("/promotion/new"), coPhien: true },
  { slug: "24-templates", url: duong("/notifications/templates"), coPhien: true },
  { slug: "25-templates-new", url: duong("/notifications/templates/new"), coPhien: true },
  { slug: "27-notifications-queue", url: duong("/notifications/queue"), coPhien: true },
  { slug: "28-notifications-batches", url: duong("/notifications/batches"), coPhien: true },
];

for (const r of TINH) {
  test(`matrix · ${r.slug}`, async ({ page }) => {
    await quetMaTran(page, r.slug, r.url, r.coPhien);
  });
}

// ─────────────────────────── 8 route ĐỘNG ───────────────────────────
// Fixture API thật — cùng nguồn `02-dong.spec.ts`/`03-axe.spec.ts`. Đơn hàng dùng ngoại lệ SQL duy nhất `D-49`.
let fixture: Fixture;

test.beforeAll(async () => {
  fixture = await taoFixture();
});

/** Một route động: dựng URL từ fixture; thiếu dữ liệu ⇒ skip + ghi `boQua` (không quét trang lỗi). */
function dong(slug: string, dungUrl: (f: Fixture) => string | null, lyDoThieu: string): void {
  test(`matrix · ${slug}`, async ({ page }) => {
    const url = fixture ? dungUrl(fixture) : null;

    if (!url) {
      const lyDo = fixture?.loi[slug] ?? lyDoThieu;
      boQua.push({ slug, url: null, lyDo });
      test.skip(true, lyDo);
      return;
    }

    await quetMaTran(page, slug, url, true);
  });
}

dong("12-pos-bill", (f) => duongPos(f), "không dựng được kho/ca cho POS");
dong(
  "07-order-detail",
  (f) => (f.order ? duong(`/order/manage/${f.order.id}`) : null),
  "không dựng được đơn seed (D-49)",
);
dong(
  "10-inventory-bill-detail",
  (f) => (f.stockBill ? duong(`/inventory/bill/${f.stockBill.id}`) : null),
  "không dựng được phiếu kho",
);
dong(
  "11-inventory-bill-print",
  (f) => (f.stockBill ? duong(`/inventory/bill/print?ids=${f.stockBill.id}`) : null),
  "không dựng được phiếu kho",
);
dong(
  "15-print-bill",
  (f) => (f.retailBill ? duong(`/print/bill/${f.retailBill.id}`) : null),
  "không dựng được hoá đơn bán lẻ",
);
dong(
  "17-customer-detail",
  (f) => (f.customer ? duong(`/customer/${f.customer.id}`) : null),
  "không dựng được khách hàng",
);
dong(
  "23-promotion-detail",
  (f) => (f.promotion ? duong(`/promotion/${f.promotion.id}`) : null),
  "không dựng được khuyến mãi",
);
dong(
  "26-template-detail",
  (f) => (f.template ? duong(`/notifications/templates/${f.template.id}`) : null),
  "không dựng được mẫu thông báo",
);

// ─────────────────────────── Ghi báo cáo (merge theo slug+theme+lang) ───────────────────────────
type BanCu = { routes?: KqLuot[]; boQua?: BoQua[] };

/** Đọc báo cáo của lượt/nhóm trước (nếu có) để merge — KHÔNG ghi đè mất lượt đã quét. */
function docBanCu(): BanCu {
  try {
    return JSON.parse(fs.readFileSync(TEP_KQ, "utf8")) as BanCu;
  } catch {
    return {};
  }
}

const THU_TU_THEME: Record<Theme, number> = { light: 0, dark: 1 };
const THU_TU_LANG: Record<Lang, number> = { vi: 0, en: 1 };

test.afterAll(() => {
  const cu = docBanCu();

  // Merge routes: lượt hiện tại thắng cùng khoá (slug|theme|lang), giữ lượt trước của nhóm khác.
  const ban = new Map<string, KqLuot>();
  for (const r of cu.routes ?? []) ban.set(khoa(r), r);
  for (const r of ketQua) ban.set(khoa(r), r);

  const routes = [...ban.values()].sort(
    (a, b) =>
      a.slug.localeCompare(b.slug) ||
      THU_TU_THEME[a.theme] - THU_TU_THEME[b.theme] ||
      THU_TU_LANG[a.lang] - THU_TU_LANG[b.lang],
  );

  // Merge bỏ qua theo slug (route bỏ qua không có 4 lượt).
  const boQuaBan = new Map<string, BoQua>();
  for (const b of cu.boQua ?? []) boQuaBan.set(b.slug, b);
  for (const b of boQua) boQuaBan.set(b.slug, b);
  const boQuaTatCa = [...boQuaBan.values()].sort((a, b) => a.slug.localeCompare(b.slug));

  // Tổng theo 4 tổ hợp + tổng P1 (critical + serious).
  const rong = (): Record<MucAxe, number> => ({ critical: 0, serious: 0, moderate: 0, minor: 0 });
  const theoToHop = {
    "light-vi": { dem: rong(), soViPham: 0, soRoute: 0 },
    "light-en": { dem: rong(), soViPham: 0, soRoute: 0 },
    "dark-vi": { dem: rong(), soViPham: 0, soRoute: 0 },
    "dark-en": { dem: rong(), soViPham: 0, soRoute: 0 },
  };
  const tongDem = rong();

  for (const r of routes) {
    const k = `${r.theme}-${r.lang}` as keyof typeof theoToHop;
    for (const muc of Object.keys(tongDem) as MucAxe[]) {
      theoToHop[k].dem[muc] += r.dem[muc];
      tongDem[muc] += r.dem[muc];
    }
    theoToHop[k].soViPham += r.viol.length;
    theoToHop[k].soRoute += 1;
  }

  const baoCao = {
    taoLuc: new Date().toISOString(),
    phamVi: "27 route (19 tĩnh + 8 động) × {light,dark} × {vi,en}",
    routes,
    boQua: boQuaTatCa,
    tong: {
      theoToHop,
      tongDem,
      p1: tongDem.critical + tongDem.serious,
      soLuot: routes.length,
      soRouteBoQua: boQuaTatCa.length,
      soLuotBoQua: boQuaTatCa.length * THEMES.length * LANGS.length,
    },
  };

  fs.mkdirSync(path.dirname(TEP_KQ), { recursive: true });
  fs.writeFileSync(TEP_KQ, `${JSON.stringify(baoCao, null, 2)}\n`, "utf8");
  console.log(`[ma-tran] ${routes.length} lượt · bỏ qua ${boQuaTatCa.length} route · ghi ${TEP_KQ}`);
  console.log(`[ma-tran] theo tổ hợp: ${JSON.stringify(theoToHop)}`);
  console.log(`[ma-tran] P1 (critical+serious)=${baoCao.tong.p1}`);
});
