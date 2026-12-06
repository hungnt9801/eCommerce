import { cookies } from "next/headers";
import { resolveDensity, resolveTheme, type Density, type Theme } from "@ecommerce/ui/lib/theme";

/**
 * ThemeProvider **server-side** — đọc cookie `nh-theme`/`nh-density` ngay trong
 * root layout để `<html>` có `data-theme`/`data-density` từ HTML đầu tiên
 * (không nháy FOUC, không cần JS/inline-script — BR-13; `01` §6.1).
 *
 * 🔒 `D-344` P2-#1 + `D-345` + BR-17: cờ tối `DARK_THEME_ENABLED=true` từ WP-51
 *    ⇒ cookie `nh-theme=dark` phát `data-theme="dark"`, còn lại `"light"`. Mật độ
 *    là THẬT (áp `data-density`). Đọc cookie ở root layout làm app dynamic —
 *    chấp nhận (`01` §6.1; không mất trang tĩnh nào, `/login` đã dynamic).
 */
export async function getThemeState(): Promise<{ theme: Theme; density: Density }> {
  const store = await cookies();
  return {
    theme: resolveTheme(store.get("nh-theme")?.value),
    density: resolveDensity(store.get("nh-density")?.value),
  };
}
