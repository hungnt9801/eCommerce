/**
 * **Ảnh STORY bộ form WP-46 + axe 2 theme + ĐO PIXEL + màn hẹp 1024** — `UI-46` / `U46-3` (lượt 2)
 * (`docs/ui/06-form-trang-thai.md` §7.2 · §3.7 · §4.3 · BR-24/BR-31/BR-32/BR-35/BR-36).
 *
 * Khuôn tái dùng: `specs-story/patterns.spec.ts` (U45-3).
 *  ① Chụp **82 story chuẩn §7.2** (61 pattern + 21 mẫu trang §7.2) — ảnh `story-pat-<slug>.png`
 *     (tiền tố `story-pat-` KHÔNG đụng `story-prim-*` / `story-*`), sáng + comfortable, 1440×900,
 *     dsf 1, `animations: disabled`, fullPage. `goc` chứng minh render (story rỗng/lỗi ⇒ đỏ).
 *  ② **axe-core 2 theme** (`<html data-theme="light|dark">`) từng story; ghi
 *     `.run/axe-story-forms-summary.json` (cấu trúc như `axe-story-patterns-summary.json`).
 *  ③ **Đo pixel thật (Chromium, KHÔNG jsdom)** → `.run/pixel-story-forms-summary.json`:
 *     - BR-24: control `getBoundingClientRect().height` = **36** comfortable / **32** compact cho
 *       MoneyInput · QuantityInput · PhoneInput · BarcodeInput · SelectAsync trigger · DateRange trigger
 *       (ép compact bằng `[data-density=compact]` trên `<html>`).
 *     - Form 2 cột + rail 320 @1280 → 1 cột @1024 (Tao/CaiDat/TemplateEditor); body không tràn @1024
 *       cho Tao/CaiDat/NhapExcel.
 *     - BR-21: `aria-describedby` trỏ phần tử lỗi + `aria-invalid="true"` trên story
 *       `Patterns/Form ValidationErrors` (đọc DOM thật).
 *  ④ **Story có play function** (ImportWizard + NhapExcel bước > 1): `goc` = `[data-step="<bước>"]`
 *     chứng minh Storybook đã chạy play tới đúng bước; nếu play KHÔNG chạy ⇒ test ĐỎ (không bịa ảnh).
 *
 * 📌 Tất định: `networkidle` + `document.fonts.ready` + tắt transition/animation/scrollbar,
 *    `page.clock.setFixedTime(2026-11-15)`; `maxDiffPixelRatio 0.001`.
 * 📌 axe chỉ THU thập + ghi báo cáo; KHÔNG sửa `packages/ui/src/**` (Q7).
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Locator, type Page } from "@playwright/test";
import { duongAxe, tomTatAxe, type MucAxe } from "../support/axe";

const RUN_DIR = path.resolve(__dirname, "..", ".run");
const TEP_AXE = path.join(RUN_DIR, "axe-story-forms-summary.json");
const TEP_PIXEL = path.join(RUN_DIR, "pixel-story-forms-summary.json");

/** Thời điểm cố định cho mọi story có ngày giờ — ảnh tất định. */
const THOI_DIEM_CO_DINH = new Date("2026-11-15T10:00:00+07:00");

type Theme = "light" | "dark";
type Density = "comfortable" | "compact";

type Story = {
  /** Story id thật trong `packages/ui/storybook-static/index.json`. */
  id: string;
  /** Selector gốc chứng minh story render (bắt story rỗng/lỗi trước mọi phép so ảnh). */
  goc: string;
  /**
   * Tên (accessible name) nút mở hộp thoại — chỉ `ConfirmDialog` Default/RequireTyped/Error
   * khởi đầu đóng sau nút; harness bấm mở để ảnh chuẩn đúng trạng thái dialog §7.2.
   */
  moi?: string;
};

/**
 * **82 story chuẩn `docs/ui/06-form-trang-thai.md` §7.2** — đúng danh sách baseline, không thêm/bớt.
 * (SRS §7.2 liệt kê **82** tên; bảng so `84` trong vé `U46-3` là số làm tròn — ghi rõ ở testplan.)
 * Story ngoài §7.2 (`AllStates` của Form/FormItem/FormErrorSummary, toàn bộ `useApiErrorToast`)
 * KHÔNG đưa vào bộ ảnh chuẩn.
 */
const STORIES: Story[] = [
  // Patterns/Form (4)
  { id: "patterns-form--default", goc: ".ui-form" },
  { id: "patterns-form--validation-errors", goc: ".ui-form" },
  { id: "patterns-form--server-field-errors", goc: ".ui-form" },
  { id: "patterns-form--submitting", goc: ".ui-form" },
  // Patterns/MoneyInput (3)
  { id: "patterns-moneyinput--default", goc: ".ui-money-input" },
  { id: "patterns-moneyinput--edge-cases", goc: ".ui-money-input" },
  { id: "patterns-moneyinput--invalid", goc: ".ui-money-input" },
  // Patterns/QuantityInput (3)
  { id: "patterns-quantityinput--default", goc: ".ui-quantity-input" },
  { id: "patterns-quantityinput--edge-cases", goc: ".ui-quantity-input" },
  { id: "patterns-quantityinput--invalid", goc: ".ui-quantity-input" },
  // Patterns/BarcodeInput (2)
  { id: "patterns-barcodeinput--default", goc: ".ui-barcode-input" },
  { id: "patterns-barcodeinput--scan-enter", goc: ".ui-barcode-input" },
  // Patterns/PhoneInput (2)
  { id: "patterns-phoneinput--default", goc: ".ui-phone-input" },
  { id: "patterns-phoneinput--invalid", goc: ".ui-phone-input" },
  // Patterns/DateRange (3)
  { id: "patterns-daterange--default", goc: ".ui-date-range" },
  { id: "patterns-daterange--invalid-range", goc: ".ui-date-range" },
  { id: "patterns-daterange--empty", goc: ".ui-date-range" },
  // Patterns/SelectAsync (5)
  { id: "patterns-selectasync--default", goc: ".ui-select-async" },
  { id: "patterns-selectasync--loading", goc: ".ui-select-async" },
  { id: "patterns-selectasync--empty", goc: ".ui-select-async" },
  { id: "patterns-selectasync--error", goc: ".ui-select-async" },
  { id: "patterns-selectasync--multiple", goc: ".ui-select-async" },
  // Patterns/EmptyState (3)
  { id: "patterns-emptystate--default", goc: ".ui-empty-state" },
  { id: "patterns-emptystate--with-action", goc: ".ui-empty-state" },
  { id: "patterns-emptystate--compact", goc: ".ui-empty-state" },
  // Patterns/ErrorState (3)
  { id: "patterns-errorstate--default", goc: ".ui-error-state" },
  { id: "patterns-errorstate--with-code", goc: ".ui-error-state" },
  { id: "patterns-errorstate--retrying", goc: ".ui-error-state" },
  // Patterns/PageSkeleton (4)
  { id: "patterns-pageskeleton--list", goc: ".ui-page-skeleton" },
  { id: "patterns-pageskeleton--detail", goc: ".ui-page-skeleton" },
  { id: "patterns-pageskeleton--form", goc: ".ui-page-skeleton" },
  { id: "patterns-pageskeleton--dashboard", goc: ".ui-page-skeleton" },
  // Patterns/ConfirmDialog (4) — 3 story mở dialog bằng nút trigger (Pending mở sẵn)
  { id: "patterns-confirmdialog--default", goc: ".ui-confirm-dialog", moi: "Xoá sản phẩm" },
  { id: "patterns-confirmdialog--require-typed", goc: ".ui-confirm-dialog", moi: "Xoá danh mục" },
  { id: "patterns-confirmdialog--pending", goc: ".ui-confirm-dialog" },
  { id: "patterns-confirmdialog--error", goc: ".ui-confirm-dialog", moi: "Xoá sản phẩm" },
  // Patterns/FileUpload (5)
  { id: "patterns-fileupload--default", goc: ".ui-file-upload" },
  { id: "patterns-fileupload--multiple", goc: ".ui-file-upload" },
  { id: "patterns-fileupload--progress", goc: ".ui-file-upload" },
  { id: "patterns-fileupload--error", goc: ".ui-file-upload" },
  { id: "patterns-fileupload--compact", goc: ".ui-file-upload" },
  // Patterns/ImageGallery (4)
  { id: "patterns-imagegallery--default", goc: ".ui-image-gallery" },
  { id: "patterns-imagegallery--reorder", goc: ".ui-image-gallery" },
  { id: "patterns-imagegallery--empty", goc: ".ui-image-gallery" },
  { id: "patterns-imagegallery--preview", goc: ".ui-image-gallery" },
  // Patterns/ImportWizard (5) — 4 story có play ⇒ goc theo bước
  { id: "patterns-importwizard--upload", goc: '.ui-import-wizard__step[data-step="file"]' },
  { id: "patterns-importwizard--map-columns", goc: '.ui-import-wizard__step[data-step="map"]' },
  { id: "patterns-importwizard--preview-errors", goc: '.ui-import-wizard__step[data-step="preview"]' },
  { id: "patterns-importwizard--confirm", goc: '.ui-import-wizard__step[data-step="confirm"]' },
  { id: "patterns-importwizard--result", goc: '.ui-import-wizard__step[data-step="result"]' },
  // Patterns/Wizard (3)
  { id: "patterns-wizard--default", goc: ".ui-wizard" },
  { id: "patterns-wizard--mid-step", goc: ".ui-wizard" },
  { id: "patterns-wizard--step-error", goc: ".ui-wizard" },
  // Patterns/CascadeSelect (4)
  { id: "patterns-cascadeselect--default", goc: ".ui-cascade-select" },
  { id: "patterns-cascadeselect--loading", goc: ".ui-cascade-select" },
  { id: "patterns-cascadeselect--empty-child", goc: ".ui-cascade-select" },
  { id: "patterns-cascadeselect--error", goc: ".ui-cascade-select" },
  // Patterns/TemplateEditor (4)
  { id: "patterns-templateeditor--default", goc: ".ui-template-editor" },
  { id: "patterns-templateeditor--insert-variable", goc: ".ui-template-editor" },
  { id: "patterns-templateeditor--unknown-variable", goc: ".ui-template-editor" },
  { id: "patterns-templateeditor--preview", goc: ".ui-template-editor" },
  // Templates/CRUD/Tao (4)
  { id: "templates-crud-tao--default", goc: "main" },
  { id: "templates-crud-tao--validation-error", goc: "main" },
  { id: "templates-crud-tao--server-error", goc: "main" },
  { id: "templates-crud-tao--submitting", goc: "main" },
  // Templates/CRUD/Sua (4)
  { id: "templates-crud-sua--default", goc: "main" },
  { id: "templates-crud-sua--dirty", goc: "main" },
  { id: "templates-crud-sua--conflict", goc: "main" },
  { id: "templates-crud-sua--delete-action", goc: "main" },
  // Templates/CRUD/Xoa (4)
  { id: "templates-crud-xoa--default", goc: "main" },
  { id: "templates-crud-xoa--require-typed", goc: "main" },
  { id: "templates-crud-xoa--pending", goc: "main" },
  { id: "templates-crud-xoa--error", goc: "main" },
  // Templates/NhapExcel (5) — 3 story có play ⇒ goc theo bước
  { id: "templates-nhapexcel--upload", goc: "main" },
  { id: "templates-nhapexcel--map-columns", goc: '[data-step="map"]' },
  { id: "templates-nhapexcel--preview-errors", goc: '[data-step="preview"]' },
  { id: "templates-nhapexcel--result", goc: '[data-step="result"]' },
  { id: "templates-nhapexcel--all-or-nothing", goc: "main" },
  // Templates/CaiDat (4)
  { id: "templates-caidat--default", goc: "main" },
  { id: "templates-caidat--dirty", goc: "main" },
  { id: "templates-caidat--saved", goc: "main" },
  { id: "templates-caidat--loading", goc: "main" },
];

/** Quy ước tên ảnh: `story-pat-<id thay "--" bằng "-">.png` (ASCII, khác `story-prim-*`). */
function slug(id: string): string {
  return id.replace(/--/g, "-");
}

/** Ép theme/density/lang trên `<html>` (portal ra `body` kế thừa token đúng theme). */
async function datThuocTinhHtml(
  page: Page,
  theme: Theme,
  density: Density = "comfortable",
): Promise<void> {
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
  // 2 frame để CSS biến token kịp áp (đổi màu/chiều cao).
  await page.evaluate(
    () => new Promise<void>((r) => requestAnimationFrame(() => requestAnimationFrame(() => r()))),
  );
}

/** Mở một story, chờ render + font, ép theme/density, tắt chuyển động/scrollbar. */
async function moStory(
  page: Page,
  id: string,
  theme: Theme,
  density: Density,
  goc: string,
  moi?: string,
): Promise<void> {
  await page.goto(`/iframe.html?id=${id}&viewMode=story`);
  await page.waitForLoadState("networkidle").catch(() => {});

  // Dialog cần mở bằng nút trigger (ConfirmDialog Default/RequireTyped/Error).
  if (moi) {
    const nut = page.getByRole("button", { name: moi }).first();
    await expect(nut, `${id}: nút mở dialog "${moi}" phải hiển thị`).toBeVisible();
    await nut.click();
  }

  // Chờ nội dung story thật (story rỗng/lỗi/play chưa chạy ⇒ dòng này đỏ trước mọi phép so ảnh).
  await expect(page.locator(goc).first(), `${id}: phải render ${goc}`).toBeVisible();

  await datThuocTinhHtml(page, theme, density);

  await page.evaluate(async () => {
    await document.fonts.ready;
  });

  await page.addStyleTag({
    content:
      "html,body,*{scrollbar-width:none!important;transition:none!important;animation:none!important}" +
      "::-webkit-scrollbar{width:0!important;height:0!important;display:none!important}",
  });
}

// ─────────────────────────── ① Ảnh baseline 82 story §7.2 + ② axe 2 theme ───────────────────────────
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
  test(`story · ${s.id} · ảnh + axe sáng/tối`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);

    // ① Ảnh — sáng + comfortable (mặc định baseline).
    await moStory(page, s.id, "light", "comfortable", s.goc, s.moi);
    await expect(page).toHaveScreenshot(`story-pat-${slug(s.id)}.png`, {
      animations: "disabled",
      caret: "hide",
      fullPage: true,
    });

    // ② axe — sáng (đã ở light), rồi tối bằng cách đổi `data-theme` (không nạp lại story).
    await page.addScriptTag({ path: duongAxe() });
    const light = await quetAxe(page);
    ketQuaAxe.push({ ten: slug(s.id), id: s.id, theme: "light", ...light });

    await datThuocTinhHtml(page, "dark", "comfortable");
    const dark = await quetAxe(page);
    ketQuaAxe.push({ ten: slug(s.id), id: s.id, theme: "dark", ...dark });
  });
}

// ─────────────────────────── ③ Đo pixel thật (real browser) ───────────────────────────
type DoPixel = {
  controlHeight: Record<
    string,
    { comfortable: number; compact: number; selector: string }
  >;
  layout: Record<string, { cols: number; railWidth: number | null; viewport: number }>;
  narrow: Record<
    string,
    { scrollWidth: number; clientWidth: number; docScrollWidth: number; docClientWidth: number }
  >;
  aria: {
    invalidCount: number;
    describedByResolved: boolean;
    hasRoleAlert: boolean;
    sample: string[];
  };
};

const doPixel: Partial<DoPixel> = {};

function chieuCao(box: { height: number } | null, nhan: string): number {
  if (box == null) throw new Error(`${nhan}: boundingBox() trả null — phần tử chưa hiển thị`);
  return Math.round(box.height);
}

async function demCotGrid(loc: Locator): Promise<number> {
  const raw = await loc.first().evaluate((el) => getComputedStyle(el).gridTemplateColumns);
  const tracks = raw.split(/\s+/).filter((token) => token.length > 0);
  return tracks.length;
}

/** BR-24 — cao control thật = 36 comfortable / 32 compact. */
const CONTROLS = [
  { ten: "MoneyInput", id: "patterns-moneyinput--default", sel: ".ui-money-input input.ui-input" },
  { ten: "QuantityInput", id: "patterns-quantityinput--default", sel: ".ui-quantity-input input.ui-input" },
  { ten: "PhoneInput", id: "patterns-phoneinput--default", sel: ".ui-phone-input input.ui-input" },
  { ten: "BarcodeInput", id: "patterns-barcodeinput--default", sel: ".ui-barcode-input input.ui-input" },
  { ten: "SelectAsync", id: "patterns-selectasync--default", sel: ".ui-select-async .ui-combobox__trigger" },
  { ten: "DateRange", id: "patterns-daterange--default", sel: ".ui-date-range .ui-datepicker__trigger" },
] as const;

for (const c of CONTROLS) {
  test(`do pixel · ${c.ten} control 36/32 (BR-24)`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, c.id, "light", "comfortable", c.sel);
    const comfort = chieuCao(await page.locator(c.sel).first().boundingBox(), `${c.ten} comfortable`);
    expect(comfort, `BR-24: ${c.ten} comfortable = 36`).toBe(36);

    // Ép compact bằng `[data-density=compact]` trên `<html>` (token --control-h 32).
    await datThuocTinhHtml(page, "light", "compact");
    const compact = chieuCao(await page.locator(c.sel).first().boundingBox(), `${c.ten} compact`);
    expect(compact, `BR-24: ${c.ten} compact = 32`).toBe(32);

    doPixel.controlHeight = {
      ...(doPixel.controlHeight ?? {}),
      [c.ten]: { comfortable: comfort, compact, selector: c.sel },
    };
  });
}

/** BR-31/Tao — 2 cột + rail 320 @1280; 1 cột @1024. */
test("do pixel · Tao 2 cột + rail 320 @1280 / 1 cột @1024 (BR-31/BT-4.3)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  const GRID = "main form.ui-form > div";

  await page.setViewportSize({ width: 1280, height: 900 });
  await moStory(page, "templates-crud-tao--default", "light", "comfortable", "main");
  const cols1280 = await demCotGrid(page.locator(GRID));
  expect(cols1280, "BR-31: Tao @1280 phải 2 cột").toBe(2);
  const rail = await page.locator("main form.ui-form aside").first().boundingBox();
  if (rail == null) throw new Error("BR-31: rail Tao chưa hiển thị — boundingBox() trả null");
  const railW = Math.round(rail.width);
  expect(railW, "BR-31: rail Tao @1280 = 320").toBe(320);

  await page.setViewportSize({ width: 1024, height: 800 });
  await moStory(page, "templates-crud-tao--default", "light", "comfortable", "main");
  const cols1024 = await demCotGrid(page.locator(GRID));
  expect(cols1024, "BR-31: Tao @1024 về 1 cột").toBe(1);

  doPixel.layout = {
    ...(doPixel.layout ?? {}),
    "Tao@1280": { cols: cols1280, railWidth: railW, viewport: 1280 },
    "Tao@1024": { cols: cols1024, railWidth: null, viewport: 1024 },
  };
});

/** BR-31/CaiDat — 240px nav + nội dung @1280; 1 cột (nav thay bằng Select) @1024. */
test("do pixel · CaiDat nav 240 @1280 / 1 cột @1024 (BR-31/§4.3)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  const NAV = 'main nav[aria-label="Mục cài đặt"]';

  await page.setViewportSize({ width: 1280, height: 900 });
  await moStory(page, "templates-caidat--default", "light", "comfortable", "main");
  await expect(page.locator(NAV)).toBeVisible();
  const grid1280 = await demCotGrid(page.locator(NAV).locator("xpath=.."));
  expect(grid1280, "BR-31: CaiDat @1280 phải 2 cột").toBe(2);
  const navBox = await page.locator(NAV).first().boundingBox();
  if (navBox == null) throw new Error("BR-31: nav CaiDat chưa hiển thị — boundingBox() trả null");
  const navW = Math.round(navBox.width);
  expect(navW, "BR-31: nav CaiDat @1280 = 240").toBe(240);

  await page.setViewportSize({ width: 1024, height: 800 });
  await moStory(page, "templates-caidat--default", "light", "comfortable", "main");
  expect(await page.locator(NAV).count(), "BR-31: CaiDat @1024 nav đổi thành Select").toBe(0);

  doPixel.layout = {
    ...(doPixel.layout ?? {}),
    "CaiDat@1280": { cols: grid1280, railWidth: navW, viewport: 1280 },
    "CaiDat@1024": { cols: 1, railWidth: null, viewport: 1024 },
  };
});

/** BR-31/TemplateEditor — `.ui-template-editor__grid` 2 cột @1280 → 1 cột @1024 (CSS media query). */
test("do pixel · TemplateEditor grid 2 cột @1280 / 1 cột @1024 (BR-31/§4.3)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  const GRID = ".ui-template-editor__grid";

  await page.setViewportSize({ width: 1280, height: 900 });
  await moStory(page, "patterns-templateeditor--default", "light", "comfortable", GRID);
  const cols1280 = await demCotGrid(page.locator(GRID));
  expect(cols1280, "BR-31: TemplateEditor @1280 phải 2 cột").toBe(2);

  await page.setViewportSize({ width: 1024, height: 800 });
  await moStory(page, "patterns-templateeditor--default", "light", "comfortable", GRID);
  const cols1024 = await demCotGrid(page.locator(GRID));
  expect(cols1024, "BR-31: TemplateEditor @1024 về 1 cột").toBe(1);

  doPixel.layout = {
    ...(doPixel.layout ?? {}),
    "TemplateEditor@1280": { cols: cols1280, railWidth: null, viewport: 1280 },
    "TemplateEditor@1024": { cols: cols1024, railWidth: null, viewport: 1024 },
  };
});

/** BR-31 — body không tràn ngang @1024 cho Tao/CaiDat/NhapExcel. */
for (const id of [
  "templates-crud-tao--default",
  "templates-caidat--default",
  "templates-nhapexcel--upload",
] as const) {
  test(`narrow · 1024 · ${id} · không tràn ngang body (BR-31)`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await page.setViewportSize({ width: 1024, height: 800 });
    await moStory(page, id, "light", "comfortable", "main");

    const m = await page.evaluate(() => ({
      scrollWidth: document.body.scrollWidth,
      clientWidth: document.body.clientWidth,
      docScrollWidth: document.documentElement.scrollWidth,
      docClientWidth: document.documentElement.clientWidth,
    }));
    expect(m.scrollWidth, `BR-31: ${id} body.scrollWidth ${m.scrollWidth} <= clientWidth ${m.clientWidth}`).toBeLessThanOrEqual(
      m.clientWidth,
    );
    expect(
      m.docScrollWidth,
      `BR-31: ${id} documentElement.scrollWidth ${m.docScrollWidth} <= ${m.docClientWidth}`,
    ).toBeLessThanOrEqual(m.docClientWidth);

    doPixel.narrow = { ...(doPixel.narrow ?? {}), [id]: m };
  });
}

/** BR-21 — `aria-describedby` trỏ phần tử lỗi + `aria-invalid="true"` trên Form ValidationErrors. */
test("aria · Form ValidationErrors aria-describedby + aria-invalid (BR-21)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  await moStory(page, "patterns-form--validation-errors", "light", "comfortable", ".ui-form");

  const invalids = page.locator('.ui-form [aria-invalid="true"]');
  const invalidCount = await invalids.count();
  expect(invalidCount, "BR-21: phải có ô aria-invalid=true sau submit rỗng").toBeGreaterThan(0);

  const sample: string[] = [];
  let describedByResolved = true;
  const n = invalidCount;
  for (let i = 0; i < n; i += 1) {
    const el = invalids.nth(i);
    await expect(el, "BR-21: ô lỗi phải aria-invalid=true").toHaveAttribute("aria-invalid", "true");
    const describedBy = await el.getAttribute("aria-describedby");
    expect(describedBy, "BR-21: ô lỗi phải có aria-describedby").toBeTruthy();
    sample.push(describedBy ?? "");
    for (const id of (describedBy ?? "").split(/\s+/).filter(Boolean)) {
      const target = page.locator(`#${id}`);
      const count = await target.count();
      if (count === 0) describedByResolved = false;
      expect(count, `BR-21: aria-describedby trỏ #${id} phải tồn tại`).toBeGreaterThanOrEqual(1);
    }
  }

  const alertCount = await page.locator('.ui-form [role="alert"]').count();
  const hasRoleAlert = alertCount > 0;
  expect(hasRoleAlert, "BR-21: lỗi field/tóm tắt phải role=alert").toBe(true);

  doPixel.aria = { invalidCount, describedByResolved, hasRoleAlert, sample };
});

// ─────────────────────────── Ghi báo cáo axe + pixel ───────────────────────────
test.afterAll(() => {
  fs.mkdirSync(RUN_DIR, { recursive: true });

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
        "Patterns+Templates/<82> story §7.2 — mỗi story quét 2 theme sáng (`data-theme=light`) + tối (`data-theme=dark`) trên static Storybook (axe-core 4.14.1), BR-33/BR-36; UI-46/U46-3",
      stories: ketQuaAxe,
      tong: {
        dem: tong,
        soViPham,
        soLuotViPham: soViPham,
        demRule,
        soStory: new Set(ketQuaAxe.map((r) => r.id)).size,
        soLuotQuet: ketQuaAxe.length,
      },
      nghiemTrong,
    };
    fs.writeFileSync(TEP_AXE, `${JSON.stringify(baoCaoAxe, null, 2)}\n`, "utf8");
    console.log(
      `[axe-forms] ${ketQuaAxe.length} lượt (story×theme) · TỔNG ${JSON.stringify(tong)} · rule=${JSON.stringify(demRule)} · serious/critical=${nghiemTrong.length} lượt · ghi ${TEP_AXE}`,
    );
  }

  if (Object.keys(doPixel).length > 0) {
    const baoCaoPixel = { taoLuc: new Date().toISOString(), ...doPixel };
    fs.writeFileSync(TEP_PIXEL, `${JSON.stringify(baoCaoPixel, null, 2)}\n`, "utf8");
    console.log(`[pixel-forms] ghi ${TEP_PIXEL} · ${JSON.stringify(doPixel)}`);
  }
});
