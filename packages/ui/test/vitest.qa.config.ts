import { defineConfig } from "vitest/config";

/**
 * **Vitest tích hợp QA cho `WP-45`** (`U45-3` lượt 2, `D-360` ⑤) — vùng ghi `qa`:
 * `packages/ui/test/**`. KHÔNG sửa `vitest.config.ts` (vùng `ds`) và KHÔNG đổi
 * phạm vi `src/**` của gói.
 *
 * ⚠️ **Không dùng `@vitejs/plugin-react`** (lý do như `vitest.config.ts` §D-329):
 * bản trong devDeps cần `vite ^8` trong khi `vitest@3.2.7` đóng gói `vite 7.x`;
 * bật plugin ở đây làm JSX chạy runtime classic ⇒ `ReferenceError: React is not defined`.
 * Dùng esbuild JSX automatic (đường lùi D-329) — giống hệt cấu hình `src/**` đang xanh.
 * `include` chỉ `test/**` để không đụng 58 tệp `src/**` (chạy bằng lệnh riêng).
 */
export default defineConfig({
  esbuild: { jsx: "automatic" },
  test: {
    environment: "jsdom",
    setupFiles: ["./src/test/setup.ts"],
    include: ["test/**/*.test.tsx"],
  },
});
