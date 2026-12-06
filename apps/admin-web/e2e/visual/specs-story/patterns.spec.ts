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
import zlib from "node:zlib";
import { expect, test, type Page } from "@playwright/test";
import { duongAxe, tomTatAxe, type MucAxe } from "../support/axe";

const RUN_DIR = path.resolve(__dirname, "..", ".run");
const TEP_AXE = path.join(RUN_DIR, "axe-story-patterns-summary.json");
const TEP_PIXEL = path.join(RUN_DIR, "pixel-story-patterns-summary.json");
const TEP_PERF = path.join(RUN_DIR, "perf-story-patterns-summary.json");
const TEP_CHUNK = path.join(RUN_DIR, "chunk-story-patterns-summary.json");
/** Storybook build tĩnh — dùng cho BR-29 (tên chunk + byte) và kiểm request chunk lazy. */
const THU_MUC_ASSETS = path.resolve(
  __dirname,
  "..",
  "..",
  "..",
  "..",
  "..",
  "packages",
  "ui",
  "storybook-static",
  "assets",
);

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
  // ── UI-49 §7.2 — 13 story MỚI (`Patterns/Chart` 5 + `Templates/Dashboard` 4 + `Templates/BaoCao` 4) ──
  //    Chỉ THÊM baseline; 0 ảnh story cũ đổi (Q5/D-380).
  { id: "patterns-chart--bar", goc: ".ui-chart__bar" },
  { id: "patterns-chart--line", goc: ".ui-chart__line" },
  { id: "patterns-chart--ratio", goc: ".ui-chart__svg" },
  { id: "patterns-chart--sparkline", goc: ".ui-chart__sparkline" },
  { id: "patterns-chart--empty", goc: ".ui-chart--empty" },
  { id: "templates-dashboard--default", goc: "main .ui-stat-card" },
  { id: "templates-dashboard--loading", goc: "main .ui-chart--loading" },
  { id: "templates-dashboard--empty", goc: "main .ui-chart--empty" },
  { id: "templates-dashboard--error", goc: "main .ui-error-state" },
  { id: "templates-baocao--default", goc: "main .ui-datatable" },
  { id: "templates-baocao--loading", goc: "main .ui-chart--loading" },
  { id: "templates-baocao--empty", goc: "main .ui-chart--empty" },
  { id: "templates-baocao--error", goc: "main .ui-error-state" },
  // ── UI-50 §7.2 — 4 story MỚI `Templates/POS` (`D-392`/`D-394`) ──
  //    Chỉ THÊM baseline; `--narrow` chạy test/axe, KHÔNG thêm ảnh (tránh phụ thuộc viewport).
  { id: "templates-pos--default", goc: "main tr[data-pos-dong]" },
  { id: "templates-pos--loading", goc: "main .ui-editable-grid__scroll[aria-busy=\"true\"]" },
  { id: "templates-pos--empty", goc: "main .ui-editable-grid" },
  { id: "templates-pos--error", goc: "main [role=\"alert\"]" },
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

      // `D-360` ⑥ — 2 story 1000Rows có container cuộn có `tabIndex=0`:
      // 0 serious/critical và đặc biệt 0 `scrollable-region-focusable`.
      if (s.id.endsWith("rows-1000")) {
        const nghiemTrong = viol.filter(
          (v) => v.impact === "serious" || v.impact === "critical",
        );
        expect(
          nghiemTrong,
          `${s.id}/${theme}: 0 serious/critical (D-360 ⑥)`,
        ).toEqual([]);
        expect(
          viol.filter((v) => v.id === "scrollable-region-focusable"),
          `${s.id}/${theme}: 0 scrollable-region-focusable (vùng cuộn có tabIndex)`,
        ).toEqual([]);
      }
    }
  });
}

// ─────────────────────────── ③ Đo pixel thật (real browser) ───────────────────────────
type VirtualDo = {
  scrollMaxHeight: string;
  overflowY: string;
  tabIndex: string | null;
  clientHeight: number;
  scrollHeight: number;
  ariaRowcount: number;
  renderedRows: number;
  spacerRows: number;
  firstRowIndex: number;
  allRenderedRowsHaveRowindex: boolean;
};

type DoPixel = {
  rowHeight: { comfortable: number; compact: number };
  cellPadding: {
    comfortable: { py: number; px: number };
    compact: { py: number; px: number };
  };
  virtual: Record<string, VirtualDo>;
  pinned: {
    scrollWidth: number;
    clientWidth: number;
    scrollLeft: number;
    leftXBefore: number;
    leftXAfter: number;
    rightXBefore: number;
    rightXAfter: number;
  };
  rail: Record<string, number>;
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

/**
 * **BR-08 + `D-360` ⑥** — 2 story `1000Rows` có container cuộn giới hạn (`maxHeight="70vh"`):
 * - render **< 1000** `tr` dữ liệu (cửa sổ ảo hoá thật);
 * - có **≥ 1** `tr[aria-hidden="true"]` đệm;
 * - `aria-rowcount` = **1001**; dòng dữ liệu đầu tiên `aria-rowindex` = **2**, liên tiếp 1-based;
 * - container có `max-height:70vh` + `overflow-y:auto` + `tabindex="0"` (WCAG 2.1.1).
 * Đột biến bỏ `maxHeight`/`aria-rowcount`/`aria-rowindex` phải làm ca này ĐỎ (`mustBeRedWhenViolated`).
 */
const VIRTUAL_IDS = [
  "patterns-datatable--rows-1000",
  "templates-crud-danhsach--rows-1000",
] as const;

for (const id of VIRTUAL_IDS) {
  test(`do pixel · 1000Rows cửa sổ ảo hoá + aria (BR-08/D-360) · ${id}`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, id, "light", "comfortable", storyById(id).goc);

    const scroll = page.locator(".ui-datatable__scroll").first();
    const scrollInfo = await scroll.evaluate((el) => ({
      maxHeight: el.style.maxHeight,
      overflowY: el.style.overflowY,
      tabIndex: el.getAttribute("tabindex"),
      clientHeight: el.clientHeight,
      scrollHeight: el.scrollHeight,
    }));
    expect(scrollInfo.maxHeight, "D-360: max-height = 70vh").toBe("70vh");
    expect(scrollInfo.overflowY, "D-360: overflow-y = auto").toBe("auto");
    expect(scrollInfo.tabIndex, "D-360: vùng cuộn có tabindex=0").toBe("0");
    expect(
      scrollInfo.scrollHeight,
      "D-360: container bị giới hạn ⇒ nội dung cao hơn khung cuộn",
    ).toBeGreaterThan(scrollInfo.clientHeight);

    const table = page.locator("table.ui-datatable__table").first();
    const rowcount = Number(await table.getAttribute("aria-rowcount"));
    expect(rowcount, "BR-08: aria-rowcount = 1000 dòng + 1 header").toBe(1001);

    const rows = page.locator("tbody.ui-datatable__virtual-body tr.ui-datatable__row");
    const soDong = await rows.count();
    expect(soDong, "BR-08: thân ảo hoá phải render dòng (> 0)").toBeGreaterThan(0);
    expect(soDong, "D-360 ⑥: container có giới hạn ⇒ render < 1000 dòng").toBeLessThan(1000);

    const soDem = await page
      .locator('tbody.ui-datatable__virtual-body > tr[aria-hidden="true"]')
      .count();
    expect(soDem, 'D-360 ⑥: phải có ≥ 1 tr[aria-hidden="true"] đệm').toBeGreaterThanOrEqual(1);

    const chiSo = await page.evaluate(() => {
      const list = Array.from(
        document.querySelectorAll("tbody.ui-datatable__virtual-body tr.ui-datatable__row"),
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
      ...(doPixel.virtual ?? {}),
      [id]: {
        scrollMaxHeight: scrollInfo.maxHeight,
        overflowY: scrollInfo.overflowY,
        tabIndex: scrollInfo.tabIndex,
        clientHeight: scrollInfo.clientHeight,
        scrollHeight: scrollInfo.scrollHeight,
        ariaRowcount: rowcount,
        renderedRows: soDong,
        spacerRows: soDem,
        firstRowIndex: soNguyen[0],
        allRenderedRowsHaveRowindex: tatCaCoChiSo,
      },
    };
  });
}

// ─────────────────── ③b BR-05 cột ghim đứng yên khi cuộn ngang ───────────────────
test("do pixel · Pinned cột ghim đứng yên khi cuộn ngang (BR-05)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  await moStory(
    page,
    "patterns-datatable--pinned",
    "light",
    "comfortable",
    storyById("patterns-datatable--pinned").goc,
  );

  const scroll = page.locator(".ui-datatable__scroll").first();

  // Story `Pinned` bọc bảng trong 720px và `table-layout:auto` co cột vừa khung ⇒ không
  // tràn ngang sẵn. Ép bảng rộng tối thiểu trong HARNESS (không sửa mã sản phẩm) để
  // tạo điều kiện cuộn ngang và đo cột ghim.
  await page.addStyleTag({
    content: ".ui-datatable__table{min-width:960px!important}",
  });

  const dims = await scroll.evaluate((el) => ({
    scrollWidth: el.scrollWidth,
    clientWidth: el.clientWidth,
  }));
  expect(
    dims.scrollWidth,
    "BR-05: bảng rộng hơn khung ⇒ cuộn ngang được",
  ).toBeGreaterThan(dims.clientWidth);

  const left = page.locator("tbody tr.ui-datatable__row th.ui-datatable__pin-left").first();
  const right = page.locator("tbody tr.ui-datatable__row td.ui-datatable__pin-right").first();
  const leftBefore = await left.boundingBox();
  const rightBefore = await right.boundingBox();
  if (leftBefore == null || rightBefore == null) {
    throw new Error("BR-05: ô ghim chưa hiển thị — boundingBox() trả null");
  }

  const scrollLeft = await scroll.evaluate((el) => {
    el.scrollLeft = el.scrollWidth;
    return el.scrollLeft;
  });
  await page.evaluate(() => new Promise<void>((r) => requestAnimationFrame(() => r())));
  expect(scrollLeft, "BR-05: đã cuộn ngang thật (scrollLeft > 0)").toBeGreaterThan(0);

  const leftAfter = await left.boundingBox();
  const rightAfter = await right.boundingBox();
  if (leftAfter == null || rightAfter == null) {
    throw new Error("BR-05: ô ghim biến mất sau khi cuộn");
  }
  expect(
    Math.abs(leftAfter.x - leftBefore.x),
    `BR-05: cột ghim trái đứng yên (trước ${leftBefore.x}, sau ${leftAfter.x})`,
  ).toBeLessThanOrEqual(1);
  expect(
    Math.abs(rightAfter.x - rightBefore.x),
    `BR-05: cột ghim phải đứng yên (trước ${rightBefore.x}, sau ${rightAfter.x})`,
  ).toBeLessThanOrEqual(1);

  doPixel.pinned = {
    scrollWidth: dims.scrollWidth,
    clientWidth: dims.clientWidth,
    scrollLeft,
    leftXBefore: Math.round(leftBefore.x),
    leftXAfter: Math.round(leftAfter.x),
    rightXBefore: Math.round(rightBefore.x),
    rightXAfter: Math.round(rightAfter.x),
  };
});

// ─────────────────── ③c BR-18 rail DetailLayout = 320 @1280/1440 ───────────────────
for (const width of [1280, 1440] as const) {
  test(`do pixel · DetailLayout rail 320 @${width} (BR-18)`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await page.setViewportSize({ width, height: 900 });
    await moStory(
      page,
      "patterns-detaillayout--default",
      "light",
      "comfortable",
      storyById("patterns-detaillayout--default").goc,
    );
    const rail = page.locator(".ui-detail-layout__rail").first();
    const box = await rail.boundingBox();
    if (box == null) throw new Error("BR-18: rail chưa hiển thị");
    const railWidth = Math.round(box.width);
    expect(railWidth, `BR-18: rail ${width}px viewport = 320px`).toBe(320);
    doPixel.rail = { ...(doPixel.rail ?? {}), [String(width)]: railWidth };
  });
}

// ─────────────── ③d BR-08 perf 60 fps — rAF trên Playwright Chromium headless (D-414/D-415) ───────────────
type PerfKq = {
  id: string;
  /** Lượt đo (1..3) của story — D-415: mỗi story chạy 3 lượt ĐỘC LẬP. */
  lan: number;
  browser: string;
  browserVersion: string;
  viewport: string;
  warmup: number;
  frames: number;
  durationMs: number;
  p95: number;
  median: number;
  max: number;
  scrollHeight: number;
  clientHeight: number;
  pass: boolean;
};

const perfResults: PerfKq[] = [];
// D-414 (người chốt 05/12/2026): BR-08 đổi sang **median ≤ 16,7 ms VÀ max ≤ 25 ms**.
// p95 vẫn đo/in để theo dõi nhưng **không chặn** (p95 vượt 16,7 ms do lượng tử nhịp màn hình).
const NGUONG_MEDIAN_MS = 16.7;
const NGUONG_MAX_MS = 25;
const NGUONG_P95_MS = 16.7;
// D-415 (người chốt 05/12/2026): MỖI story chạy **3 LƯỢT ĐỘC LẬP**; story ĐẠT khi **≥ 2/3 lượt** đạt.
// Thiếu lượt ⇒ `tatCaDat = false` (fail-closed), không được coi là đạt. Ngưỡng 16,7/25 ms giữ nguyên.
const SO_LAN_MOI_STORY = 3;
const SO_LAN_DAT_TOI_THIEU = 2;

for (const id of VIRTUAL_IDS) {
  for (let lan = 1; lan <= SO_LAN_MOI_STORY; lan += 1) {
    test(`perf · 60fps rAF ≥2s · ${id} · lượt ${lan}/${SO_LAN_MOI_STORY} (BR-08/D-414/D-415)`, async ({
      page,
      browser,
    }) => {
      await page.setViewportSize({ width: 1440, height: 900 });
      await moStory(page, id, "light", "comfortable", storyById(id).goc);

      const kq = await page.evaluate(async () => {
        const el = document.querySelector(".ui-datatable__scroll");
        if (!(el instanceof HTMLElement)) {
          throw new Error("BR-08 perf: không thấy .ui-datatable__scroll");
        }
        const warmup = 30;
        const measureMs = 2000;
        const maxScroll = Math.max(1, el.scrollHeight - el.clientHeight);
        const step = Math.max(1, Math.round(maxScroll / 120));
        const ts: number[] = [];
        let warm = 0;
        let measureStart = 0;
        await new Promise<void>((resolve) => {
          const tick = () => {
            const t = performance.now();
            if (warm < warmup) {
              warm += 1;
            } else {
              if (measureStart === 0) measureStart = t;
              ts.push(t);
            }
            el.scrollTop = (el.scrollTop + step) % maxScroll;
            if (measureStart > 0 && t - measureStart >= measureMs) resolve();
            else requestAnimationFrame(tick);
          };
          requestAnimationFrame(tick);
        });
        const deltas: number[] = [];
        for (let i = 1; i < ts.length; i += 1) deltas.push(ts[i] - ts[i - 1]);
        const sorted = [...deltas].sort((a, b) => a - b);
        const pct = (p: number) =>
          sorted[Math.min(sorted.length - 1, Math.max(0, Math.ceil(p * sorted.length) - 1))] ?? 0;
        const median =
          sorted.length === 0
            ? 0
            : sorted.length % 2 === 1
              ? sorted[(sorted.length - 1) / 2]
              : (sorted[sorted.length / 2 - 1] + sorted[sorted.length / 2]) / 2;
        return {
          warmup,
          frames: ts.length,
          durationMs: ts.length > 1 ? ts[ts.length - 1] - ts[0] : 0,
          p95: pct(0.95),
          median,
          max: sorted[sorted.length - 1] ?? 0,
          scrollHeight: el.scrollHeight,
          clientHeight: el.clientHeight,
        };
      });

      expect(kq.frames, "BR-08: phải đo được frame sau warm-up").toBeGreaterThan(30);
      expect(kq.durationMs, "BR-08: cửa sổ đo ≥ 2000 ms").toBeGreaterThanOrEqual(2000);

      // D-414: tính `pass` từ **đúng giá trị đã làm tròn** sẽ ghi vào báo cáo, để `stories[].median/max`,
      // `pass` và `tatCaDat` nhất quán với công cụ đọc JSON (`kiem-hieu-nang-datatable.ps1`). Chênh 0,0001 ms
      // do làm tròn không được biến một story đạt thành `pass=false` (ngưỡng 16,7/25 vẫn nguyên).
      const median = Number(kq.median.toFixed(2));
      const max = Number(kq.max.toFixed(2));
      const pass = median <= NGUONG_MEDIAN_MS && max <= NGUONG_MAX_MS;
      perfResults.push({
        id,
        lan,
        browser: browser.browserType().name(),
        browserVersion: browser.version(),
        viewport: "1440x900",
        warmup: kq.warmup,
        frames: kq.frames,
        durationMs: Math.round(kq.durationMs),
        p95: Number(kq.p95.toFixed(2)),
        median,
        max,
        scrollHeight: kq.scrollHeight,
        clientHeight: kq.clientHeight,
        pass,
      });
      console.log(
        `[perf] ${id} · lượt ${lan}/${SO_LAN_MOI_STORY} · p95=${kq.p95.toFixed(2)}ms median=${median.toFixed(2)}ms max=${max.toFixed(2)}ms frames=${kq.frames} · pass=${pass}`,
      );
    });
  }
}

// ─────────────── ③e BR-29 ngân sách chunk Storybook + lazy chunk không nạp ở 20Rows ───────────────
const MARKER_DATATABLE = "ui-datatable__sort";
const MARKER_VIRTUAL = "ui-datatable__virtual-body";

function timTepChunk(marker: string): string {
  const files = fs
    .readdirSync(THU_MUC_ASSETS)
    .filter((file) => file.endsWith(".js"));
  const hits = files.filter((file) =>
    fs.readFileSync(path.join(THU_MUC_ASSETS, file), "utf8").includes(marker),
  );
  expect(hits.length, `BR-29: đúng 1 chunk chứa marker ${marker}`).toBe(1);
  return hits[0];
}

function doKichThuocChunk(file: string): {
  file: string;
  rawBytes: number;
  gzip9Bytes: number;
} {
  const buffer = fs.readFileSync(path.join(THU_MUC_ASSETS, file));
  return {
    file,
    rawBytes: buffer.length,
    gzip9Bytes: zlib.gzipSync(buffer, { level: 9 }).length,
  };
}

let chunkKq:
  | {
      main: { file: string; rawBytes: number; gzip9Bytes: number };
      virtual: { file: string; rawBytes: number; gzip9Bytes: number };
      rows20LoadedVirtualChunk: boolean;
      rows1000LoadedVirtualChunk: boolean;
    }
  | undefined;

test("chunk · BR-29 DataTable chính + chunk lazy ảo hoá (raw/gzip9)", async ({ page }) => {
  const mainFile = timTepChunk(MARKER_DATATABLE);
  const virtualFile = timTepChunk(MARKER_VIRTUAL);

  const requests: string[] = [];
  page.on("request", (request) => requests.push(request.url()));

  // 20Rows KHÔNG được nạp chunk ảo hoá (dưới ngưỡng 200 ⇒ không chạm `lazy()`).
  await moStory(
    page,
    "patterns-datatable--rows-20",
    "light",
    "comfortable",
    storyById("patterns-datatable--rows-20").goc,
  );
  await page.waitForTimeout(300);
  const rows20Loaded = requests.some((url) => url.includes(virtualFile));
  expect(rows20Loaded, "BR-29: story 20Rows không nạp chunk ảo hoá").toBe(false);

  // 1000Rows PHẢI nạp — chứng minh marker nhận diện đúng chunk lazy.
  requests.length = 0;
  await moStory(
    page,
    "patterns-datatable--rows-1000",
    "light",
    "comfortable",
    storyById("patterns-datatable--rows-1000").goc,
  );
  await page.waitForTimeout(300);
  const rows1000Loaded = requests.some((url) => url.includes(virtualFile));
  expect(rows1000Loaded, "BR-29: story 1000Rows nạp chunk ảo hoá qua import()").toBe(true);

  chunkKq = {
    main: doKichThuocChunk(mainFile),
    virtual: doKichThuocChunk(virtualFile),
    rows20LoadedVirtualChunk: rows20Loaded,
    rows1000LoadedVirtualChunk: rows1000Loaded,
  };
  console.log(`[chunk] ${JSON.stringify(chunkKq)}`);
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
        "Patterns+Templates/<46> story §7 — mỗi story quét 2 theme sáng (`data-theme=light`) + tối (`data-theme=dark`) trên static Storybook (axe-core 4.14.1), BR-28/BR-30; thêm `scrollable-region-focusable` cho 2 story 1000Rows (D-360 ⑥)",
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

  // perf BR-08 (median ≤ 16,7 ms VÀ max ≤ 25 ms — D-414; p95 chỉ theo dõi, không chặn;
  // D-415: mỗi story 3 lượt độc lập, đạt khi ≥ 2/3 lượt đạt).
  if (perfResults.length > 0) {
    const soLanTheoStory = new Map<string, number>();
    const soLanDatTheoStory = new Map<string, number>();
    for (const r of perfResults) {
      soLanTheoStory.set(r.id, (soLanTheoStory.get(r.id) ?? 0) + 1);
      if (r.pass) {
        soLanDatTheoStory.set(r.id, (soLanDatTheoStory.get(r.id) ?? 0) + 1);
      }
    }
    // D-415 fail-closed: MỖI story phải có ĐÚNG 3 lượt và ≥ 2 lượt đạt; thiếu lượt ⇒ false.
    const tatCaDat = VIRTUAL_IDS.every(
      (id) =>
        (soLanTheoStory.get(id) ?? 0) === SO_LAN_MOI_STORY &&
        (soLanDatTheoStory.get(id) ?? 0) >= SO_LAN_DAT_TOI_THIEU,
    );

    const baoCaoPerf = {
      taoLuc: new Date().toISOString(),
      nguongMedianMs: NGUONG_MEDIAN_MS,
      nguongMaxMs: NGUONG_MAX_MS,
      nguongP95Ms: NGUONG_P95_MS, // theo dõi, không quyết định (D-414)
      soLanMoiStory: SO_LAN_MOI_STORY,
      soLanDatToiThieu: SO_LAN_DAT_TOI_THIEU,
      phamVi:
        "Playwright Chromium headless, viewport 1440×900 (config story), cuộn `.ui-datatable__scroll` liên tục ≥ 2 s sau warm-up 30 frame; MỖI story 3 lượt độc lập, đạt khi ≥ 2/3 lượt thỏa median ≤ 16,7 ms VÀ max ≤ 25 ms (D-414/D-415; p95 theo dõi, không chặn)",
      stories: perfResults,
      tatCaDat,
    };
    fs.writeFileSync(TEP_PERF, `${JSON.stringify(baoCaoPerf, null, 2)}\n`, "utf8");
    console.log(`[perf-patterns] ghi ${TEP_PERF} · tatCaDat=${tatCaDat}`);
  }

  // ngân sách chunk BR-29 (D-360 ③).
  if (chunkKq) {
    const baoCaoChunk = {
      taoLuc: new Date().toISOString(),
      phamVi:
        "Chunk Storybook tĩnh xác định bằng marker (không theo tên hash); raw + gzip mức 9. Ngân sách route < 200 KB gzip thuộc U45-4/WP-47 (D-360 ③)",
      ...chunkKq,
      nguongRouteGzipKB: 200,
      routeBudget: "nợ U45-4/WP-47 — chưa đo route (WP-45 không chuyển màn)",
    };
    fs.writeFileSync(TEP_CHUNK, `${JSON.stringify(baoCaoChunk, null, 2)}\n`, "utf8");
    console.log(`[chunk-patterns] ghi ${TEP_CHUNK} · ${JSON.stringify(chunkKq)}`);
  }
});
