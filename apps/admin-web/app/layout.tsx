import type { Metadata } from "next";
import { Inter } from "next/font/google";
import { NextIntlClientProvider } from "next-intl";
import { getLocale, getMessages, getTranslations } from "next-intl/server";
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
 * Metadata dịch qua `next-intl` (`docs/ui/01-kien-truc-ui.md` §6.4.3, `D-347` AQ2).
 * Khoá nằm trong `common.meta.*` (6 namespace). Với `vi`, title/description **nguyên văn**
 * như trước ⇒ ảnh `vi` 0 pixel.
 */
export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("common.meta");
  return {
    title: t("title", { appName: APP_NAME }),
    description: t("description"),
  };
}

export default async function RootLayout({ children }: { children: React.ReactNode }) {
  // ThemeProvider server-side: `data-theme`/`data-density` có ngay trong HTML đầu
  // (BR-13; `01` §6.1). Cờ tối BẬT từ WP-51 ⇒ `theme` theo cookie `nh-theme` (D-344/D-345, BR-17).
  // Locale KHÔNG đi qua `getThemeState`/`ThemeProvider` — đọc riêng từ `NEXT_LOCALE`
  // (`i18n/request.ts`), hai việc độc lập (`01` §6.4.3).
  const { theme, density } = await getThemeState();
  const locale = await getLocale();
  const messages = await getMessages();

  return (
    <html lang={locale} dir="ltr" data-theme={theme} data-density={density} className={inter.variable}>
      <body>
        <NextIntlClientProvider locale={locale} messages={messages}>
          {children}
        </NextIntlClientProvider>
      </body>
    </html>
  );
}
