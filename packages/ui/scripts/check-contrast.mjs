#!/usr/bin/env node
/**
 * Cổng tương phản WCAG 2.1 cho token (`docs/ui/02-token.md` §2.1, §3.10, BR-18).
 *
 * - **Theme tối — BẮT BUỘC** (BR-08): mọi cặp chữ ≥ 4.5, thành phần UI ≥ 3,
 *   0 ngoại lệ. Cặp nào dưới ngưỡng ⇒ exit 1.
 * - **Theme sáng — BẮT BUỘC cho cặp AA sau S2/S3** (BR-18, `D-356`): nút chính,
 *   chữ trên nền app/card, `--text-muted-strong` trên app, badge `-on-soft`/`-soft`,
 *   `--badge-count-bg-aa`, `--border-strong`/`--focus-ring-color` (UI ≥ 3).
 *   Cặp nào dưới ngưỡng ⇒ exit 1.
 * - **Nợ thiết kế còn lại — CHỈ CẢNH BÁO** (E2–E5): link trên trắng, `--danger`
 *   nền đặc, badge đếm thường, `--text-muted` trên app; không chặn cổng.
 *
 * Đọc giá trị từ chính `src/tokens/tokens.css` + `src/tokens/theme.css` và giải
 * chuỗi `var(--…)` về hex ⇒ script đỏ khi tệp token lệch đặc tả.
 */
import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const TOKENS = join(here, "..", "src", "tokens", "tokens.css");
const THEME = join(here, "..", "src", "tokens", "theme.css");

const stripComments = (css) => css.replace(/\/\*[\s\S]*?\*\//g, "");

function readDecls(css) {
  const map = new Map();
  const re = /(--[a-z0-9-]+)\s*:\s*([^;]+);/gi;
  let m;
  while ((m = re.exec(css)) !== null) {
    map.set(m[1], m[2].trim());
  }
  return map;
}

const lightMap = readDecls(stripComments(readFileSync(TOKENS, "utf8")));
const darkOverride = readDecls(stripComments(readFileSync(THEME, "utf8")));

const darkMap = new Map([...lightMap, ...darkOverride]);

function expandHex(hex) {
  const h = hex.replace("#", "");
  if (h.length === 3) return "#" + h.split("").map((c) => c + c).join("");
  return "#" + h;
}

function resolve(name, map, seen = new Set()) {
  if (seen.has(name)) throw new Error(`vòng var() tại ${name}`);
  seen.add(name);
  const raw = map.get(name);
  if (raw === undefined) throw new Error(`không khai ${name}`);
  const value = raw.trim();
  const hex = value.match(/^#[0-9a-fA-F]{3,8}$/);
  if (hex) return expandHex(value).toUpperCase();
  const varRef = value.match(/^var\(\s*(--[a-z0-9-]+)\s*\)$/i);
  if (varRef) return resolve(varRef[1], map, seen);
  throw new Error(`${name} không phải màu hex/var: "${value}"`);
}

function toRgb(hex) {
  const h = expandHex(hex).slice(1);
  return {
    r: parseInt(h.slice(0, 2), 16),
    g: parseInt(h.slice(2, 4), 16),
    b: parseInt(h.slice(4, 6), 16),
  };
}

function channel(c) {
  const s = c / 255;
  return s <= 0.03928 ? s / 12.92 : Math.pow((s + 0.055) / 1.055, 2.4);
}

function luminance(hex) {
  const { r, g, b } = toRgb(hex);
  return 0.2126 * channel(r) + 0.7152 * channel(g) + 0.0722 * channel(b);
}

function contrast(fgHex, bgHex) {
  const a = luminance(fgHex);
  const b = luminance(bgHex);
  const hi = Math.max(a, b);
  const lo = Math.min(a, b);
  return (hi + 0.05) / (lo + 0.05);
}

function ratio(fg, bg, map) {
  const fgHex = resolve(fg, map);
  const bgHex = resolve(bg, map);
  return { value: contrast(fgHex, bgHex), fgHex, bgHex };
}

/** Cặp theme tối — BẮT BUỘC (BR-08). */
const DARK_PAIRS = [
  // chữ trên nền
  ["--text", "--surface", 4.5],
  ["--text", "--surface-app", 4.5],
  ["--text", "--surface-alt", 4.5],
  ["--text-muted", "--surface", 4.5],
  ["--text-muted", "--surface-app", 4.5],
  ["--text-muted", "--surface-alt", 4.5],
  ["--sidebar-text", "--surface-sidebar", 4.5],
  ["--topbar-text", "--surface-topbar", 4.5],
  // nút
  ["--action-primary-fg", "--action-primary", 4.5],
  ["--action-primary-fg", "--action-primary-hover", 4.5],
  ["--action-primary-fg", "--action-primary-active", 4.5],
  ["--action-danger-fg", "--action-danger", 4.5],
  // chữ trạng thái/link
  ["--link-text", "--surface", 4.5],
  ["--success", "--surface", 4.5],
  ["--danger", "--surface", 4.5],
  ["--warning", "--surface", 4.5],
  ["--info", "--surface", 4.5],
  ["--secondary", "--surface", 4.5],
  // nền nhạt
  ["--success-on-soft", "--success-soft", 4.5],
  ["--danger-on-soft", "--danger-soft", 4.5],
  ["--warning-on-soft", "--warning-soft", 4.5],
  ["--warning-on-soft-2", "--warning-soft-2", 4.5],
  ["--info-on-soft", "--info-soft", 4.5],
  ["--primary-on-soft", "--primary-soft", 4.5],
  ["--badge-count-fg", "--badge-count-bg", 4.5],
  ["--badge-count-fg", "--badge-count-bg-aa", 4.5],
  // thành phần UI ≥ 3
  ["--border-strong", "--surface", 3],
  ["--focus-ring-color", "--surface", 3],
];

/** Cặp theme sáng — BẮT BUỘC sau S2/S3 (BR-18, `D-356`). */
const LIGHT_PAIRS = [
  ["nút chính (E1 hết nợ)", "--action-primary-fg", "--action-primary", 4.5],
  ["chữ trên nền app", "--text", "--surface-app", 4.5],
  ["chữ trên card", "--text", "--surface-card", 4.5],
  ["chữ đậm trên nền app", "--text-muted-strong", "--surface-app", 4.5],
  ["chữ mờ trên card", "--text-muted", "--surface", 4.5],
  ["viền đậm trên nền (UI)", "--border-strong", "--surface", 3],
  ["focus ring trên nền (UI)", "--focus-ring-color", "--surface", 3],
  ["badge success", "--success-on-soft", "--success-soft", 4.5],
  ["badge danger", "--danger-on-soft", "--danger-soft", 4.5],
  ["badge warning", "--warning-on-soft", "--warning-soft", 4.5],
  ["badge warning2", "--warning-on-soft-2", "--warning-soft-2", 4.5],
  ["badge info", "--info-on-soft", "--info-soft", 4.5],
  ["badge primary", "--primary-on-soft", "--primary-soft", 4.5],
  ["badge đếm AA", "--badge-count-fg", "--badge-count-bg-aa", 4.5],
];

/** Cặp theme sáng — CHỈ CẢNH BÁO (nợ thiết kế còn lại E2–E5; đã có token thay). */
const LIGHT_WARN = [
  ["E2 chữ phụ trên app (dùng -strong)", "--text-muted", "--surface-app", 4.5],
  ["E3 link chữ trên trắng (dùng --link-text)", "--link", "--surface", 4.5],
  ["E4 badge đếm thường (dùng -bg-aa)", "--badge-count-fg", "--badge-count-bg", 4.5],
  ["E5 nền huỷ đặc (dùng --action-danger)", "--nh-white", "--danger", 4.5],
];

let failures = 0;

console.log("== Tương phản theme TỐI (BẮT BUỘC, BR-08) ==");
for (const [fg, bg, min] of DARK_PAIRS) {
  const r = ratio(fg, bg, darkMap);
  const ok = r.value >= min;
  if (!ok) failures += 1;
  console.log(
    `${ok ? "PASS" : "FAIL"}  ${fg} (${r.fgHex}) trên ${bg} (${r.bgHex}): ${r.value.toFixed(2)}  (cần ≥ ${min})`
  );
}

console.log("\n== Tương phản theme SÁNG (BẮT BUỘC, BR-18 / D-356) ==");
for (const [label, fg, bg, min] of LIGHT_PAIRS) {
  const r = ratio(fg, bg, lightMap);
  const ok = r.value >= min;
  if (!ok) failures += 1;
  console.log(
    `${ok ? "PASS" : "FAIL"}  ${label}: ${fg} (${r.fgHex}) trên ${bg} (${r.bgHex}): ${r.value.toFixed(2)}  (cần ≥ ${min})`
  );
}

console.log("\n== Nợ thiết kế theme SÁNG (chỉ cảnh báo, E2–E5) ==");
for (const [label, fg, bg, min] of LIGHT_WARN) {
  const r = ratio(fg, bg, lightMap);
  const ok = r.value >= min;
  console.log(
    `${ok ? "OK  " : "WARN"}  ${label}: ${fg} (${r.fgHex}) trên ${bg} (${r.bgHex}) = ${r.value.toFixed(2)}  (mục tiêu ≥ ${min}${ok ? "" : " — nợ thiết kế"})`
  );
}

console.log("");
if (failures > 0) {
  console.error(`✗ ${failures} cặp dưới ngưỡng (tối BR-08 + sáng BR-18) — vi phạm.`);
  process.exit(1);
}
console.log(`✓ Theme tối đạt AA: ${DARK_PAIRS.length}/${DARK_PAIRS.length} cặp.`);
console.log(`✓ Theme sáng đạt AA (bắt buộc): ${LIGHT_PAIRS.length}/${LIGHT_PAIRS.length} cặp.`);
