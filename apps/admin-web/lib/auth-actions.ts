"use server";

import { signOut } from "@/lib/auth";

/**
 * Server Action đăng xuất (`docs/ui/07-shell-thi-diem.md` §3.5, §6.5).
 *
 * `UserMenu` của `packages/ui` là component **trình bày** — nó nhận `logoutSlot`
 * do app cấp. App bọc nút gửi trong `<form action={signOutAction}>`; Auth.js xoá
 * session cookie (server-side) rồi chuyển `/login`. Giữ nguyên hành vi shell cũ
 * (`Topbar` gọi `signOut({ redirectTo: "/login" })`).
 *
 * 🔒 Token/session vẫn chỉ ở server — action này không trả dữ liệu nào cho client.
 */
export async function signOutAction(): Promise<void> {
  await signOut({ redirectTo: "/login" });
}
