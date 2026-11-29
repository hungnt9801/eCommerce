import path from "node:path";
import { defineConfig, devices } from "@playwright/test";

/**
 * **Harness ảnh STORY (sáng/tối/compact) + axe 2 theme — `UI-42` / `U42-3`.**
 *
 * Khác `playwright.visual.config.ts` (route 27 ảnh, kế thừa root config vì cần API + Web):
 *  - **KHÔNG kế thừa root config**: story tĩnh không cần API/Next ⇒ bỏ `globalSetup`/`globalTeardown`
 *    (chúng chờ API + `psql`) và `webServer` của root.
 *  - **`webServer` riêng** = `node support/storybook-server.mjs` phục vụ `packages/ui/storybook-static`
 *    (Node built-in, **KHÔNG** thêm gói). Cổng 6106 (tránh 6006 dev Storybook).
 *  - Ảnh chuẩn: `e2e/visual/__screenshots__/story-*.png` (cùng vùng route, tên tiền tố `story-`).
 *  - **Phép đo cố định** giống route (`D-331`): viewport 1440×900 · dsf 1 · locale vi-VN ·
 *    tz Asia/Ho_Chi_Minh · `animations: "disabled"` · `maxDiffPixelRatio: 0.001`.
 *
 * 📌 `D-332`: KHÔNG sửa root `playwright.config.ts`; config riêng đặt trong `e2e/visual/`.
 */
const VIEWPORT = { width: 1440, height: 900 } as const;
const PORT = Number(process.env.STORY_PORT ?? 6106);
const BASE = `http://localhost:${PORT}`;

export default defineConfig({
  testDir: "./specs-story",
  outputDir: "./.run/test-results-story",

  reporter: [
    ["list"],
    ["html", { open: "never", outputFolder: path.resolve(__dirname, ".run", "html-report-story") }],
  ],

  // Ảnh chuẩn do spec đặt tên `story-*.png`; lưu cùng vùng ảnh route.
  snapshotPathTemplate: "{testDir}/../__screenshots__/{arg}{ext}",

  workers: 1,
  fullyParallel: false,
  timeout: 90_000,

  expect: {
    timeout: 15_000,
    toHaveScreenshot: {
      maxDiffPixelRatio: 0.001,
      animations: "disabled",
      caret: "hide",
      scale: "css",
    },
  },

  use: {
    baseURL: BASE,
    locale: "vi-VN",
    timezoneId: "Asia/Ho_Chi_Minh",
    viewport: VIEWPORT,
    deviceScaleFactor: 1,
    screenshot: "off",
    trace: "off",
    video: "off",
  },

  projects: [
    {
      name: "story-visual",
      use: {
        ...devices["Desktop Chrome"],
        viewport: VIEWPORT,
        deviceScaleFactor: 1,
      },
    },
  ],

  webServer: {
    command: `node support/storybook-server.mjs`,
    url: `${BASE}/index.json`,
    reuseExistingServer: true,
    timeout: 60_000,
    stdout: "pipe",
    stderr: "pipe",
    env: { STORY_PORT: String(PORT) },
  },
});
