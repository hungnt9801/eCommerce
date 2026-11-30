/**
 * **Ảnh STORY 46 pattern/mẫu trang + axe 2 theme + ĐO PIXEL + màn hẹp 1024** — `UI-45` / `U45-3`
 * (`docs/ui/05-bang-loc.md` §7).
 *
 * 🔑 Vòng `qa` `U45-3` (lượt 1: ảnh + axe + pixel + màn hẹp; perf 60fps / ngân sách bundle /
 *    negative control để lượt 2):
 *  ① Chụp **46 story chuẩn §7** (14 pattern + 2 mẫu trang) — ảnh `story-pat-<slug>.png`
 *     (tiền tố `story-pat-` KHÔNG đụng `story-prim-*` của `UI-44` / `story-*` của Tokens),
 *     sáng + comfortable, viewport 1440×900, dsf 1, `animations: disabled`, fullPage.
 *  ② **axe-core 2 theme** (`<html data-theme="light|dark">`) cho từng story; ghi
 *     `.run/axe-story-patterns-summary.json` (cấu trúc như primitives summary). BR-28/BR-30.
 *  ③ **Đo pixel thật bằng Playwright real-browser** (KHÔNG jsdom):
 *     - BR-07: cao dòng `DataTable Default` = 52 (comfortable), `Compact` = 40; padding ô
 *       `--table-cell-py/px` = 8/20 ở cả hai (đọc `getComputedStyle` trên Chromium thật).
 *     - BR-08: story `1000Rows` có `aria-rowcount` = 1000 dòng + header = 1001; mỗi `tr` dòng
 *       dữ liệu render mang `aria-rowindex` 1-based (header = 1 ngầm định, dòng đầu = 2).
 *     Ghi `.run/pixel-story-patterns-summary.json`.
 *  ④ **Màn hẹp 1024×800** (BR-31): `Templates/CRUD/DanhSach 20Rows` + `Templates/ChiTiet DonHang`
 *     — khẳng định `body.scrollWidth <= body.clientWidth` (không tràn ngang body; bảng được phép
 *     cuộn trong `TableContainer`). Số đo vào cùng tệp pixel summary.
 *
 * 📌 Tất định như `primitives.spec.ts`: `networkidle` + `document.fonts.ready` + tắt
 *    transition/animation/scrollbar, `page.clock.setFixedTime(2026-11-15)`; `maxDiffPixelRatio 0.001`.
 *    Story mở bằng `/iframe.html?id=<id>&viewMode=story`; server `support/storybook-server.mjs`
 *    phục vụ `packages/ui/storybook-static` (config `playwright.story.config.ts`).
 *
 * 📌 **Axe chỉ THU thập + ghi báo cáo**, không tự sửa `packages/ui/src/**` (Q7). Nếu có
 *    serious/critical ⇒ ghi id + impact trong summary + testplan; `a11y`/`rev` quyết (lượt sau).
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Page } from "@playwright/test";
import { duongAxe, tomTatAxe, type MucAxe } from "../support/axe";

const RUN_DIR = path.resolve(__dirname, "..", ".run");
const TEP_AXE = path.join(RUN_DIR, "axe-story-patterns-summary.json");
const TEP_PIXEL = path.join(RUN_DIR, "pixel-story-patterns-summary.json");

/** Thời điểm cố định cho mọi story có ngày giờ (Timeline/ChiTiet…) — ảnh tất định. */
const THOI_DIEM_CO_DINH = new Date("2026-11-15T10:00:00+07:00");

type Theme = "light" | "dark";
type Density = "comfortable" | "compact";

type Story = {
  /** Story id thật trong `packages/ui/storybook-static/index.json`. */
  id: string;
  /** Selector gốc chứng minh story render (bắt story rỗng/lỗi trước mọi phép so ảnh). */
  goc: string;
};
/**
 * 46 story chuẩn `docs/ui/05-bang-loc.md` §7 — đúng danh sách baseline, không thêm/bớt.
 * Thứ tự theo nhóm §7.
 */
const STORIES: Story[] = [
  // Patterns/DataTable (11)
  { id: "patterns-datatable--default", goc: ".ui-datatable tbody tr.ui-datatable__row" },
  { id: "patterns-datatable--grouped", goc: ".ui-datatable__group" },
  { id: "patterns-datatable--rows-20", goc: ".ui-datatable tbody tr.ui-datatable__row" },
  { id: "patterns-datatable--rows-1000", goc: ".ui-datatable[data-virtual=\"true\"] tbody.ui-datatable__virtual-body tr.ui-datatable__row" },
  { id: "patterns-datatable--loading", goc: ".ui-datatable__status" },
  { id: "patterns-datatable--empty", goc: ".ui-datatable__empty" },
  { id: "patterns-datatable--empty-filtered", goc: ".ui-datatable__empty" },
  { id: "patterns-datatable--error", goc: ".ui-datatable__error" },
  { id: "patterns-datatable--pinned", goc: ".ui-datatable__pin-left" },
  { id: "patterns-datatable--compact", goc: ".ui-datatable[data-density=\"compact\"] tbody tr.ui-datatable__row" },
  { id: "patterns-datatable--selected", goc: ".ui-datatable tbody tr.ui-table__row--selected" },
  // Patterns/Pagination
  { id: "patterns-pagination--default", goc: ".ui-pagination" },
  // Patterns/FilterBar
  { id: "patterns-filterbar--default", goc: ".ui-filterbar" },
  { id: "patterns-filterbar--saved-filters", goc: ".ui-filterbar" },
  // Patterns/PageHeader
  { id: "patterns-pageheader--default", goc: ".ui-page-header" },
  // Patterns/PageTabs
  { id: "patterns-pagetabs--badges", goc: ".ui-page-tabs" },
  // Patterns/BulkActionBar
  { id: "patterns-bulkactionbar--default", goc: ".ui-bulk-actions" },
  { id: "patterns-bulkactionbar--running", goc: ".ui-bulk-actions[aria-busy=\"true\"]" },
  { id: "patterns-bulkactionbar--result", goc: ".ui-bulk-actions__result" },
  // Patterns/ColumnChooser
  { id: "patterns-columnchooser--default", goc: ".ui-column-chooser" },
  // Patterns/EditableGrid
  { id: "patterns-editablegrid--default", goc: ".ui-editable-grid tbody .ui-editable-grid__cell" },
  { id: "patterns-editablegrid--read-only", goc: ".ui-editable-grid" },
  { id: "patterns-editablegrid--invalid", goc: ".ui-editable-grid__cell-error" },
  // Patterns/DetailLayout
  { id: "patterns-detaillayout--default", goc: ".ui-detail-layout" },
  { id: "patterns-detaillayout--narrow", goc: ".ui-detail-layout" },
  // Patterns/StatCard
  { id: "patterns-statcard--default", goc: ".ui-stat-card" },
  { id: "patterns-statcard--delta", goc: ".ui-stat-card__delta" },
  { id: "patterns-statcard--sparkline", goc: ".ui-stat-card svg" },
  { id: "patterns-statcard--loading", goc: ".ui-stat-card" },
  // Patterns/ExportButton
  { id: "patterns-exportbutton--default", goc: ".ui-export" },
  // Patterns/Timeline
  { id: "patterns-timeline--default", goc: ".ui-timeline" },
  { id: "patterns-timeline--empty", goc: ".ui-timeline" },
  { id: "patterns-timeline--error", goc: ".ui-timeline" },
  // Patterns/TreeView + TreeSelect
  { id: "patterns-treeview--default", goc: ".ui-tree-view" },
  { id: "patterns-treeview--multi-select", goc: ".ui-tree-view" },
  { id: "patterns-treeselect--default", goc: ".ui-tree-select" },
  // Templates/CRUD/DanhSach (6)
  { id: "templates-crud-danhsach--rows-20", goc: ".ui-datatable" },
  { id: "templates-crud-danhsach--rows-1000", goc: ".ui-datatable tbody.ui-datatable__virtual-body tr.ui-datatable__row" },
  { id: "templates-crud-danhsach--loading", goc: ".ui-datatable__status" },
  { id: "templates-crud-danhsach--empty", goc: ".ui-datatable__empty" },
  { id: "templates-crud-danhsach--empty-filtered", goc: ".ui-datatable__empty" },
  { id: "templates-crud-danhsach--error", goc: ".ui-datatable__error" },
  // Templates/ChiTiet (4)
  { id: "templates-chitiet--don-hang", goc: ".ui-detail-layout" },
  { id: "templates-chitiet--phieu-kho", goc: ".ui-detail-layout" },
  { id: "templates-chitiet--loading", goc: ".ui-detail-layout" },
  { id: "templates-chitiet--error", goc: ".ui-detail-layout" },
];

/** Quy ước tên ảnh: `story-pat-<id thay "--" bằng "-">.png` (ASCII, khác `story-prim-*`). */
function slug(id: string): string {
  return id.replace(/--/g, "-");
}

/** Mở một story, ép theme/density/lang trên `<html>`, chờ render + font, tắt chuyển động/scrollbar. */
async function moStory(
  page: Page,
  id: string,
  theme: Theme,
  density: Density = "comfortable",
  goc: string,
): Promise<void> {
  await page.goto(`/iframe.html?id=${id}&viewMode=story`);
  await page.waitForLoadState("networkidle").catch(() => {});

  // Chờ nội dung story thật (story rỗng/lỗi ⇒ dòng này đỏ trước mọi phép so ảnh).
  await expect(page.locator(goc).first(), `${id}: phải render ${goc}`).toBeVisible();

  // Ép theme/mật độ/ngôn ngữ trên `<html>` — portal ra `body` kế thừa token đúng theme.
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

function storyById(id: string): Story {
  const found = STORIES.find((s) => s.id === id);
  if (!found) throw new Error(`story chưa khai báo trong STORIES: ${id}`);
  return found;
}

// ─────────────────────────── ① Ảnh baseline 46 story §7 (sáng, comfortable) ───────────────────────────
for (const s of STORIES) {
  test(`story · ${s.id} · ảnh`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, s.id, "light", "comfortable", s.goc);
    await expect(page).toHaveScreenshot(`story-pat-${slug(s.id)}.png`, {
      animations: "disabled",
      caret: "hide",
      fullPage: true,
    });
  });
}

// ─────────────────────────── ② axe-core 2 theme (sáng + tối) ───────────────────────────
type ViPham = { id: string; impact: string | null; help: string; nodes: string[] };
type KqStory = {
  ten: string;
  id: string;
  theme: Theme;
  dem: Record<MucAxe, number>;
  viol: Array<{ id: string; impact: string | null; help: string; nodes: number; nodeTargets: string[] }>;
};

const ketQuaAxe: KqStory[] = [];

async function quetAxe(page: Page): Promise<{
  dem: Record<MucAxe, number>;
  viol: KqStory["viol"];
}> {
  await page.addScriptTag({ path: duongAxe() });
  const tho = await page.evaluate(async (): Promise<ViPham[]> => {
    const axe = (
      window as unknown as {
        axe?: { run: (ctx: Document, o: unknown) => Promise<{ violations: ViPham[] }> };
      }
    ).axe;
    if (!axe) throw new Error("axe chưa inject — addScriptTag thất bại (story harness).");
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
  const { dem } = tomTatAxe(tho);
  const viol = tho
    .map((v) => ({
      id: v.id,
      impact: v.impact,
      help: v.help,
      nodes: v.nodes.length,
      nodeTargets: v.nodes.slice(0, 5),
    }))
    .sort((a, b) => a.id.localeCompare(b.id));
  return { dem, viol };
}

for (const s of STORIES) {
  test(`axe · ${s.id} · sáng+tối`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    for (const theme of ["light", "dark"] as const) {
      await moStory(page, s.id, theme, "comfortable", s.goc);
      const { dem, viol } = await quetAxe(page);
      ketQuaAxe.push({ ten: slug(s.id), id: s.id, theme, dem, viol });
    }
  });
}

// ─────────────────────────── ③ Đo pixel thật (real browser) ───────────────────────────
type DoPixel = {
  rowHeight: { comfortable: number; compact: number };
  cellPadding: {
    comfortable: { py: number; px: number };
    compact: { py: number; px: number };
  };
  virtual: {
    ariaRowcount: number;
    renderedRows: number;
    firstRowIndex: number;
    allRenderedRowsHaveRowindex: boolean;
  };
  narrow: Record<
    string,
    { scrollWidth: number; clientWidth: number; docScrollWidth: number; docClientWidth: number }
  >;
};

const doPixel: Partial<DoPixel> = {};

function chieuCao(box: { height: number } | null): number {
  if (box == null) throw new Error("boundingBox() trả null — phần tử chưa hiển thị");
  return Math.round(box.height);
}

/** Padding ô theo real-browser `getComputedStyle` (Chromium, không jsdom) — đơn vị px. */
async function docPaddingO(
  page: Page,
): Promise<{ py: number; px: number }> {
  const o = page
    .locator("tbody tr.ui-datatable__row")
    .first()
    .locator("td.ui-table__td:not(.ui-datatable__select-cell)")
    .first();
  const padding = await o.evaluate((el) => {
    const cs = getComputedStyle(el);
    return {
      top: parseFloat(cs.paddingTop),
      bottom: parseFloat(cs.paddingBottom),
      left: parseFloat(cs.paddingLeft),
      right: parseFloat(cs.paddingRight),
    };
  });
  // BR-07: padding dọc là một giá trị (8), ngang là một giá trị (20) ở cả hai mật độ.
  expect(padding.top, "padding-top ô = --table-cell-py 8").toBe(8);
  expect(padding.bottom, "padding-bottom ô = --table-cell-py 8").toBe(8);
  expect(padding.left, "padding-left ô = --table-cell-px 20").toBe(20);
  expect(padding.right, "padding-right ô = --table-cell-px 20").toBe(20);
  return { py: padding.top, px: padding.left };
}

test("do pixel · DataTable cao dòng 52/40 + padding ô 8/20 (BR-07)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);

  // Comfortable (mặc định): dòng 52, padding 8/20.
  await moStory(page, "patterns-datatable--default", "light", "comfortable", storyById("patterns-datatable--default").goc);
  const rowComfort = chieuCao(
    await page.locator("tbody tr.ui-datatable__row").first().boundingBox(),
  );
  expect(rowComfort, "BR-07: dòng comfortable = --row-h 52").toBe(52);
  const padComfort = await docPaddingO(page);

  // Compact: dòng 40, padding GIỮ 8/20 (chỉ 2 token row-h/control-h đổi).
  await moStory(page, "patterns-datatable--compact", "light", "comfortable", storyById("patterns-datatable--compact").goc);
  const rowCompact = chieuCao(
    await page.locator("tbody tr.ui-datatable__row").first().boundingBox(),
  );
  expect(rowCompact, "BR-07: dòng compact = --row-h 40").toBe(40);
  const padCompact = await docPaddingO(page);

  doPixel.rowHeight = { comfortable: rowComfort, compact: rowCompact };
  doPixel.cellPadding = { comfortable: padComfort, compact: padCompact };
});

test("do pixel · 1000Rows aria-rowcount + aria-rowindex (BR-08)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  await moStory(
    page,
    "patterns-datatable--rows-1000",
    "light",
    "comfortable",
    storyById("patterns-datatable--rows-1000").goc,
  );

  const table = page.locator("table.ui-datatable__table").first();
  const rowcount = Number(await table.getAttribute("aria-rowcount"));
  expect(rowcount, "BR-08: aria-rowcount = 1000 dòng + 1 header").toBe(1001);

  const rows = page.locator("tbody.ui-datatable__virtual-body tr.ui-datatable__row");
  const soDong = await rows.count();
  expect(soDong, "BR-08: thân ảo hoá phải render dòng (> 0)").toBeGreaterThan(0);
  // 📌 Đo được 1000 dòng: `.ui-datatable__scroll` trong story KHÔNG bị giới hạn chiều cao
  //    ⇒ virtualizer thấy clientHeight = toàn bộ bảng và render hết (không có dòng đệm).
  //    Ghi `renderedRows` vào summary + testplan §4; perf 60fps / cửa sổ ảo hoá là việc lượt 2.

  const chiSo = await page.evaluate(() => {
    const list = Array.from(
      document.querySelectorAll("tbody tr.ui-datatable__row"),
    ) as HTMLElement[];
    return list.map((tr) => tr.getAttribute("aria-rowindex"));
  });
  const tatCaCoChiSo = chiSo.every((v) => v !== null && /^\d+$/.test(v));
  expect(tatCaCoChiSo, "BR-08: mọi tr dữ liệu render có aria-rowindex số").toBe(true);
  const soNguyen = chiSo.map((v) => Number(v));
  expect(soNguyen[0], "BR-08: dòng dữ liệu đầu tiên có rowindex = 2 (header = 1)").toBe(2);
  for (let i = 1; i < soNguyen.length; i += 1) {
    expect(soNguyen[i], "BR-08: aria-rowindex tăng 1-based liên tiếp").toBe(soNguyen[i - 1] + 1);
  }

  doPixel.virtual = {
    ariaRowcount: rowcount,
    renderedRows: soDong,
    firstRowIndex: soNguyen[0],
    allRenderedRowsHaveRowindex: tatCaCoChiSo,
  };
});

// ─────────────────────────── ④ Màn hẹp 1024×800 (BR-31) ───────────────────────────
const MAN_HEP = {
  viewport: { width: 1024, height: 800 },
} as const;

test.describe("màn hẹp 1024×800 (BR-31)", () => {
  test.use({ viewport: MAN_HEP.viewport });

  for (const id of [
    "templates-crud-danhsach--rows-20",
    "templates-chitiet--don-hang",
  ] as const) {
    test(`narrow · ${id} · không tràn ngang body`, async ({ page }) => {
      await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
      await moStory(page, id, "light", "comfortable", storyById(id).goc);

      const m = await page.evaluate(() => ({
        scrollWidth: document.body.scrollWidth,
        clientWidth: document.body.clientWidth,
        docScrollWidth: document.documentElement.scrollWidth,
        docClientWidth: document.documentElement.clientWidth,
      }));
      expect(
        m.scrollWidth,
        `BR-31: body.scrollWidth ${m.scrollWidth} <= body.clientWidth ${m.clientWidth}`,
      ).toBeLessThanOrEqual(m.clientWidth);
      expect(
        m.docScrollWidth,
        `BR-31: documentElement.scrollWidth ${m.docScrollWidth} <= clientWidth ${m.docClientWidth}`,
      ).toBeLessThanOrEqual(m.docClientWidth);

      doPixel.narrow = { ...(doPixel.narrow ?? {}), [id]: m };
    });
  }
});

// ─────────────────────────── Ghi báo cáo axe + pixel ───────────────────────────
test.afterAll(() => {
  fs.mkdirSync(RUN_DIR, { recursive: true });

  // axe — mỗi story 2 theme.
  if (ketQuaAxe.length > 0) {
    const tong: Record<MucAxe, number> = { critical: 0, serious: 0, moderate: 0, minor: 0 };
    let soViPham = 0;
    for (const r of ketQuaAxe) {
      for (const muc of Object.keys(tong) as MucAxe[]) tong[muc] += r.dem[muc];
      soViPham += r.viol.length;
    }
    const demRule: Record<string, number> = {};
    for (const r of ketQuaAxe) {
      for (const v of r.viol) demRule[v.id] = (demRule[v.id] ?? 0) + v.nodes;
    }
    const nghiemTrong = ketQuaAxe
      .filter((r) => r.dem.critical > 0 || r.dem.serious > 0)
      .map((r) => ({
        id: r.id,
        theme: r.theme,
        dem: r.dem,
        viPham: r.viol.filter((v) => v.impact === "critical" || v.impact === "serious"),
      }));

    const baoCaoAxe = {
      taoLuc: new Date().toISOString(),
      phamVi:
        "Patterns+Templates/<46> story §7 — mỗi story quét 2 theme sáng (`data-theme=light`) + tối (`data-theme=dark`) trên static Storybook (axe-core 4.14.1), BR-28/BR-30",
      stories: ketQuaAxe,
      tong: {
        dem: tong,
        soViPham,
        soStory: new Set(ketQuaAxe.map((r) => r.id)).size,
        soLuotQuet: ketQuaAxe.length,
      },
      nghiemTrong,
    };
    fs.writeFileSync(TEP_AXE, `${JSON.stringify(baoCaoAxe, null, 2)}\n`, "utf8");
    console.log(
      `[axe-patterns] ${ketQuaAxe.length} story × 2 theme · TỔNG ${JSON.stringify(tong)} · vi phạm=${soViPham} · serious/critical=${nghiemTrong.length} lượt · ghi ${TEP_AXE}`,
    );
  }

  // pixel + narrow.
  if (Object.keys(doPixel).length > 0) {
    const baoCaoPixel = { taoLuc: new Date().toISOString(), ...doPixel };
    fs.writeFileSync(TEP_PIXEL, `${JSON.stringify(baoCaoPixel, null, 2)}\n`, "utf8");
    console.log(`[pixel-patterns] ghi ${TEP_PIXEL} · ${JSON.stringify(doPixel)}`);
  }
});
