import type { NextConfig } from "next";
import createNextIntlPlugin from "next-intl/plugin";

// next-intl v4 nạp `./i18n/request.ts` qua plugin (đường mặc định). Plugin cần thiết
// để gắn alias `next-intl/config`; không có nó `getLocale()`/`getMessages()` không chạy.
const withNextIntl = createNextIntlPlugin();

const nextConfig: NextConfig = {
  reactStrictMode: true,
  // Gói UI xuất source TS ⇒ Next phải transpile (`docs/ui/01-kien-truc-ui.md` §4.2).
  transpilePackages: ["@ecommerce/ui"],
  // Cho phép build trong monorepo pnpm
  outputFileTracingRoot: undefined,

  /**
   * 📌 **`WP-10` — `output: "standalone"`**: `next build` sinh thêm `.next/standalone/` chứa
   * `server.js` + **đúng** node_modules mà nó cần ⇒ image production không phải mang theo cả
   * `node_modules` của workspace (xem `apps/admin-web/Dockerfile`).
   *
   * 🔑 **Không phá đường cũ:** `next start` (dùng bởi `pnpm start` và `webServer` của Playwright `WP-09`)
   * vẫn chạy **bình thường** — standalone là **đầu ra THÊM**, không thay thế `.next/`. Điều kiện kiểm:
   * 8 luồng E2E phải vẫn xanh sau thay đổi này (`tools/e2e.ps1`).
   */
  output: "standalone",
};

export default withNextIntl(nextConfig);
