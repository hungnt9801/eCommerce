"use server";

import { revalidatePath } from "next/cache";
import { cookies } from "next/headers";

const COOKIE_MAX_AGE = 60 * 60 * 24 * 365;

/**
 * Server Action đặt mật độ (`nh-density`). Token mật độ áp bằng thuộc tính
 * `data-density` trên `<html>`; hàm này chỉ ghi cookie rồi làm mới layout.
 *
 * Chỉ nhận 2 giá trị hợp lệ; giá trị lạ kẹp về `comfortable` (BR-09).
 */
export async function setDensityAction(density: "comfortable" | "compact"): Promise<void> {
  const store = await cookies();
  store.set("nh-density", density === "compact" ? "compact" : "comfortable", {
    path: "/",
    maxAge: COOKIE_MAX_AGE,
    sameSite: "lax",
  });
  revalidatePath("/", "layout");
}

/**
 * Server Action đặt theme (`nh-theme`) — dành cho tương lai.
 *
 * 🔒 `D-344` P2-#1 + `D-345` + BR-17: cờ tối TẮT tới WP-51 nên cookie `dark`
 *    vẫn resolve thành `light`. Ghi cookie ngay để bật 1 dòng ở WP-51 là chạy.
 */
export async function setThemeAction(theme: "light" | "dark"): Promise<void> {
  const store = await cookies();
  store.set("nh-theme", theme === "dark" ? "dark" : "light", {
    path: "/",
    maxAge: COOKIE_MAX_AGE,
    sameSite: "lax",
  });
  revalidatePath("/", "layout");
}
