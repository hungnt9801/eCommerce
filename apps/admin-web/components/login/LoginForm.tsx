"use client";

import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";

/**
 * **Form đăng nhập** (`UI-49` §3.9, BR-19) — wrapper `"use client"` quanh primitive
 * `Card` + `FormField` + `Input` + `Button` + `Alert`.
 *
 * 🔒 Server action `login` **giữ nguyên** ở `app/login/page.tsx` và được truyền vào qua
 *    prop `action`; `name`/`type`/`autoComplete`/`required`/`defaultValue` và tham số ẩn
 *    `next` **không đổi** (E2E `input[name=username|password]` vẫn khớp).
 *    Vá A-10: `Alert tone="danger"` mang `role="alert"` sẵn, **bỏ** hex nền cũ.
 */
export function LoginForm({
  action,
  next,
  error,
}: {
  action: (formData: FormData) => Promise<void>;
  next: string;
  error?: string;
}) {
  const t = useTranslations("auth");

  const thongDiep =
    error === "missing"
      ? t("error.missing")
      : error
        ? t("error.invalid")
        : null;

  return (
    <Card>
      <form action={action} data-testid="login-form" className="space-y-3">
        <input type="hidden" name="next" defaultValue={next} />

        <FormField label={t("email")} required>
          <Input
            name="username"
            type="email"
            autoComplete="username"
            required
            defaultValue="admin@abp.io"
          />
        </FormField>

        <FormField label={t("password")} required>
          <Input
            name="password"
            type="password"
            autoComplete="current-password"
            required
          />
        </FormField>

        {thongDiep ? <Alert tone="danger">{thongDiep}</Alert> : null}

        <Button type="submit" variant="primary" className="w-full justify-center">
          {t("submit")}
        </Button>

        <p
          className="text-[11px] text-center"
          style={{ color: "var(--text-muted-strong)" }}
        >
          {t.rich("devHint", { code: (chunks) => <code>{chunks}</code> })}
        </p>
      </form>
    </Card>
  );
}
