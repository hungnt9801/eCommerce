import { redirect } from "next/navigation";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { signIn, auth } from "@/lib/auth";
import { DEFAULT_BUSINESS } from "@/lib/config";
import { APP_NAME } from "@/lib/public-config";
import { LoginForm } from "@/components/login/LoginForm";

function isRedirectError(error: unknown): boolean {
  const digest = (error as { digest?: unknown } | null)?.digest;
  return typeof digest === "string" && digest.startsWith("NEXT_REDIRECT");
}

// Trang đăng nhập đọc session hiện tại ⇒ render động.
export const dynamic = "force-dynamic";

async function login(formData: FormData) {
  "use server";

  const username = String(formData.get("username") ?? "").trim();
  const password = String(formData.get("password") ?? "");
  const next = String(formData.get("next") ?? `/${DEFAULT_BUSINESS}`);

  if (!username || !password) {
    redirect(`/login?error=missing`);
  }

  try {
    await signIn("credentials", { username, password, redirectTo: next });
  } catch (error) {
    if (isRedirectError(error)) {
      throw error;
    }
    redirect(`/login?error=invalid&next=${encodeURIComponent(next)}`);
  }
}

export default async function LoginPage({
  searchParams,
}: {
  searchParams: Promise<{ error?: string; next?: string }>;
}) {
  const session = await auth();
  const sp = await searchParams;
  const t = await getTranslations("auth");

  if (session?.accessToken) {
    redirect(`/${DEFAULT_BUSINESS}`);
  }

  return (
    <main className="min-h-screen flex items-center justify-center p-6">
      <div className="w-full max-w-[380px]">
        <div className="mb-6 text-center">
          <h1 className="text-[22px] font-semibold">
            {t("title", { appName: APP_NAME })}
          </h1>
          <p className="text-[13px] mt-1" style={{ color: "var(--text-muted-strong)" }}>
            {t("subtitle")}
          </p>
        </div>

        <LoginForm
          action={login}
          next={sp.next ?? `/${DEFAULT_BUSINESS}`}
          error={sp.error}
        />

        <p className="text-center text-[11px] mt-4" style={{ color: "var(--text-muted-strong)" }}>
          <Link href={`/${DEFAULT_BUSINESS}`} className="underline">
            {t("gotoBusiness", { business: DEFAULT_BUSINESS })}
          </Link>
        </p>
      </div>
    </main>
  );
}
