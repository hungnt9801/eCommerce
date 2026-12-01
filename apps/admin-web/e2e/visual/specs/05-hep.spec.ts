/**
 * **BR-17 — màn hẹp (UI-47, `07` §1.4/§4.3).** QA `U47-4`.
 *
 * Đo trên route thật (đăng nhập thật, build hiện tại): **≥1280 chính · 1024 không vỡ · 768 (đề xuất)**
 * — `document.scrollingElement.scrollWidth <= clientWidth` (không tràn ngang) cho mỗi màn §1.2.
 * Kèm quét `axe` mỗi route @1280, ghi đếm vào `.run/hep-summary.json` để báo cáo (0 serious/critical là đích).
 *
 * 🔒 Không đổi config/port; dùng chung `dangNhap`/`duong` (đã scope `level:1` theo `D-368` đối với heading
 * "Tổng quan" — route ở đây không assert heading nên không phụ thuộc).
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Page } from "@playwright/test";
import { dangNhap, duong } from "../../support/ui";
import { duongAxe } from "../support/axe";

const ROUTES = [
  { ten: "dashboard", p: "" },
  { ten: "inventory/bill", p: "/inventory/bill" },
  { ten: "product/inventory", p: "/product/inventory" },
  { ten: "report/inventory", p: "/report/inventory" },
];
const WIDTHS = [1280, 1024, 768];
const TEP = path.resolve(__dirname, "..", ".run", "hep-summary.json");

async function kichThuoc(page: Page) {
  return page.evaluate(() => {
    const se = document.scrollingElement as HTMLElement;
    return {
      scrollWidth: se.scrollWidth,
      clientWidth: se.clientWidth,
      bodyScrollWidth: document.body.scrollWidth,
    };
  });
}

test.describe("BR-17 — màn hẹp", () => {
  test("768/1024/1280 không tràn ngang + axe @1280", async ({ page }) => {
    await dangNhap(page);
    const ketQua: Array<Record<string, unknown>> = [];

    for (const w of WIDTHS) {
      await page.setViewportSize({ width: w, height: 800 });
      for (const r of ROUTES) {
        await page.goto(duong(r.p));
        await page.waitForLoadState("networkidle").catch(() => {});
        const kt = await kichThuoc(page);

        expect(
          kt.scrollWidth,
          `${r.ten}@${w} tràn ngang: scrollWidth ${kt.scrollWidth} > clientWidth ${kt.clientWidth}`,
        ).toBeLessThanOrEqual(kt.clientWidth);
        expect(
          kt.bodyScrollWidth,
          `${r.ten}@${w} body tràn ngang: ${kt.bodyScrollWidth} > ${kt.clientWidth}`,
        ).toBeLessThanOrEqual(kt.clientWidth);

        let axe = { critical: 0, serious: 0, moderate: 0, minor: 0 };
        if (w === 1280) {
          await page.addScriptTag({ path: duongAxe() });
          const tho = await page.evaluate(async () => {
            const a = (window as unknown as { axe?: { run: (c: Document, o: unknown) => Promise<{ violations: Array<{ impact: string | null }> }> } }).axe;
            if (!a) throw new Error("axe chưa inject");
            const res = await a.run(document, {
              resultTypes: ["violations"],
              runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"] },
            });
            return res.violations.map((v) => ({ impact: v.impact }));
          });
          axe = { critical: 0, serious: 0, moderate: 0, minor: 0 };
          for (const v of tho) {
            const k = (v.impact ?? "minor") as keyof typeof axe;
            if (k in axe) axe[k] += 1;
          }
        }

        ketQua.push({ route: r.ten, width: w, ...kt, axe: w === 1280 ? axe : undefined });
      }
    }

    fs.mkdirSync(path.dirname(TEP), { recursive: true });
    fs.writeFileSync(TEP, JSON.stringify(ketQua, null, 2));
    console.log(`[BR-17] ${ketQua.length} phép đo · ghi ${TEP}`);
  });
});
