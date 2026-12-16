"use client";

import { useActionState } from "react";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";

export type ChangePasswordState = {
  error?: "missing" | "mismatch" | "policy" | "unavailable";
  /** Lý do nguyên văn của Host, chỉ với `policy`. */
  reason?: string;
  /** Token đã bị xoá ⇒ gỡ form (`D-432`). Do server action quyết, client không suy từ chuỗi. */
  final?: boolean;
};

const FIELDS = [
  { name: "currentPassword", label: "current", autoComplete: "current-password" },
  { name: "newPassword", label: "next", autoComplete: "new-password" },
  { name: "confirmPassword", label: "confirm", autoComplete: "new-password" },
] as const;

/** Màn đổi mật khẩu lần đầu (`WEB-001` §10.4.5). */
export function ChangePasswordForm({
  action,
}: {
  action: (previous: ChangePasswordState, formData: FormData) => Promise<ChangePasswordState>;
}) {
  const t = useTranslations("auth.changePassword");
  const [state, formAction, pending] = useActionState(action, {});

  const message = state.error ? t(`error.${state.error}`) : null;

  if (state.final) {
    // `<a>` thường: `next/link` sẽ prefetch /login (`D-435`).
    return (
      <Card>
        <div className="space-y-3">
          <Alert tone="danger">
            <p>{message}</p>
            {state.reason ? <p>{state.reason}</p> : null}
            <p>{t("notChanged")}</p>
          </Alert>
          <p className="text-center">
            <a href="/login" className="underline">
              {t("relogin")}
            </a>
          </p>
        </div>
      </Card>
    );
  }

  return (
    <Card>
      <form action={formAction} data-testid="change-password-form" className="space-y-3">
        {FIELDS.map((field) => (
          <FormField key={field.name} label={t(field.label)} required>
            <Input
              name={field.name}
              type="password"
              autoComplete={field.autoComplete}
              required
              readOnly={pending}
            />
          </FormField>
        ))}

        {message ? <Alert tone="danger">{message}</Alert> : null}

        <Button
          type="submit"
          variant="primary"
          className="w-full justify-center"
          loading={pending}
          labels={{ loading: t("submitting") }}
        >
          {t("submit")}
        </Button>
      </form>
    </Card>
  );
}
