/**
 * **ĐO ĐỘNG POS cho `UI-50` / `U50-4` lượt 2b** — BR-10 · BR-11 · BR-22.
 *
 * Chạy dưới `e2e/visual/playwright.visual.config.ts` (kế thừa root config ⇒ có API/Web thật + `globalSetup`
 * sinh `runId`), dùng lại fixture POS của `02-dong.spec.ts` (`taoFixture` + `duongPos`) — **không** mock,
 * **không** SQL mới.
 *
 *  - **BR-10** — 3 lần warm + **20 lần đo** từ click `+ HĐ mới` tới khi tab mới `data-pos-tab-active="1"`
 *    và con trỏ ở ô tìm; `performance.mark/measure` **trong trang**; đếm `fetch`/XHR phát sinh (phải 0);
 *    khẳng định **p95 < 100 ms**.
 *  - **BR-11** — `1280×800` trên `/pos/bill` có ca: `scrollHeight <= clientHeight`,
 *    `scrollWidth <= clientWidth`, cột giỏ `overflow:auto` + `min-height:0`, dải tab ngoài vùng cuộn giỏ.
 *  - **BR-22** — `1024`: grid POS **1 cột**, rail xuống dưới (DOM main trước), `scrollWidth <= clientWidth`,
 *    không Drawer.
 *
 * 📌 Số đo ghi `e2e/visual/.run/pos-do-luong-summary.json` (gitignore) để ORCH đọc; testplan chép số.
 * Không chạy axe/route visual ở đây (`D-331` giữ nguyên).
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test } from "@playwright/test";
import { dangNhap } from "../../support/ui";
import { type Fixture, duongPos, taoFixture } from "../support/fixtures";

const RUN_DIR = path.resolve(__dirname, "..", ".run");
const TEP = path.join(RUN_DIR, "pos-do-luong-summary.json");

let fixture: Fixture;

/** Ghi số đo từng BR ra tệp riêng (worker có thể restart sau ca đỏ ⇒ không giữ state module). */
function ghi(ma: string, soDo: unknown): void {
  fs.mkdirSync(RUN_DIR, { recursive: true });
  fs.writeFileSync(path.join(RUN_DIR, `pos-do-luong-${ma}.json`), `${JSON.stringify(soDo, null, 2)}\n`, "utf8");
  // Tệp tổng: đọc-bổ sung (không ghi đè số của ca đã chạy trước khi worker restart).
  let tong: Record<string, unknown> = {};
  try {
    tong = JSON.parse(fs.readFileSync(TEP, "utf8")) as Record<string, unknown>;
  } catch {
    tong = {};
  }
  tong[ma] = soDo;
  fs.writeFileSync(TEP, `${JSON.stringify(tong, null, 2)}\n`, "utf8");
  console.log(`[UI-50 ${ma}] ${JSON.stringify(soDo)}`);
}

test.beforeAll(async () => {
  fixture = await taoFixture();
});

/** Một lần mở tab đo trong trang; trả thời lượng (ms) + số lời gọi mạng phát sinh. */
async function moTabMotLan(page: import("@playwright/test").Page): Promise<{ duration: number; net: number }> {
  return page.evaluate(async () => {
    const nut = document.querySelector<HTMLElement>("[data-pos-tab-moi]");
    if (!nut) throw new Error("không thấy nút + HĐ mới");

    const soTabTruoc = document.querySelectorAll("[data-pos-tab]").length;
    let net = 0;

    const fetchGoc = window.fetch;
    window.fetch = ((...args: Parameters<typeof fetch>) => {
      net += 1;
      return fetchGoc.apply(window, args);
    }) as typeof fetch;

    const xhrOpenGoc = XMLHttpRequest.prototype.open;
    XMLHttpRequest.prototype.open = function (this: XMLHttpRequest, ...args: unknown[]) {
      net += 1;
      return (xhrOpenGoc as (...a: unknown[]) => void).apply(this, args);
    } as typeof XMLHttpRequest.prototype.open;

    performance.mark("ui50-pos-open-start");
    nut.click();

    await new Promise<void>((resolve, reject) => {
      const han = performance.now() + 3000;
      const kiem = () => {
        const tabs = document.querySelectorAll("[data-pos-tab]");
        const cuoi = tabs[tabs.length - 1];
        const ae = document.activeElement;
        const dungTab = tabs.length === soTabTruoc + 1 && cuoi?.getAttribute("data-pos-tab-active") === "1";
        const dungFocus = ae instanceof HTMLInputElement && ae.getAttribute("role") === "combobox";
        if (dungTab && dungFocus) return resolve();
        if (performance.now() > han) return reject(new Error("timeout: tab mới chưa active/focus ô tìm"));
        requestAnimationFrame(kiem);
      };
      requestAnimationFrame(kiem);
    });

    performance.mark("ui50-pos-open-end");
    performance.measure("ui50-pos-open", "ui50-pos-open-start", "ui50-pos-open-end");
    const entry = performance.getEntriesByName("ui50-pos-open").at(-1) as PerformanceMeasure | undefined;
    const duration = entry?.duration ?? Number.NaN;
    performance.clearMarks("ui50-pos-open-start");
    performance.clearMarks("ui50-pos-open-end");
    performance.clearMeasures("ui50-pos-open");

    window.fetch = fetchGoc;
    XMLHttpRequest.prototype.open = xhrOpenGoc;

    return { duration, net };
  });
}

test.describe("UI-50 POS do luong", () => {
  test("BR-10 — mở tab HĐ mới p95 < 100 ms (20 lần warm, 0 gọi mạng)", async ({ page }) => {
    test.setTimeout(120_000);
    await dangNhap(page);
    await page.goto(duongPos(fixture));
    await expect(page.getByRole("heading", { name: "Bán lẻ tại quầy" })).toBeVisible();
    await expect(page.locator("[data-pos-tab-moi]")).toBeVisible();
    await expect(page.locator("[data-pos-tab]").first()).toBeVisible();
    await page.waitForTimeout(300); // chờ IndexedDB khôi phục xong (dangTai=false)

    for (let i = 0; i < 3; i += 1) await moTabMotLan(page);

    const durations: number[] = [];
    const nets: number[] = [];
    for (let i = 0; i < 20; i += 1) {
      const r = await moTabMotLan(page);
      durations.push(r.duration);
      nets.push(r.net);
    }

    const sapXep = [...durations].sort((a, b) => a - b);
    const p95 = sapXep[Math.min(sapXep.length - 1, Math.ceil(0.95 * sapXep.length) - 1)] ?? Number.NaN;
    const median =
      sapXep.length % 2 === 0
        ? ((sapXep[sapXep.length / 2 - 1] ?? 0) + (sapXep[sapXep.length / 2] ?? 0)) / 2
        : (sapXep[Math.floor(sapXep.length / 2)] ?? Number.NaN);

    ghi("BR-10", {
      luot: 20,
      warm: 3,
      p95,
      min: Math.min(...durations),
      median,
      max: Math.max(...durations),
      soLanGoiMang: nets.reduce((a, b) => a + b, 0),
      durations,
    });

    expect(nets.every((n) => n === 0), `mở tab phát sinh gọi mạng: ${nets.join(",")}`).toBe(true);
    expect(p95, `p95 = ${p95.toFixed(2)} ms (min ${Math.min(...durations).toFixed(2)}, max ${Math.max(...durations).toFixed(2)})`).toBeLessThan(100);
  });

  test("BR-11 — 1280×800: không cuộn trang, giỏ cuộn trong, tab ngoài vùng cuộn", async ({ page }) => {
    test.setTimeout(90_000);
    await page.setViewportSize({ width: 1280, height: 800 });
    await dangNhap(page);
    await page.goto(duongPos(fixture));
    await expect(page.getByRole("heading", { name: "Bán lẻ tại quầy" })).toBeVisible();
    await expect(page.locator("[data-pos-tab]").first()).toBeVisible();
    await page.waitForTimeout(300);

    const soDo = await page.evaluate(() => {
      const se = document.scrollingElement as HTMLElement;
      const bang = document.querySelector(".ui-editable-grid");
      // Cột giỏ = tổ tiên GẦN NHẤT có overflow (không lấy nhầm grid ngoài `lg:overflow-hidden`).
      const gio = bang?.closest<HTMLElement>(".min-h-0.flex-1.overflow-auto") ?? null;
      const tab = document.querySelector<HTMLElement>("[data-pos-tab]");
      const main = document.querySelector<HTMLElement>("main");
      const goc = Array.from(document.querySelectorAll<HTMLElement>("main *")).find((el) =>
        el.style.height.includes("100dvh"),
      );
      const css = gio ? getComputedStyle(gio) : null;
      const r = tab?.getBoundingClientRect();
      const gocCss = goc ? getComputedStyle(goc) : null;
      return {
        scrollHeight: se.scrollHeight,
        clientHeight: se.clientHeight,
        scrollWidth: se.scrollWidth,
        clientWidth: se.clientWidth,
        bodyScrollHeight: document.body.scrollHeight,
        mainScrollHeight: main?.scrollHeight ?? null,
        mainClientHeight: main?.clientHeight ?? null,
        mainOverflowY: main ? getComputedStyle(main).overflowY : null,
        gocHeight: gocCss?.height ?? null,
        gocOverflowY: gocCss?.overflowY ?? null,
        gocScrollHeight: goc?.scrollHeight ?? null,
        gioOverflowY: css?.overflowY ?? null,
        gioMinHeight: css?.minHeight ?? null,
        tabTrongVungCuon: Boolean(gio && tab && gio.contains(tab)),
        tabTop: r?.top ?? null,
        tabBottom: r?.bottom ?? null,
      };
    });

    ghi("BR-11", soDo);

    expect(soDo.scrollHeight, `trang cuộn dọc: ${soDo.scrollHeight} > ${soDo.clientHeight}`).toBeLessThanOrEqual(soDo.clientHeight);
    expect(soDo.scrollWidth, `trang tràn ngang: ${soDo.scrollWidth} > ${soDo.clientWidth}`).toBeLessThanOrEqual(soDo.clientWidth);
    expect(["auto", "scroll"], `cột giỏ overflow-y = ${soDo.gioOverflowY}`).toContain(soDo.gioOverflowY);
    expect(soDo.gioMinHeight).toBe("0px");
    expect(soDo.tabTrongVungCuon, "dải tab nằm trong vùng cuộn giỏ").toBe(false);
    expect(soDo.tabTop).not.toBeNull();
    expect(soDo.tabTop).toBeGreaterThanOrEqual(0);
    expect(soDo.tabBottom).toBeLessThanOrEqual(800);
  });

  test("BR-22 — 1024: grid POS 1 cột, rail dưới main, không tràn ngang, không Drawer", async ({ page }) => {
    test.setTimeout(90_000);
    await page.setViewportSize({ width: 1024, height: 800 });
    await dangNhap(page);
    await page.goto(duongPos(fixture));
    await expect(page.getByRole("heading", { name: "Bán lẻ tại quầy" })).toBeVisible();
    await expect(page.locator("[data-pos-tab]").first()).toBeVisible();
    await page.waitForTimeout(300);

    const soDo = await page.evaluate(() => {
      const se = document.scrollingElement as HTMLElement;
      const grid = document.querySelector<HTMLElement>("main .grid.min-h-0.flex-1");
      const cot = grid ? Array.from(grid.children) as HTMLElement[] : [];
      const css = grid ? getComputedStyle(grid) : null;
      const trai = cot[0]?.getBoundingClientRect();
      const phai = cot[1]?.getBoundingClientRect();
      return {
        scrollWidth: se.scrollWidth,
        clientWidth: se.clientWidth,
        gridTemplateColumns: css?.gridTemplateColumns ?? null,
        soCot: css ? css.gridTemplateColumns.split(" ").length : 0,
        domMainTruoc: cot.length >= 2 ? Boolean(cot[0].compareDocumentPosition(cot[1]) & Node.DOCUMENT_POSITION_FOLLOWING) : false,
        railDuoiMain: Boolean(trai && phai && phai.top >= trai.top + trai.height - 2),
        drawer: Boolean(document.querySelector("[data-drawer], .ui-drawer, [role='dialog'][data-drawer]")),
      };
    });

    ghi("BR-22", soDo);

    expect(soDo.scrollWidth, `tràn ngang: ${soDo.scrollWidth} > ${soDo.clientWidth}`).toBeLessThanOrEqual(soDo.clientWidth);
    expect(soDo.soCot, `gridTemplateColumns = ${soDo.gridTemplateColumns}`).toBe(1);
    expect(soDo.domMainTruoc, "DOM main không đứng trước rail").toBe(true);
    expect(soDo.railDuoiMain, "rail không xuống dưới main").toBe(true);
    expect(soDo.drawer, "có Drawer ở <1024").toBe(false);
  });
});
