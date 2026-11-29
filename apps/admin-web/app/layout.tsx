import type { Metadata } from "next";
import { Inter } from "next/font/google";
import { APP_NAME } from "@/lib/public-config";
import { getThemeState } from "@/lib/theme";
import "./globals.css";

/**
 * `next/font` tự host Inter (thay `@import` Google Fonts ở `globals.css`).
 * `vietnamese` **bắt buộc** để giữ dấu tiếng Việt; cùng họ, cùng bộ weight,
 * cùng `swap` ⇒ 0 đổi giao diện. `variable` gắn lên `<html>` cho `--font`.
 */
const inter = Inter({
  subsets: ["latin", "vietnamese"],
  weight: ["300", "400", "500", "600", "700"],
  display: "swap",
  variable: "--font-inter",
});

/**
 * 📌 `WP-10`: tên hiển thị đến từ `NEXT_PUBLIC_APP_NAME` (**nhúng lúc build**) thay vì hằng chuỗi rải rác
 * 3 tệp. Với giá trị mặc định, giao diện **không đổi một ký tự** — đây là điều kiện để thay đổi này
 * không phá 8 luồng E2E (`WP-09`) vốn khẳng định chữ trên màn hình.
 */
export const metadata: Metadata = {
  title: `${APP_NAME} Admin`,
  description: "Quản trị bán hàng đa kênh — UI theo Nhanh.vn",
};

export default async function RootLayout({ children }: { children: React.ReactNode }) {
  // ThemeProvider server-side: `data-theme`/`data-density` có ngay trong HTML đầu
  // (BR-13; `01` §6.1). Cờ tối TẮT tới WP-51 ⇒ `theme` luôn `"light"` (D-344/D-345, BR-17).
  const { theme, density } = await getThemeState();

  return (
    <html lang="vi" data-theme={theme} data-density={density} className={inter.variable}>
      <body>{children}</body>
    </html>
  );
}
