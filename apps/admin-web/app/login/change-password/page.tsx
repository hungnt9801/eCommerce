import { cookies, headers } from "next/headers";
import { redirect } from "next/navigation";
import { getTranslations } from "next-intl/server";
import { ChangePasswordForm } from "@/components/login/ChangePasswordForm";
import { PWCHANGE_COOKIE, PWCHANGE_EXPIRED_URL, openPasswordChange } from "@/lib/password-change";
import { changePasswordAction } from "./actions";

export const dynamic = "force-dynamic";

export default async function ChangePasswordPage() {
  const held = await openPasswordChange((await cookies()).get(PWCHANGE_COOKIE)?.value);

  if (!held) {
    // Action xoá cookie ⇒ Next render lại trang này trong cùng phản hồi; redirect lúc đó sẽ làm
    // mất trạng thái "Lỗi kết thúc" (`D-432`). Chỉ lượt mở trang thật (GET) mới bị đẩy về /login.
    const h = await headers();
    const fromAction =
      h.has("next-action") || (h.get("content-type") ?? "").startsWith("multipart/form-data");
    if (!fromAction) redirect(PWCHANGE_EXPIRED_URL);
  }

  const t = await getTranslations("auth.changePassword");

  return (
    <main className="min-h-screen flex items-center justify-center p-6">
      <div className="w-full max-w-[380px]">
        <h1 className="mb-6 text-center text-[22px] font-semibold">{t("title")}</h1>
        <ChangePasswordForm action={changePasswordAction} />
      </div>
    </main>
  );
}
