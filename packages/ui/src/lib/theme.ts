/**
 * Resolve chuỗi cookie → theme/density (hàm thuần, **không** import `next`).
 *
 * 🔒 `D-344` P2-#1 + `D-345` + BR-17: theme tối CHỈ áp `packages/ui`; `.nh-*`
 *    light-only tới WP-51. Vì vậy `DARK_THEME_ENABLED` **mặc định TẮT** — app
 *    luôn phát `data-theme="light"` dù cookie `nh-theme=dark`. Bật = 1 dòng ở
 *    WP-51 (đổi hằng thành `true`) và chỉ khi đã gỡ `.nh-*`.
 *
 * Tách khỏi `apps/admin-web/lib/theme.ts` (phần đọc `cookies()` của Next) để
 * test thuần trong `packages/ui` không phải kéo runtime Next.
 */

export type Theme = "light" | "dark";
export type Density = "comfortable" | "compact";

/** Cờ tối app-wide. `false` tới WP-51 (`D-344` P2-#1, BR-17). */
export const DARK_THEME_ENABLED = false;

/**
 * Chuỗi cookie `nh-theme` → theme áp cho `<html>`.
 *
 * @param cookieValue giá trị cookie `nh-theme` (có thể không có).
 * @param darkEnabled cờ tối; mặc định lấy hằng `DARK_THEME_ENABLED` (false).
 * @returns `"light"` khi cờ tắt; ngược lại `"dark"` nếu cookie đúng `"dark"`.
 */
export function resolveTheme(
  cookieValue?: string | null,
  darkEnabled: boolean = DARK_THEME_ENABLED
): Theme {
  if (!darkEnabled) return "light";
  return cookieValue === "dark" ? "dark" : "light";
}

/**
 * Chuỗi cookie `nh-density` → mật độ áp cho `<html>`.
 * Giá trị lạ/không có ⇒ `"comfortable"` (mặc định, 0 pixel).
 */
export function resolveDensity(cookieValue?: string | null): Density {
  return cookieValue === "compact" ? "compact" : "comfortable";
}
