import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it } from "vitest";

/**
 * Kiểm tĩnh hai tệp token `UI-42`. Không render DOM — chỉ đọc CSS và khẳng định
 * hợp đồng BR-01/02/03/04/05/06/07/09/10/11/16 + P2-#2 (warning-soft-2 tối).
 * `process.cwd()` = gốc gói khi `vitest run` (pnpm chạy script tại `packages/ui`).
 */
const tokensCss = readFileSync(join(process.cwd(), "src", "tokens", "tokens.css"), "utf8");
const themeCss = readFileSync(join(process.cwd(), "src", "tokens", "theme.css"), "utf8");

const HEX = /#[0-9a-fA-F]{3,8}/g;

function primitiveBlock(): string {
  const begin = tokensCss.indexOf("/* @primitive:begin */");
  const end = tokensCss.indexOf("/* @primitive:end */");
  expect(begin).toBeGreaterThanOrEqual(0);
  expect(end).toBeGreaterThan(begin);
  return tokensCss.slice(begin, end);
}

function afterPrimitive(): string {
  const end = tokensCss.indexOf("/* @primitive:end */");
  return tokensCss.slice(end);
}

describe("tokens.css — tầng gốc (BR-01)", () => {
  it("có marker @primitive:begin / @primitive:end", () => {
    expect(tokensCss).toContain("/* @primitive:begin */");
    expect(tokensCss).toContain("/* @primitive:end */");
  });

  it("tầng ngữ nghĩa sau marker có 0 hex", () => {
    expect(afterPrimitive().match(HEX) ?? []).toHaveLength(0);
  });

  it("mọi hex nằm trong khối primitive và không trùng", () => {
    const hexes = primitiveBlock().match(HEX) ?? [];
    expect(hexes.length).toBeGreaterThan(50);
    expect(new Set(hexes).size).toBe(hexes.length);
    // Toàn bộ hex của tệp đều nằm trong khối primitive.
    expect((tokensCss.match(HEX) ?? []).length).toBe(hexes.length);
  });

  it("có 2 primitive vàng tối cho warning-soft-2 (P2-#2)", () => {
    expect(tokensCss).toContain("--nh-yellow-300:#FDE047");
    expect(tokensCss).toContain("--nh-yellow-950:#422006");
  });
});

describe("tokens.css — tầng ngữ nghĩa sáng (BR-02/03/04/05)", () => {
  const required = [
    // 6 nhóm ngữ nghĩa
    "--action-primary:",
    "--action-primary-hover:",
    "--action-primary-active:",
    "--action-primary-disabled:",
    "--action-secondary-fg:",
    "--action-danger:",
    "--link:",
    "--link-text:",
    "--surface:",
    "--surface-alt:",
    "--surface-app:",
    "--surface-overlay:",
    "--surface-sidebar:",
    "--surface-topbar:",
    "--surface-row-hover:",
    "--text:",
    "--text-muted:",
    "--text-muted-strong:",
    "--text-inverse:",
    "--text-disabled:",
    "--border:",
    "--border-strong:",
    "--focus-ring-color:",
    "--focus-ring:",
    "--success-soft:",
    "--success-on-soft:",
    "--danger-soft:",
    "--danger-on-soft:",
    "--warning-soft:",
    "--warning-on-soft:",
    "--warning-soft-2:",
    "--warning-on-soft-2:",
    "--info-soft:",
    "--info-on-soft:",
    "--primary-soft:",
    "--primary-on-soft:",
    // M-13 / M-14 / M-15
    "--radius-sm:",
    "--primary-active:",
    "--success-active:",
    "--table-cell-py:",
    "--table-cell-px:",
    "--brand:",
  ];

  it.each(required)("khai %s", (token) => {
    expect(tokensCss).toContain(token);
  });

  it("giữ đủ 20 legacy alias literal y hệt (BR-03)", () => {
    const legacy = [
      "--primary:",
      "--primary-hover:",
      "--success:",
      "--success-hover:",
      "--secondary:",
      "--info:",
      "--warning:",
      "--danger:",
      "--bg-app:",
      "--bg-surface:",
      "--bg-subtle:",
      "--text:",
      "--text-muted:",
      "--border:",
      "--sidebar-bg:",
      "--sidebar-text:",
      "--topbar-bg:",
      "--topbar-text:",
      "--radius:",
      "--font:",
    ];
    for (const token of legacy) expect(tokensCss).toContain(token);
  });
});

describe("tokens.css — thang chữ / khoảng cách / bo góc / bóng / z / chuyển động", () => {
  it("thang chữ Inter gốc 14px (BR-06)", () => {
    expect(tokensCss).toContain("--font-size-base:14px");
    for (const size of ["11px", "12px", "13px", "16px", "18px", "20px", "24px", "26px"]) {
      expect(tokensCss).toContain(`:${size}`);
    }
    expect(tokensCss).toContain("--fw-bold:700");
  });

  it("khoảng cách là bội số 4 (BR-07)", () => {
    expect(tokensCss).toContain("--space-1:4px");
    expect(tokensCss).toContain("--space-12:48px");
    expect(tokensCss).toContain("--space-5:20px");
  });

  it("bo góc chỉ 6/8/9999 (D-344 Q5)", () => {
    expect(tokensCss).toContain("--radius-sm:6px");
    expect(tokensCss).toContain("--radius:8px");
    expect(tokensCss).toContain("--radius-full:9999px");
    expect(tokensCss).not.toContain("--radius-md");
    expect(tokensCss).not.toContain("--radius-lg");
  });

  it("bóng + z-index tăng nghiêm (BR-11/BR-16)", () => {
    expect(tokensCss).toContain("--shadow-sm:");
    expect(tokensCss).toContain("--shadow-md:");
    expect(tokensCss).toContain("--shadow-overlay:");
    expect(tokensCss).toContain("--z-base:0");
    expect(tokensCss).toContain("--z-sticky:100");
    expect(tokensCss).toContain("--z-dropdown:1000");
    expect(tokensCss).toContain("--z-overlay:1100");
    expect(tokensCss).toContain("--z-dialog:1200");
    expect(tokensCss).toContain("--z-toast:1300");
  });

  it("chuyển động + prefers-reduced-motion (BR-10)", () => {
    expect(tokensCss).toContain("--motion-fast:120ms");
    expect(tokensCss).toContain("--ease-standard:");
    expect(tokensCss).toContain("@media (prefers-reduced-motion: reduce)");
  });
});

describe("tokens.css — mật độ (BR-09)", () => {
  it("comfortable mặc định 52/36, ô bảng 36/8/20", () => {
    expect(tokensCss).toContain("--row-h:52px");
    expect(tokensCss).toContain("--control-h:36px");
    expect(tokensCss).toContain("--table-header-h:36px");
    expect(tokensCss).toContain("--table-cell-py:8px");
    expect(tokensCss).toContain("--table-cell-px:20px");
  });

  it("compact chỉ đổi row-h 40 và control-h 32", () => {
    const idx = tokensCss.indexOf('[data-density="compact"]');
    expect(idx).toBeGreaterThanOrEqual(0);
    const block = tokensCss.slice(idx, tokensCss.indexOf("}", idx));
    expect(block).toContain("--row-h:40px");
    expect(block).toContain("--control-h:32px");
    expect(block).not.toContain("--table-cell");
    expect(block).not.toContain("--font-size");
  });
});

describe("tokens.css — S1–S5 (UI-44b, D-356)", () => {
  it("S1 — font fallback Inter (BR-25)", () => {
    expect(tokensCss).toContain(
      '--font: var(--font-inter, "Inter"), system-ui, -apple-system, "Segoe UI", Roboto, sans-serif;'
    );
  });

  it("S2 — nút chính xanh lá đậm AA (D-356), --success giữ green-600", () => {
    expect(tokensCss).toContain("--action-primary: var(--nh-green-900)");
    expect(tokensCss).toContain("--action-primary-hover: var(--nh-green-950)");
    expect(tokensCss).toContain("--action-primary-active: var(--nh-green-960)");
    expect(tokensCss).toContain("--action-primary-disabled: var(--nh-slate-300)");
    expect(tokensCss).toContain("--action-primary-disabled-fg: var(--nh-slate-500)");
    expect(tokensCss).toContain("--success: var(--nh-green-600)");
    expect(tokensCss).toContain("--success-hover: var(--nh-green-700)");
  });

  it("S3 — primitive slate-75/100 + ngữ nghĩa họ slate", () => {
    expect(primitiveBlock()).toContain("--nh-slate-75:#F5F7FA");
    expect(primitiveBlock()).toContain("--nh-slate-100:#F1F5F9");
    expect(tokensCss).toContain("--surface-card: var(--nh-white)");
    expect(tokensCss).toContain("--surface-alt: var(--nh-slate-100)");
    expect(tokensCss).toContain("--surface-app: var(--nh-slate-75)");
    expect(tokensCss).toContain("--surface-sidebar: var(--nh-slate-100)");
    expect(tokensCss).toContain("--text: var(--nh-slate-900)");
    expect(tokensCss).toContain("--text-muted: var(--nh-slate-500)");
    expect(tokensCss).toContain("--text-muted-strong: var(--nh-slate-600)");
    expect(tokensCss).toContain("--text-disabled: var(--nh-slate-500)");
    expect(tokensCss).toContain("--border: var(--nh-slate-200)");
    expect(tokensCss).toContain("--border-strong: var(--nh-slate-500)");
    expect(tokensCss).toContain("--border-card: var(--nh-slate-200)");
  });

  it("S4 — 7 token viền mềm cùng tông", () => {
    const softBorders: Array<[string, string]> = [
      ["--neutral-border-soft", "--nh-slate-300"],
      ["--success-border-soft", "--nh-green-300"],
      ["--warning-border-soft", "--nh-amber-300"],
      ["--warning2-border-soft", "--nh-yellow-300"],
      ["--danger-border-soft", "--nh-red-300"],
      ["--info-border-soft", "--nh-blue-300"],
      ["--primary-border-soft", "--nh-blue-300"],
    ];
    for (const [token, value] of softBorders) {
      expect(tokensCss).toContain(`${token}: var(${value})`);
    }
  });

  it("S5 — chữ số tabular + tracking tiêu đề", () => {
    expect(tokensCss).toContain("--font-variant-numeric: tabular-nums");
    expect(tokensCss).toContain("--tracking-tight: -0.01em");
  });
});

describe("theme.css — theme tối (BR-01/BR-08, P2-#2)", () => {
  it("có 0 hex (chỉ var(--nh-*) + rgb() focus)", () => {
    expect(themeCss.match(HEX) ?? []).toHaveLength(0);
  });

  it("chỉ chứa khối [data-theme=\"dark\"]", () => {
    expect(themeCss).toMatch(/\[data-theme=["']?dark["']?\]/);
  });

  it("ánh xạ warning-soft-2 tối + action-primary tối", () => {
    expect(themeCss).toContain("--warning-soft-2: var(--nh-yellow-950)");
    expect(themeCss).toContain("--warning-on-soft-2: var(--nh-yellow-300)");
    expect(themeCss).toContain("--action-primary: var(--nh-green-900)");
    expect(themeCss).toContain("--action-primary-hover: var(--nh-green-950)");
    expect(themeCss).toContain("--action-primary-active: var(--nh-green-960)");
  });

  it("ánh xạ badge-count-bg-aa tối sang blue-300 (BR-08, 0 ngoại lệ)", () => {
    expect(themeCss).toContain("--badge-count-bg-aa: var(--nh-blue-300)");
  });

  it("phủ các nhóm bề mặt/chữ/viền/trạng thái", () => {
    for (const token of [
      "--surface-app:",
      "--surface-sidebar:",
      "--surface-topbar:",
      "--text-muted-strong:",
      "--border-strong:",
      "--focus-ring-color:",
      "--success-soft:",
      "--danger-soft:",
      "--warning-soft:",
      "--info-soft:",
      "--primary-soft:",
      "--brand:",
    ]) {
      expect(themeCss).toContain(token);
    }
  });

  it("S3 — card tối: surface-card/border-card", () => {
    expect(themeCss).toContain("--surface-card: var(--nh-slate-800)");
    expect(themeCss).toContain("--border-card: var(--nh-slate-700)");
  });
});
