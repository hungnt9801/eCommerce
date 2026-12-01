/**
 * **QA statics cho `UI-47` (WP-47, chuỗi `ui-1`)** — `U47-4`, nhánh `feat/ui-wp47-thi-diem`.
 *
 * Bổ sung chỗ **chưa có test tự động** cho 2 BR hợp đồng của shell:
 * - **BR-01** — `packages/ui` export đúng **8 thành phần** shell (§1.2 mục 1–8; skip-link ở trong
 *   `AppShell` ⇒ **7 thư mục** pattern + 1 thành phần-ruột) và đủ **7 thư mục** tương ứng.
 * - **BR-02** — 7 thư mục shell **0** import ranh giới bị cấm (`next-intl`, `next/navigation`,
 *   `next/headers`, `@/`, `@ecommerce/api-client`); phần nối dữ liệu ở lại `apps/admin-web`.
 *
 * Đây là **test tĩnh** (đọc tệp nguồn), không phải test hành vi. Negative control làm ĐỎ bằng cách
 * bỏ một dòng export trong `packages/ui/src/index.ts` (BR-01) — khôi phục ⇒ XANH (xem testplan).
 */
import { existsSync, readdirSync, readFileSync, statSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

// `here` = apps/admin-web/test ⇒ repo = lên 3 cấp (test → admin-web → apps → root).
const here = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(here, "../../..");
const patternsRoot = path.join(repoRoot, "packages/ui/src/patterns");
const indexFile = path.join(repoRoot, "packages/ui/src/index.ts");

// 8 thành phần §1.2 (mục 1–8): 7 thư mục pattern + skip-link TRONG `AppShell`.
const SHELL_DIRS = [
  "AppShell",
  "Topbar",
  "BusinessSwitcher",
  "CommandPalette",
  "UserMenu",
  "Sidebar",
  "PermissionGate",
] as const;

// Tên xuất công khai: 7 component + `Can` (= PermissionGate) ⇒ 8 thành phần.
const SHELL_EXPORTS = [
  "AppShell",
  "Topbar",
  "BusinessSwitcher",
  "CommandPalette",
  "UserMenu",
  "Sidebar",
  "Can",
] as const;

// Danh sách cấm y hệt BR-02 (`07` §1.4).
const FORBIDDEN = [
  "next-intl",
  "next/navigation",
  "next/headers",
  'from "@/"',
  "@ecommerce/api-client",
] as const;

function filesUnder(dir: string): string[] {
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const full = path.join(dir, entry.name);
    return entry.isDirectory() ? filesUnder(full) : [full];
  });
}

function sourceFiles(dir: string): string[] {
  return filesUnder(dir).filter(
    (file) =>
      /\.(ts|tsx)$/.test(file) &&
      !file.endsWith(".stories.tsx") &&
      !file.endsWith(".test.tsx"),
  );
}

describe("BR-01 — 8 thành phần shell export đúng; đủ 7 thư mục pattern", () => {
  it("7 thư mục pattern §1.2 tồn tại", () => {
    for (const name of SHELL_DIRS) {
      const dir = path.join(patternsRoot, name);
      expect(existsSync(dir), `thiếu thư mục pattern ${name}`).toBe(true);
      expect(statSync(dir).isDirectory(), `${name} không phải thư mục`).toBe(true);
    }
  });

  it("index.ts export đủ AppShell/Topbar/BusinessSwitcher/CommandPalette/UserMenu/Sidebar/Can", () => {
    const source = readFileSync(indexFile, "utf8");
    for (const name of SHELL_EXPORTS) {
      // Dòng re-export riêng trong khối: `  <Name>,`
      expect(
        new RegExp(`(^|\\n)\\s*${name},`).test(source),
        `index.ts thiếu export ${name}`,
      ).toBe(true);
    }
  });
});

describe("BR-02 — ranh giới tầng: 7 thư mục shell 0 import bị cấm", () => {
  it("không import next-intl / next-navigation / next-headers / alias @/ / @ecommerce-api-client", () => {
    for (const name of SHELL_DIRS) {
      for (const file of sourceFiles(path.join(patternsRoot, name))) {
        const rel = path.relative(repoRoot, file).replace(/\\/g, "/");
        readFileSync(file, "utf8")
          .split(/\r?\n/)
          .forEach((line, i) => {
            for (const token of FORBIDDEN) {
              expect(
                line.includes(token),
                `${rel}:${i + 1} chứa token cấm "${token}" (ranh giới tầng BR-02)`,
              ).toBe(false);
            }
          });
      }
    }
  });
});
