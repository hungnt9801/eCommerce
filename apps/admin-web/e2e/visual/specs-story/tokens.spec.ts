/**
 * **Ảnh STORY sáng/tối/compact + axe 2 theme** — `UI-42` / `U42-3` (`docs/ui/02-token.md` §3.10, §3.11, §7).
 *
 * 🔑 Mục đích:
 *  ① Chụp story `Tokens/Catalog` (`Compare`, `Semantics` sáng/tối, `Density` comfortable/compact, `TypeScale`)
 *     ở viewport 1440×900 / dsf 1 / `animations:"disabled"` / `maxDiffPixelRatio 0.001` — ảnh `story-*.png`.
 *  ② Quét **axe-core** story `Semantics`/`Compare` ở **sáng và tối** + `Density` (compact) ⇒ ghi
 *     `.run/axe-story-summary.json` cho vai `a11y` dùng (bản đồ nợ, KHÔNG chặn đỏ).
 *
 * 📌 Theme sáng/tối + mật độ: Storybook `withThemeByDataAttribute` đặt `data-theme` mặc định `light`;
 * ta **ghi đè** `data-theme`/`data-density` trên `<html>` bằng `page.evaluate` **sau khi story render**
 * (ổn định hơn globals URL). Chờ `document.fonts.ready` + tắt transition/scrollbar để tất định.
 *
 * 📌 Story **không** nằm trong 27 ảnh sáng route (§7): ảnh tối/compact là **trạng thái mới**, chỉ có ở story.
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Page } from "@playwright/test";
import { duongAxe, tomTatAxe, type MucAxe } from "../support/axe";

const TEP_AXE = path.resolve(__dirname, "..", ".run", "axe-story-summary.json");

type Theme = "light" | "dark";
type Density = "comfortable" | "compact";

type SceneAnh = {
  slug: string;
  id: string;
  theme: Theme;
  density: Density;
  /** Chuỗi phải hiển thị để chứng minh story đã render (ca không rỗng). */
  doiChuoi: string;
};

/** Story id thật — đọc từ `packages/ui/storybook-static/index.json` (build `U42-3`). */
const SCENE_ANH: SceneAnh[] = [
  {
    slug: "story-compare",
    id: "tokens-catalog--compare",
    theme: "light",
    density: "comfortable",
    doiChuoi: "Cùng token — 2 theme, 2 mật độ",
  },
  {
    slug: "story-semantics-light",
    id: "tokens-catalog--semantics",
    theme: "light",
    density: "comfortable",
    doiChuoi: "Hành động",
  },
  {
    slug: "story-semantics-dark",
    id: "tokens-catalog--semantics",
    theme: "dark",
    density: "comfortable",
    doiChuoi: "Hành động",
  },
  {
    slug: "story-density",
    id: "tokens-catalog--density",
    theme: "light",
    density: "comfortable",
    doiChuoi: "data-density",
  },
  {
    slug: "story-typescale",
    id: "tokens-catalog--type-scale",
    theme: "light",
    density: "comfortable",
    doiChuoi: "Inter — gốc 14px",
  },
];

/** Mở một story, ép theme/density trên `<html>`, chờ render + font, tắt chuyển động/scrollbar. */
async function moStory(page: Page, id: string, theme: Theme, density: Density, doiChuoi: string): Promise<void> {
  await page.goto(`/iframe.html?id=${id}&viewMode=story`);
  await page.waitForLoadState("networkidle").catch(() => {});

  // Chờ nội dung story thật (ca không rỗng — nếu story lỗi, dòng này đỏ trước mọi phép so ảnh).
  await expect(page.getByText(doiChuoi, { exact: false }).first()).toBeVisible();

  // Ép theme/mật độ/ngôn ngữ trên `<html>` (ổn định hơn globals URL); colorScheme khớp theme.
  await page.evaluate(
    ({ theme, density }) => {
      const r = document.documentElement;
      r.setAttribute("data-theme", theme);
      r.setAttribute("data-density", density);
      r.setAttribute("lang", "vi");
      r.style.colorScheme = theme === "dark" ? "dark" : "light";
    },
    { theme, density },
  );

  await page.evaluate(async () => {
    await document.fonts.ready;
  });

  await page.addStyleTag({
    content:
      "html,body,*{scrollbar-width:none!important;transition:none!important;animation:none!important}" +
      "::-webkit-scrollbar{width:0!important;height:0!important;display:none!important}",
  });
}

// ─────────────────────────── Ảnh story ───────────────────────────
for (const s of SCENE_ANH) {
  test(`${s.slug}`, async ({ page }) => {
    await moStory(page, s.id, s.theme, s.density, s.doiChuoi);
    await expect(page).toHaveScreenshot(`${s.slug}.png`, {
      animations: "disabled",
      caret: "hide",
      fullPage: false,
    });
  });
}

// ─────────────────────────── axe 2 theme ───────────────────────────
type SceneAxe = { id: string; slug: string; theme: Theme; density: Density; doiChuoi: string };

const SCENE_AXE: SceneAxe[] = [
  { id: "tokens-catalog--semantics", slug: "semantics-sang", theme: "light", density: "comfortable", doiChuoi: "Hành động" },
  { id: "tokens-catalog--semantics", slug: "semantics-toi", theme: "dark", density: "comfortable", doiChuoi: "Hành động" },
  { id: "tokens-catalog--compare", slug: "compare-sang", theme: "light", density: "comfortable", doiChuoi: "Cùng token" },
  { id: "tokens-catalog--compare", slug: "compare-toi", theme: "dark", density: "comfortable", doiChuoi: "Cùng token" },
  { id: "tokens-catalog--density", slug: "density-compact", theme: "light", density: "compact", doiChuoi: "data-density" },
];

type ViPham = { id: string; impact: string | null; help: string; nodes: unknown[] };
type KqStory = {
  id: string;
  slug: string;
  theme: Theme;
  density: Density;
  dem: Record<MucAxe, number>;
  viol: Array<{ id: string; impact: string | null; help: string; nodes: number }>;
};

const ketQua: KqStory[] = [];

async function quetAxeStory(page: Page): Promise<ReturnType<typeof tomTatAxe>> {
  await page.addScriptTag({ path: duongAxe() });
  const tho = await page.evaluate(async (): Promise<ViPham[]> => {
    const axe = (window as unknown as { axe?: { run: (ctx: Document, o: unknown) => Promise<{ violations: ViPham[] }> } }).axe;
    if (!axe) throw new Error("axe chưa inject — addScriptTag thất bại (story harness).");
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
  expect(Array.isArray(tho), "axe.run phải trả mảng violations").toBe(true);
  return tomTatAxe(tho);
}

for (const s of SCENE_AXE) {
  test(`axe · ${s.slug}`, async ({ page }) => {
    await moStory(page, s.id, s.theme, s.density, s.doiChuoi);
    const { dem, viol } = await quetAxeStory(page);
    ketQua.push({ id: s.id, slug: s.slug, theme: s.theme, density: s.density, dem, viol });
  });
}

// ─────────────────────────── Ghi báo cáo axe ───────────────────────────
test.afterAll(() => {
  const tong: Record<MucAxe, number> = { critical: 0, serious: 0, moderate: 0, minor: 0 };
  let soViPham = 0;

  for (const r of ketQua) {
    for (const muc of Object.keys(tong) as MucAxe[]) tong[muc] += r.dem[muc];
    soViPham += r.viol.length;
  }

  const baoCao = {
    taoLuc: new Date().toISOString(),
    phamVi: "story Tokens/Catalog — Semantics/Compare sáng+tối, Density compact (axe-core 4.14.1)",
    stories: ketQua,
    tong: { dem: tong, soViPham, soRouteQuet: ketQua.length },
    boQua: [] as Array<{ slug: string; lyDo: string }>,
  };

  fs.mkdirSync(path.dirname(TEP_AXE), { recursive: true });
  fs.writeFileSync(TEP_AXE, `${JSON.stringify(baoCao, null, 2)}\n`, "utf8");
  console.log(`[axe-story] đã quét ${ketQua.length} story · TỔNG ${JSON.stringify(tong)} · vi phạm=${soViPham} · ghi ${TEP_AXE}`);
});
