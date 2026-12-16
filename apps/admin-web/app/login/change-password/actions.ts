"use server";

import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { requestPasswordChange } from "@/lib/auth";
import {
  PWCHANGE_COOKIE,
  PWCHANGE_EXPIRED_URL,
  openPasswordChange,
  passwordChangeCookieOptions,
  sendPasswordChange,
} from "@/lib/password-change";
import type { ChangePasswordState } from "@/components/login/ChangePasswordForm";

export async function changePasswordAction(
  _previous: ChangePasswordState,
  formData: FormData,
): Promise<ChangePasswordState> {
  const jar = await cookies();
  const held = await openPasswordChange(jar.get(PWCHANGE_COOKIE)?.value);
  const clearToken = () => jar.set(PWCHANGE_COOKIE, "", passwordChangeCookieOptions(0));

  if (!held) {
    console.warn("eCommerce:Web:0020 source=action-no-token");
    clearToken();
    redirect(PWCHANGE_EXPIRED_URL);
  }

  const currentPassword = String(formData.get("currentPassword") ?? "");
  const newPassword = String(formData.get("newPassword") ?? "");
  const confirmPassword = String(formData.get("confirmPassword") ?? "");

  // Hai nhánh này không gọi Host nên token được giữ lại.
  if (!currentPassword || !newPassword) return { error: "missing" };
  if (newPassword !== confirmPassword) return { error: "mismatch" }; // eCommerce:Web:0022

  const outcome = await sendPasswordChange(() =>
    requestPasswordChange({
      username: held.username,
      password: currentPassword,
      ChangePasswordToken: held.token,
      NewPassword: newPassword,
    }),
  );

  // `D-429` ① (e): xoá sau mọi phản hồi, trước khi trả lỗi hoặc redirect.
  clearToken();

  if (outcome.kind === "changed") redirect("/login?notice=password-changed");
  if (outcome.kind === "expired") redirect(PWCHANGE_EXPIRED_URL);
  if (outcome.kind === "policy") {
    return { error: "policy", reason: outcome.reason, final: true }; // eCommerce:Web:0021
  }
  return { error: "unavailable", final: true }; // eCommerce:Web:0023
}
