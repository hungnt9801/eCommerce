/**
 * **Ảnh STORY 36 primitive + lớp phủ mở + axe 2 theme + ĐO PIXEL + font BR-25** — `UI-44` / `U44-v3` (`docs/ui/04-primitive.md` + `docs/ui/04b-primitive-bo-sung.md`).
 *
 * 🔑 Mục đích (vòng `qa` `U44-v3`, mở rộng 24 → 36):
 *  ① Chụp story `AllStates` của **36 primitive** (`primitives-*--all-states`) — mỗi story nhúng 3 khối
 *     sáng / tối / compact trong MỘT DOM ⇒ `fullPage:true` phủ cả 3 trạng thái trong 1 ảnh.
 *     Ảnh chuẩn `story-prim-<ten>-states.png` (tiền tố `story-prim-` KHÔNG đụng ảnh `story-*` của Tokens).
 *  ② **Lớp phủ portal ra `body`** (Tooltip/Popover/DropdownMenu/Dialog/AlertDialog/Drawer/Toast/Combobox/DatePicker):
 *     story `AllStates` chỉ hiện NÚT MỞ ⇒ mở overlay (click/hover trigger), ép `data-theme`/`data-density`
 *     trên `<html>` trước khi chụp để **nội dung portal đúng theme** (nợ #6 `handover-n135.md` §5), chụp
 *     sáng + tối (`story-prim-<ten>-open-light.png` / `-open-dark.png`).
 *  ③ **axe-core** quét `AllStates` của 36 primitive 1 lần mỗi story (DOM đã chứa cả 3 khối `data-theme`
 *     riêng ⇒ 1 lần quét phủ sáng + tối + compact), ghi `.run/axe-story-primitives-summary.json`.
 *  ④ **Đo pixel thật** bằng `boundingBox()` (Playwright, KHÔNG `getComputedStyle` jsdom): Tabs 38/34,
 *     Dialog sm/md/lg 400/520/720, Drawer 400, control-h 36/32 (Button/Input/Select), DatePicker `dd/MM/YYYY`
 *     + nhãn `vi`/`en` (nợ #4), Toast `aria-live` polite/assertive (nợ #5). Ghi `.run/pixel-story-primitives-summary.json`.
 *  ⑤ **BR-25 (font Storybook = Inter)** — mỗi story, cả **sáng + tối**: `body` computed `font-family` bắt đầu bằng
 *     `Inter`, `.ui-btn` (nếu có) cũng chứa `Inter`, VÀ `document.fonts` có FontFace `Inter` `status==="loaded"`
 *     (khẳng định fontsource nạp thật — negative control bỏ import ⇒ đỏ). Không chụp ảnh trong test này.
 *  ⑥ **Ảnh SHOWCASE mẫu màn** (`S6`/BR-27): `showcase-{danhsachdonhang,formphieu,hopthoai}--default` ở sáng,
 *     comfortable ⇒ `story-showcase-<ten>.png`.
 *
 * 📌 Tất định như `tokens.spec.ts`: `networkidle` + `document.fonts.ready` + tắt transition/animation/scrollbar,
 *    `maxDiffPixelRatio 0.001`; thêm `page.clock.setFixedTime(2026-11-15)` để lịch DatePicker không phụ thuộc
 *    tháng chạy thật (ảnh + nhãn tháng tất định).
 *
 * 📌 Mở story bằng `/iframe.html?id=<id>&viewMode=story`; server `support/storybook-server.mjs` phục vụ
 *    `packages/ui/storybook-static` ở cổng 6106 (config `playwright.story.config.ts`).
 */
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Page } from "@playwright/test";
import { duongAxe, tomTatAxe, type MucAxe } from "../support/axe";

const TEP_AXE = path.resolve(__dirname, "..", ".run", "axe-story-primitives-summary.json");
const TEP_PIXEL = path.resolve(__dirname, "..", ".run", "pixel-story-primitives-summary.json");

/** Thời điểm cố định cho lịch DatePicker (tháng 11/2026) — tất định ảnh + nhãn tháng. */
const THOI_DIEM_CO_DINH = new Date("2026-11-15T10:00:00+07:00");

type Theme = "light" | "dark";
type Density = "comfortable" | "compact";

/** Văn bản có trong mọi `AllStates` (StateBlock sáng đầu tiên) — chứng minh story render, ca không rỗng. */
const CHUOI_RENDER = "Sáng — comfortable";

type Primitive = {
  /** ten dùng cho tên ảnh `story-prim-<ten>-states.png`. */
  ten: string;
  id: string;
  /** selector gốc chứng minh primitive đã render trong khối sáng (section đầu). */
  goc: string;
};

/** 36 primitive — story id thật đọc từ `packages/ui/storybook-static/index.json` (build U44-k2). */
const PRIMITIVES: Primitive[] = [
  { ten: "accordion", id: "primitives-accordion--all-states", goc: ".ui-accordion" },
  { ten: "alert", id: "primitives-alert--all-states", goc: ".ui-alert" },
  { ten: "alert-dialog", id: "primitives-alertdialog--all-states", goc: ".ui-btn" },
  { ten: "avatar", id: "primitives-avatar--all-states", goc: ".ui-avatar" },
  { ten: "badge", id: "primitives-badge--all-states", goc: ".ui-badge" },
  { ten: "breadcrumb", id: "primitives-breadcrumb--all-states", goc: ".ui-breadcrumb" },
  { ten: "button", id: "primitives-button--all-states", goc: ".ui-btn" },
  { ten: "card", id: "primitives-card--all-states", goc: ".ui-card" },
  { ten: "checkbox", id: "primitives-checkbox--all-states", goc: ".ui-checkbox" },
  { ten: "combobox", id: "primitives-combobox--all-states", goc: ".ui-combobox__trigger" },
  { ten: "date-picker", id: "primitives-datepicker--all-states", goc: ".ui-datepicker__trigger" },
  { ten: "description-list", id: "primitives-descriptionlist--all-states", goc: ".ui-desc-list" },
  { ten: "dialog", id: "primitives-dialog--all-states", goc: ".ui-btn" },
  { ten: "drawer", id: "primitives-drawer--all-states", goc: ".ui-btn" },
  { ten: "dropdown-menu", id: "primitives-dropdownmenu--all-states", goc: ".ui-btn" },
  { ten: "form-field", id: "primitives-formfield--all-states", goc: ".ui-form-field" },
  { ten: "icon-button", id: "primitives-iconbutton--all-states", goc: ".ui-icon-btn" },
  { ten: "input", id: "primitives-input--all-states", goc: ".ui-input" },
  { ten: "kbd", id: "primitives-kbd--all-states", goc: ".ui-kbd" },
  { ten: "link", id: "primitives-link--all-states", goc: ".ui-link" },
  { ten: "popover", id: "primitives-popover--all-states", goc: ".ui-btn" },
  { ten: "progress", id: "primitives-progress--all-states", goc: ".ui-progress" },
  { ten: "radio", id: "primitives-radio--all-states", goc: ".ui-radio" },
  { ten: "rating", id: "primitives-rating--all-states", goc: ".ui-rating" },
  { ten: "select", id: "primitives-select--all-states", goc: ".ui-select__trigger" },
  { ten: "separator", id: "primitives-separator--all-states", goc: ".ui-separator" },
  { ten: "skeleton", id: "primitives-skeleton--all-states", goc: ".ui-skeleton" },
  { ten: "spinner", id: "primitives-spinner--all-states", goc: ".ui-spinner" },
  { ten: "steps", id: "primitives-steps--all-states", goc: ".ui-steps" },
  { ten: "switch", id: "primitives-switch--all-states", goc: ".ui-switch" },
  { ten: "table", id: "primitives-table--all-states", goc: ".ui-table-container" },
  { ten: "tabs", id: "primitives-tabs--all-states", goc: ".ui-tabs__trigger" },
  { ten: "textarea", id: "primitives-textarea--all-states", goc: ".ui-textarea" },
  { ten: "toast", id: "primitives-toast--all-states", goc: ".ui-btn" },
  { ten: "toggle-group", id: "primitives-togglegroup--all-states", goc: ".ui-toggle-group" },
  { ten: "tooltip", id: "primitives-tooltip--all-states", goc: ".ui-btn" },
];

/** Mở một story, ép theme/density trên `<html>`, chờ render + font, tắt chuyển động/scrollbar (như tokens.spec). */
async function moStory(
  page: Page,
  id: string,
  theme: Theme,
  density: Density,
  doiChuoi: string,
): Promise<void> {
  await page.goto(`/iframe.html?id=${id}&viewMode=story`);
  await page.waitForLoadState("networkidle").catch(() => {});

  // Chờ nội dung story thật (story lỗi ⇒ dòng này đỏ trước mọi phép so ảnh).
  await expect(page.getByText(doiChuoi, { exact: false }).first()).toBeVisible();

  // Ép theme/mật độ/ngôn ngữ trên `<html>` — portal ra `body` kế thừa token đúng theme (nợ #6).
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

// ─────────────────────────── ① Ảnh AllStates (24 primitive) ───────────────────────────
for (const p of PRIMITIVES) {
  test(`prim · ${p.ten} · states`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, p.id, "light", "comfortable", CHUOI_RENDER);

    // Khối sáng phải có primitive thật (bắt story rỗng/lỗi).
    const soGoc = await page.locator("section").first().locator(p.goc).count();
    expect(soGoc, `${p.ten}: primitive phải render trong khối sáng (${p.goc})`).toBeGreaterThan(0);

    // 3 khối sáng/tối/compact trong 1 DOM — fullPage phủ cả 3.
    const soKhoi = await page.locator("section[data-theme], section[data-density]").count();
    expect(soKhoi, `${p.ten}: AllStates phải có ≥ 3 khối trạng thái`).toBeGreaterThanOrEqual(3);

    await expect(page).toHaveScreenshot(`story-prim-${p.ten}-states.png`, {
      animations: "disabled",
      caret: "hide",
      fullPage: true,
    });
  });
}

// ─────────────────────────── ② Ảnh lớp phủ mở (portal) sáng + tối ───────────────────────────
/** Chỉ số khối trạng thái để mở trigger: sáng = khối 0, tối = khối 1 (data-theme="dark"). */
const KHOI: Record<Theme, number> = { light: 0, dark: 1 };

async function moPopover(page: Page, i: number, ten: string, the: string): Promise<void> {
  const trigger = page.locator("section").nth(i).locator("button").first();
  await trigger.click();
  await expect(page.locator(the).first(), `${ten}: ${the} phải mở`).toBeVisible();
}

type LopPhu = { ten: string; id: string };

const LOP_PHU: LopPhu[] = [
  { ten: "tooltip", id: "primitives-tooltip--all-states" },
  { ten: "popover", id: "primitives-popover--all-states" },
  { ten: "dropdown-menu", id: "primitives-dropdownmenu--all-states" },
  { ten: "dialog", id: "primitives-dialog--all-states" },
  { ten: "alert-dialog", id: "primitives-alertdialog--all-states" },
  { ten: "drawer", id: "primitives-drawer--all-states" },
  { ten: "combobox", id: "primitives-combobox--all-states" },
  { ten: "date-picker", id: "primitives-datepicker--all-states" },
];

/** Mở lớp phủ theo `ten` trên khối thứ `i`; chờ portal xuất hiện. */
async function moLopPhu(page: Page, ten: string, i: number): Promise<void> {
  switch (ten) {
    case "tooltip": {
      // Tooltip mở sau 300ms hover/focus — hover trigger, chờ bong bóng.
      await page.locator("section").nth(i).locator("button").first().hover();
      await expect(page.locator(".ui-tooltip").first()).toBeVisible({ timeout: 5_000 });
      return;
    }
    case "popover":
      await moPopover(page, i, ten, ".ui-popover");
      return;
    case "dropdown-menu":
      await moPopover(page, i, ten, ".ui-dropdown");
      return;
    case "dialog":
      await moPopover(page, i, ten, ".ui-dialog");
      return;
    case "alert-dialog":
      await moPopover(page, i, ten, ".ui-alert-dialog");
      return;
    case "drawer":
      await moPopover(page, i, ten, ".ui-drawer");
      return;
    case "combobox":
      await moPopover(page, i, ten, ".ui-combobox__popup");
      return;
    case "date-picker":
      await moPopover(page, i, ten, ".rdp-root");
      return;
    default:
      throw new Error(`lớp phủ chưa có hàm mở: ${ten}`);
  }
}

for (const lp of LOP_PHU) {
  for (const theme of ["light", "dark"] as const) {
    test(`prim · ${lp.ten} · open ${theme}`, async ({ page }) => {
      await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
      await moStory(page, lp.id, theme, "comfortable", CHUOI_RENDER);
      await moLopPhu(page, lp.ten, KHOI[theme]);
      await expect(page).toHaveScreenshot(`story-prim-${lp.ten}-open-${theme}.png`, {
        animations: "disabled",
        caret: "hide",
        fullPage: false,
      });
    });
  }
}

// Toast: dùng story `Default` (MỘT ToastProvider) — `AllStates` nhúng 3 provider cùng đăng ký sonner toàn cục
// nên 1 toast sẽ nhân bản 3 lần; `Default` cho ảnh 1 toast tất định, portal vẫn ra `body`.
for (const theme of ["light", "dark"] as const) {
  test(`prim · toast · open ${theme}`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, "primitives-toast--default", theme, "comfortable", "Success");
    // Tối chụp toast error (assertive) để phủ cả nhánh nợ #5; sáng chụp success.
    const nhan = theme === "light" ? "Success" : "Error";
    await page.getByRole("button", { name: nhan, exact: true }).click();
    await expect(page.locator(".ui-toast").first(), "toast phải hiện").toBeVisible();
    await expect(page).toHaveScreenshot(`story-prim-toast-open-${theme}.png`, {
      animations: "disabled",
      caret: "hide",
      fullPage: false,
    });
  });
}

// ─────────────────────────── ②b Ảnh SHOWCASE mẫu màn (S6 — BR-27) ───────────────────────────
/** 3 mẫu màn (`packages/ui/src/showcase/*`) — sáng, comfortable. */
const SHOWCASE: Array<{ id: string; chuoi: string; anh: string }> = [
  { id: "showcase-danhsachdonhang--default", chuoi: "Đơn hàng", anh: "story-showcase-danhsachdonhang.png" },
  { id: "showcase-formphieu--default", chuoi: "Phiếu nhập kho", anh: "story-showcase-formphieu.png" },
  { id: "showcase-hopthoai--default", chuoi: "Hộp thoại", anh: "story-showcase-hopthoai.png" },
];

for (const sc of SHOWCASE) {
  test(`showcase · ${sc.id} · ảnh`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, sc.id, "light", "comfortable", sc.chuoi);
    await expect(page).toHaveScreenshot(sc.anh, {
      animations: "disabled",
      caret: "hide",
      fullPage: false,
    });
  });
}

// ─────────────────────────── ②c BR-25 · font Storybook = Inter (sáng + tối) ───────────────────────────
/**
 * **BR-25** (`D-356`): Storybook nạp font **Inter thật** (fontsource) cho `body` và `.ui-btn`, cả sáng lẫn tối,
 * trên **mọi** story. Ngoài computed `font-family`, khẳng định `document.fonts` có FontFace `Inter` đã `loaded`
 * — để negative control **bỏ import fontsource** thật sự làm đỏ (không chỉ dựa vào chuỗi fallback).
 */
const FONT_INTER = /^["']?Inter/;

for (const p of PRIMITIVES) {
  test(`prim · ${p.ten} · fontFamily BR-25`, async ({ page }) => {
    for (const theme of ["light", "dark"] as const) {
      await moStory(page, p.id, theme, "comfortable", CHUOI_RENDER);

      // body computed font-family phải bắt đầu bằng Inter (giống app: `--font` → Inter).
      const bodyFamily = await page.evaluate(() => getComputedStyle(document.body).fontFamily);
      expect(
        FONT_INTER.test(bodyFamily.trim()),
        `${p.ten}/${theme}: body font-family bắt đầu bằng Inter (đo: "${bodyFamily}")`,
      ).toBe(true);

      // Inter đã NẠP thật — negative control bỏ `@fontsource/inter/*` ⇒ dòng này đỏ.
      const interLoaded = await page.evaluate(() =>
        [...document.fonts].some((f) => f.family.includes("Inter") && f.status === "loaded"),
      );
      expect(interLoaded, `${p.ten}/${theme}: FontFace Inter đã loaded (document.fonts)`).toBe(true);

      // Story có `.ui-btn` ⇒ chính control cũng dùng Inter (story không có nút thì bỏ qua).
      const btn = page.locator(".ui-btn").first();
      if ((await btn.count()) > 0) {
        const btnFamily = await btn.evaluate((el) => getComputedStyle(el).fontFamily);
        expect(
          btnFamily.includes("Inter"),
          `${p.ten}/${theme}: .ui-btn font-family chứa Inter (đo: "${btnFamily}")`,
        ).toBe(true);
      }
    }
  });
}

// ─────────────────────────── ③ axe-core trên AllStates (36 primitive) ───────────────────────────
type ViPham = { id: string; impact: string | null; help: string; nodes: string[] };
type KqStory = {
  ten: string;
  id: string;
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

for (const p of PRIMITIVES) {
  test(`axe · prim · ${p.ten}`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, p.id, "light", "comfortable", CHUOI_RENDER);
    // Mỗi story có 3 khối data-theme riêng (sáng/tối/compact) ⇒ quét cả DOM 1 lần phủ cả 2 theme.
    const { dem, viol } = await quetAxe(page);
    ketQuaAxe.push({ ten: p.ten, id: p.id, dem, viol });

    // A-08: chữ lỗi `#ui-field-…-error` (mọi theme) phải 0 `color-contrast` sau `D-355`.
    if (p.ten === "form-field") {
      const nodeLoi = (viol.find((v) => v.id === "color-contrast")?.nodeTargets ?? []).filter((t) =>
        t.includes("-error"),
      );
      expect(nodeLoi, "A-08: #ui-field-…-error phải 0 color-contrast (D-355)").toEqual([]);
    }
  });
}

// ────────────────── ③b axe khi MỞ lớp phủ — theme tối + trạng thái lỗi (A-08) ──────────────────
/**
 * **A-08** — nội dung lớp phủ (portal ra `body`) KHÔNG có trong DOM tới khi mở ⇒ phép quét `③` bỏ sót.
 * Mở thật ở theme tối (`<html data-theme="dark">`, `moStory` ép lên `<html>` ⇒ portal kế thừa token tối),
 * quét lại; khẳng định các node vừa vá `D-355` (`.ui-combobox__status--error`, `.ui-dropdown__item--danger`,
 * `#ui-field-…-error`) **0** `color-contrast` và toàn bộ **0** `label-content-name-mismatch`
 * (nợ `DatePicker.stories.tsx:96` `labels.ariaLabel` đã vá).
 */
const ketQuaAxeMo: KqStory[] = [];

async function quetMo(
  page: Page,
  ten: string,
  id: string,
  mo: () => Promise<void>,
): Promise<KqStory> {
  await mo();
  const { dem, viol } = await quetAxe(page);
  const kq: KqStory = { ten, id, dem, viol };
  ketQuaAxeMo.push(kq);
  return kq;
}

/** Các `nodeTarget` của `color-contrast` chứa `selector` (rỗng = đạt). */
function nodeContrast(viol: KqStory["viol"], selector: string): string[] {
  return (viol.find((v) => v.id === "color-contrast")?.nodeTargets ?? []).filter((t) =>
    t.includes(selector),
  );
}

test("axe · mở · combobox · error · tối (A-08)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  await moStory(
    page,
    "primitives-combobox--default&args=error:true",
    "dark",
    "comfortable",
    "Chọn sản phẩm",
  );
  const kq = await quetMo(page, "combobox-mo-error-toi", "primitives-combobox--default", async () => {
    await page.locator(".ui-combobox__trigger").first().click();
    await expect(page.locator(".ui-combobox__status--error").first(), "combobox error phải mở").toBeVisible();
  });
  expect(
    nodeContrast(kq.viol, "ui-combobox__status--error"),
    "A-08: .ui-combobox__status--error 0 color-contrast",
  ).toEqual([]);
  expect(
    kq.viol.filter((v) => v.id === "label-content-name-mismatch"),
    "combobox mở tối: 0 label-content-name-mismatch",
  ).toEqual([]);
});

for (const lp of LOP_PHU) {
  test(`axe · mở · ${lp.ten} · tối (A-08)`, async ({ page }) => {
    await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
    await moStory(page, lp.id, "dark", "comfortable", CHUOI_RENDER);
    const kq = await quetMo(page, `${lp.ten}-mo-toi`, lp.id, async () => {
      await moLopPhu(page, lp.ten, KHOI.dark);
    });
    if (lp.ten === "dropdown-menu") {
      expect(
        nodeContrast(kq.viol, "ui-dropdown__item--danger"),
        "A-08: .ui-dropdown__item--danger 0 color-contrast",
      ).toEqual([]);
    }
    expect(
      kq.viol.filter((v) => v.id === "label-content-name-mismatch"),
      `${lp.ten} mở tối: 0 label-content-name-mismatch`,
    ).toEqual([]);
  });
}

test("axe · mở · toast · tối (A-08)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  await moStory(page, "primitives-toast--default", "dark", "comfortable", "Success");
  const kq = await quetMo(page, "toast-mo-toi", "primitives-toast--default", async () => {
    await page.getByRole("button", { name: "Error", exact: true }).click();
    await expect(page.locator(".ui-toast").first(), "toast phải hiện").toBeVisible();
  });
  expect(
    kq.viol.filter((v) => v.id === "label-content-name-mismatch"),
    "toast mở tối: 0 label-content-name-mismatch",
  ).toEqual([]);
});

// ─────────────────────────── ④ Đo pixel thật (boundingBox) ───────────────────────────
type DoPixel = {
  tabComfort: number;
  tabCompact: number;
  dialog: { sm: number; md: number; lg: number };
  drawer: number;
  controlH: { button: [number, number]; input: [number, number]; select: [number, number] };
  datePicker: { triggerText: string; viMonth: string; viWeekday: string; enMonth: string; enWeekday: string };
  toast: { lightLive: string; darkLive: string; width: number; lightText: string };
};

const doPixel: Partial<DoPixel> = {};

function chieuCao(box: { height: number } | null): number {
  if (box == null) throw new Error("boundingBox() trả null — phần tử chưa hiển thị");
  return Math.round(box.height);
}
function chieuRong(box: { width: number } | null): number {
  if (box == null) throw new Error("boundingBox() trả null — phần tử chưa hiển thị");
  return Math.round(box.width);
}

test("do pixel · tabs + control-h (comfortable/compact)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);
  await moStory(page, "primitives-tabs--all-states", "light", "comfortable", CHUOI_RENDER);

  const tabComfort = chieuCao(await page.locator("section").nth(0).locator(".ui-tabs__trigger").first().boundingBox());
  const tabCompact = chieuCao(await page.locator("section").nth(2).locator(".ui-tabs__trigger").first().boundingBox());
  // §3.2.15 / D-354: comfortable 38, compact 34.
  expect(tabComfort, "Tabs trigger comfortable = 38px").toBe(38);
  expect(tabCompact, "Tabs trigger compact = 34px").toBe(34);

  // control-h 36 comfortable / 32 compact — đo Button, Input, Select trigger.
  await moStory(page, "primitives-button--all-states", "light", "comfortable", CHUOI_RENDER);
  const btn: [number, number] = [
    chieuCao(await page.locator("section").nth(0).locator(".ui-btn--md").first().boundingBox()),
    chieuCao(await page.locator("section").nth(2).locator(".ui-btn--md").first().boundingBox()),
  ];

  await moStory(page, "primitives-input--all-states", "light", "comfortable", CHUOI_RENDER);
  const inp: [number, number] = [
    chieuCao(await page.locator("section").nth(0).locator(".ui-input").first().boundingBox()),
    chieuCao(await page.locator("section").nth(2).locator(".ui-input").first().boundingBox()),
  ];

  await moStory(page, "primitives-select--all-states", "light", "comfortable", CHUOI_RENDER);
  const sel: [number, number] = [
    chieuCao(await page.locator("section").nth(0).locator(".ui-select__trigger").first().boundingBox()),
    chieuCao(await page.locator("section").nth(2).locator(".ui-select__trigger").first().boundingBox()),
  ];

  expect(btn, "Button md = 36/32").toEqual([36, 32]);
  expect(inp, "Input = 36/32").toEqual([36, 32]);
  expect(sel, "Select trigger = 36/32").toEqual([36, 32]);

  doPixel.tabComfort = tabComfort;
  doPixel.tabCompact = tabCompact;
  doPixel.controlH = { button: btn, input: inp, select: sel };
});

test("do pixel · dialog sm/md/lg + drawer 400", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);

  const dialogSizes: Array<{ size: "sm" | "md" | "lg"; ky: number }> = [
    { size: "sm", ky: 400 },
    { size: "md", ky: 520 },
    { size: "lg", ky: 720 },
  ];
  const ketQua: { sm: number; md: number; lg: number } = { sm: 0, md: 0, lg: 0 };

  for (const d of dialogSizes) {
    await moStory(
      page,
      `primitives-dialog--default&args=size:${d.size}`,
      "light",
      "comfortable",
      "Mở hộp thoại",
    );
    await page.getByRole("button", { name: "Mở hộp thoại" }).first().click();
    const dialog = page.locator(".ui-dialog").first();
    await expect(dialog, `Dialog ${d.size} phải mở`).toBeVisible();
    const w = chieuRong(await dialog.boundingBox());
    expect(w, `Dialog max-width ${d.size} = ${d.ky}px`).toBe(d.ky);
    ketQua[d.size] = w;
  }

  // Drawer width mặc định 400 (prop `width`).
  await moStory(page, "primitives-drawer--all-states", "light", "comfortable", CHUOI_RENDER);
  await page.locator("section").nth(0).locator("button").first().click();
  const drawer = page.locator(".ui-drawer").first();
  await expect(drawer, "Drawer phải mở").toBeVisible();
  const wDrawer = chieuRong(await drawer.boundingBox());
  expect(wDrawer, "Drawer width = 400px").toBe(400);

  doPixel.dialog = ketQua;
  doPixel.drawer = wDrawer;
});

test("do pixel · datepicker dd/MM/YYYY + nhãn vi/en (nợ #4)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);

  // vi — mở lịch, đọc nhãn tháng/thứ, chọn ngày 15 ⇒ trigger dd/MM/YYYY.
  await moStory(page, "primitives-datepicker--default", "light", "comfortable", "Chọn ngày");
  await page.locator(".ui-datepicker__trigger").first().click();
  const calVi = page.locator(".rdp-root").first();
  await expect(calVi, "lịch vi phải mở").toBeVisible();
  const viMonth = (await page.locator(".rdp-month_caption").first().innerText()).trim();
  const viWeekday = (await page.locator(".rdp-weekday").first().innerText()).trim();
  expect(viMonth.toLowerCase(), `nhãn tháng vi phải có "tháng" (đo: "${viMonth}")`).toContain("tháng");

  const ngay15 = page.locator(".rdp-day:not(.rdp-outside) .rdp-day_button", { hasText: /^15$/ }).first();
  await ngay15.click();
  const triggerText = (await page.locator(".ui-datepicker__value").first().innerText()).trim();
  expect(triggerText, "DatePicker trigger hiển thị dd/MM/YYYY").toBe("15/11/2026");

  // en — nhãn lịch tiếng Anh (nợ #4: map en*→enUS).
  await moStory(
    page,
    "primitives-datepicker--default&args=locale:en",
    "light",
    "comfortable",
    "Chọn ngày",
  );
  await page.locator(".ui-datepicker__trigger").first().click();
  await expect(page.locator(".rdp-root").first(), "lịch en phải mở").toBeVisible();
  const enMonth = (await page.locator(".rdp-month_caption").first().innerText()).trim();
  const enWeekday = (await page.locator(".rdp-weekday").first().innerText()).trim();
  expect(enMonth.toLowerCase(), `nhãn tháng en phải là November (đo: "${enMonth}")`).toContain("november");
  expect(enMonth.toLowerCase(), "nhãn en KHÔNG được là tiếng Việt").not.toContain("tháng");

  doPixel.datePicker = { triggerText, viMonth, viWeekday, enMonth, enWeekday };
});

test("do pixel · toast aria-live polite/assertive + hiện đúng (nợ #5)", async ({ page }) => {
  await page.clock.setFixedTime(THOI_DIEM_CO_DINH);

  const REGION = "section[data-react-aria-top-layer]";

  // success (sáng) ⇒ polite.
  await moStory(page, "primitives-toast--default", "light", "comfortable", "Success");
  await page.getByRole("button", { name: "Success", exact: true }).click();
  const toast = page.locator(".ui-toast").first();
  await expect(toast, "toast success phải hiện").toBeVisible();
  await expect(toast).toContainText("Đã lưu phiếu");
  const lightLive = (await page.locator(REGION).first().getAttribute("aria-live")) ?? "";
  expect(lightLive, "toast success phải aria-live=polite").toBe("polite");
  const wToast = chieuRong(await toast.boundingBox());

  // error (tối) ⇒ assertive.
  await moStory(page, "primitives-toast--default", "dark", "comfortable", "Success");
  await page.getByRole("button", { name: "Error", exact: true }).click();
  const toastErr = page.locator(".ui-toast").first();
  await expect(toastErr, "toast error phải hiện").toBeVisible();
  await expect(toastErr).toContainText("Không lưu được phiếu");
  const darkLive = (await page.locator(REGION).first().getAttribute("aria-live")) ?? "";
  expect(darkLive, "toast error phải aria-live=assertive").toBe("assertive");

  doPixel.toast = { lightLive, darkLive, width: wToast, lightText: "Đã lưu phiếu" };
});

// ─────────────────────────── Ghi báo cáo axe + pixel ───────────────────────────
// Chỉ ghi khi có dữ liệu — chạy bộ lọc (`-g`) không được ghi đè báo cáo đầy đủ bằng rỗng.
test.afterAll(() => {
  // axe
  if (ketQuaAxe.length > 0) {
    const tong: Record<MucAxe, number> = { critical: 0, serious: 0, moderate: 0, minor: 0 };
    let soViPham = 0;
    for (const r of ketQuaAxe) {
      for (const muc of Object.keys(tong) as MucAxe[]) tong[muc] += r.dem[muc];
      soViPham += r.viol.length;
    }
    // Tổng lớp phủ MỞ ở theme tối (A-08) + tổng gộp + rule còn lại + kiểm node D-355.
    const tongMo: Record<MucAxe, number> = { critical: 0, serious: 0, moderate: 0, minor: 0 };
    let soViPhamMo = 0;
    for (const r of ketQuaAxeMo) {
      for (const muc of Object.keys(tongMo) as MucAxe[]) tongMo[muc] += r.dem[muc];
      soViPhamMo += r.viol.length;
    }
    const tatCa = [...ketQuaAxe, ...ketQuaAxeMo];
    const tongTatCa: Record<MucAxe, number> = { critical: 0, serious: 0, moderate: 0, minor: 0 };
    for (const r of tatCa) {
      for (const muc of Object.keys(tongTatCa) as MucAxe[]) tongTatCa[muc] += r.dem[muc];
    }
    const demRule: Record<string, number> = {};
    for (const r of tatCa) {
      for (const v of r.viol) demRule[v.id] = (demRule[v.id] ?? 0) + v.nodes;
    }
    const demNode = (khop: (target: string) => boolean): number =>
      tatCa.reduce(
        (n, r) =>
          n +
          (r.viol.find((v) => v.id === "color-contrast")?.nodeTargets ?? []).filter(khop).length,
        0,
      );
    const demLabelMismatch = tatCa.reduce(
      (n, r) => n + (r.viol.find((v) => v.id === "label-content-name-mismatch")?.nodes ?? 0),
      0,
    );
    const baoCaoAxe = {
      taoLuc: new Date().toISOString(),
      phamVi:
        "Primitives/<36> AllStates — mỗi story nhúng 3 khối sáng/tối/compact trong 1 DOM, quét cả DOM 1 lần (axe-core 4.14.1) + 10 lớp phủ MỞ ở theme tối (A-08)",
      stories: ketQuaAxe,
      tong: { dem: tong, soViPham, soStoryQuet: ketQuaAxe.length },
      moLopPhu: {
        phamVi:
          "A-08: 9 lớp phủ + toast MỞ ở `<html data-theme=\"dark\">` (portal ra body) — gồm Combobox `error` + DropdownMenu item `destructive`",
        stories: ketQuaAxeMo,
        tong: { dem: tongMo, soViPham: soViPhamMo, soStoryQuet: ketQuaAxeMo.length },
      },
      tongTatCa: { dem: tongTatCa, demRule },
      kiemTraA08: {
        labelContentNameMismatch: demLabelMismatch,
        comboBoxStatusErrorColorContrast: demNode((t) => t.includes("ui-combobox__status--error")),
        dropdownItemDangerColorContrast: demNode((t) => t.includes("ui-dropdown__item--danger")),
        fieldErrorColorContrast: demNode((t) => t.includes("ui-field-") && t.endsWith("-error")),
      },
      boQua: [] as Array<{ ten: string; lyDo: string }>,
    };
    fs.mkdirSync(path.dirname(TEP_AXE), { recursive: true });
    fs.writeFileSync(TEP_AXE, `${JSON.stringify(baoCaoAxe, null, 2)}\n`, "utf8");
    console.log(
      `[axe-primitives] AllStates ${ketQuaAxe.length} story · TỔNG ${JSON.stringify(tong)} · vi phạm=${soViPham}`,
    );
    console.log(
      `[axe-primitives] MỞ tối ${ketQuaAxeMo.length} lớp phủ · TỔNG ${JSON.stringify(tongMo)} · vi phạm=${soViPhamMo}`,
    );
    console.log(
      `[axe-primitives] GỘP ${JSON.stringify(tongTatCa)} · label-mismatch=${demLabelMismatch} · A-08 sạch=${JSON.stringify({ combobox: demNode((t) => t.includes("ui-combobox__status--error")), dropdown: demNode((t) => t.includes("ui-dropdown__item--danger")), field: demNode((t) => t.includes("ui-field-") && t.endsWith("-error")) })} · ghi ${TEP_AXE}`,
    );
  }

  // pixel
  if (Object.keys(doPixel).length > 0) {
    const baoCaoPixel = { taoLuc: new Date().toISOString(), ...doPixel };
    fs.mkdirSync(path.dirname(TEP_PIXEL), { recursive: true });
    fs.writeFileSync(TEP_PIXEL, `${JSON.stringify(baoCaoPixel, null, 2)}\n`, "utf8");
    console.log(`[pixel-primitives] ghi ${TEP_PIXEL} · ${JSON.stringify(doPixel)}`);
  }
});
