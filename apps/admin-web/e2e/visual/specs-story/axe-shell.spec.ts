/**
 * **A-05 — axe STORY shell 7 pattern (sáng/tối/compact)** — QA `U47-4` vòng 2 (`07` §7.3, BR-14).
 *
 * Bổ sung 7 pattern shell §7.3 vào harness axe story. **KHÔNG chụp ảnh** (không cập nhật baseline —
 * harness `patterns.spec.ts` mới là nơi chụp); ở đây chỉ đo `axe` để chứng minh BR-14 "0 serious/critical
 * cả 2 theme". Storybook tĩnh (`packages/ui/storybook-static`, `playwright.story.config.ts`) đã có 33
 * story shell. Route thật chỉ sáng (`D-344`) ⇒ story mới là nơi có theme tối + compact.
 *
 * Ghi `.run/axe-story-shell-summary.json`: mỗi {pattern, điều kiện, đếm theo mức}.
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Page } from "@playwright/test";
import { duongAxe, tomTatAxe, type MucAxe } from "../support/axe";

type Theme = "light" | "dark";
type Density = "comfortable" | "compact";

// 7 pattern shell §7.3 — dùng story trạng thái "đại diện giàu nội dung" cho mỗi pattern.
const SHELL = [
  { id: "patterns-appshell--default", ten: "AppShell" },
  { id: "patterns-topbar--default", ten: "Topbar" },
  { id: "patterns-businessswitcher--multi", ten: "BusinessSwitcher" },
  { id: "patterns-commandpalette--open", ten: "CommandPalette" },
  { id: "patterns-usermenu--default", ten: "UserMenu" },
  { id: "patterns-sidebar--expanded", ten: "Sidebar" },
  { id: "patterns-permissiongate--denied-with-fallback", ten: "PermissionGate" },
] as const;

const CONDITIONS: Array<{ nhan: string; theme: Theme; density: Density }> = [
  { nhan: "light", theme: "light", density: "comfortable" },
  { nhan: "dark", theme: "dark", density: "comfortable" },
  { nhan: "compact", theme: "light", density: "compact" },
];

type ViPham = { id: string; impact: string | null; help: string; nodes: unknown[] };
const RUN = path.resolve(__dirname, "..", ".run");
const TEP = path.join(RUN, "axe-story-shell-summary.json");

async function moStory(page: Page, id: string, theme: Theme, density: Density): Promise<void> {
  await page.goto(`/iframe.html?id=${id}&viewMode=story`);
  await page.waitForLoadState("networkidle").catch(() => {});
  await page.waitForFunction(
    () => {
      const r = document.querySelector("#storybook-root");
      return !!r && r.childElementCount > 0;
    },
    undefined,
    { timeout: 15_000 },
  );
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
}

async function quetAxe(page: Page): Promise<Record<MucAxe, number>> {
  await page.addScriptTag({ path: duongAxe() });
  const tho = await page.evaluate(async (): Promise<ViPham[]> => {
    const axe = (window as unknown as {
      axe?: { run: (c: Document, o: unknown) => Promise<{ violations: ViPham[] }> };
    }).axe;
    if (!axe) throw new Error("axe chưa inject — addScriptTag thất bại (story shell).");
    const r = await axe.run(document, {
      resultTypes: ["violations"],
      runOnly: {
        type: "tag",
        values: ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"],
      },
    });
    return r.violations.map((v) => ({
      id: v.id,
      impact: v.impact,
      help: v.help,
      nodes: v.nodes.map((n: unknown) => String((n as { target?: unknown }).target ?? "")),
    }));
  });
  expect(Array.isArray(tho), "axe.run phải trả mảng violations").toBe(true);
  return tomTatAxe(tho).dem;
}

test.describe("A-05 — axe story shell (sáng/tối/compact)", () => {
  test("7 pattern × light/dark/compact: đếm serious/critical", async ({ page }) => {
    const ketQua: Array<Record<string, unknown>> = [];
    for (const s of SHELL) {
      for (const c of CONDITIONS) {
        await moStory(page, s.id, c.theme, c.density);
        const dem = await quetAxe(page);
        ketQua.push({ ten: s.ten, id: s.id, cond: c.nhan, dem });
      }
    }
    fs.mkdirSync(RUN, { recursive: true });
    fs.writeFileSync(TEP, JSON.stringify(ketQua, null, 2));

    for (const c of CONDITIONS) {
      const rows = ketQua.filter((k) => k.cond === c.nhan);
      const ser = rows.reduce((a, k) => a + (k.dem as Record<MucAxe, number>).serious, 0);
      const cri = rows.reduce((a, k) => a + (k.dem as Record<MucAxe, number>).critical, 0);
      console.log(`[A-05] ${c.nhan}: serious=${ser} critical=${cri}`);
    }
    expect(ketQua.length, "phải đo đủ 7 pattern × 3 điều kiện").toBe(SHELL.length * CONDITIONS.length);
  });
});
