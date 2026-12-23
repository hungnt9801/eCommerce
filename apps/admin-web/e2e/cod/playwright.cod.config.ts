/**
 * Chạy **riêng** các ca COD (`../tests/11-cod-thu-ho.spec.ts`) không cần Host/DB: spec tự bật API giả + BFF.
 * Bộ mặc định (`playwright.config.ts`, CI) vẫn chạy spec này cùng 10 luồng còn lại.
 *
 * `pnpm exec playwright test -c e2e/cod/playwright.cod.config.ts` (cần `pnpm build`; hoặc đặt `COD_E2E_DEV=1`).
 */
import { defineConfig, devices } from "@playwright/test";

export default defineConfig({
  testDir: "../tests",
  testMatch: "11-cod-thu-ho.spec.ts",
  outputDir: "../.run/cod-results",
  workers: 1,
  fullyParallel: false,
  timeout: 120_000,
  expect: { timeout: 30_000 },
  reporter: [["list"]],
  use: {
    ...devices["Desktop Chrome"],
    locale: "vi-VN",
    timezoneId: "Asia/Ho_Chi_Minh",
  },
});
