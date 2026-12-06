"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import { SCOPE_OPTIONS } from "@/lib/customer";

const NONE = "__none__";

/**
 * **CHỌN PHẠM VI DỮ LIỆU cho một VAI TRÒ** — `WP-07`, quyền `eCommerce.Settings.Manage`.
 *
 * 🚨 Đây là thao tác **phân quyền**, không phải sửa hồ sơ: đổi xong, lần gọi API **kế tiếp** của người
 * thuộc vai trò đó đã bị lọc theo phạm vi mới (BE đọc phạm vi từ DB, **không** từ token — xem `RoleDataScope`).
 * 📌 Nhãn chọn nói **hệ quả** (*"Chỉ dữ liệu của tôi"*) chứ không phải tên enum.
 *
 * 🔒 D5/D6 (UI-48): giữ `PUT /settings/data-scopes`, `SCOPE_OPTIONS`, disable khi gửi và `router.refresh()`;
 * chỉ đổi lớp trình bày. Mục rỗng dùng sentinel (Radix coi `value=""` là chưa chọn).
 */
export function ScopeSelect({
  roles,
  macDinh,
}: {
  /** Các vai trò có trong hệ thống (đọc từ ma trận quyền — nguồn duy nhất). */
  roles: string[];
  /** Vai trò chọn sẵn (thường là `admin`). */
  macDinh?: string;
}) {
  const router = useRouter();
  const t = useTranslations("common.staff.scope");
  const tOpt = useTranslations("common.staff.scope.options");
  const tNote = useTranslations("common.staff.scope.notes");
  const tCommon = useTranslations("common");
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);

  const [vaiTro, setVaiTro] = useState(macDinh ?? roles[0] ?? "");
  const [phamVi, setPhamVi] = useState<number>(0);

  async function luu() {
    if (dangGui) return;

    if (!vaiTro) {
      setLoi(t("roleRequired"));
      return;
    }

    setDangGui(true);
    setLoi(null);

    try {
      const res = await fetch("/api/proxy/v1/settings/data-scopes", {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ roleName: vaiTro, scope: phamVi }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(failure.code ? `${failure.code} — ${failure.message}` : failure.message);
        return;
      }

      router.refresh();
    } catch {
      setLoi(t("network"));
    } finally {
      setDangGui(false);
    }
  }

  return (
    <div className="flex flex-wrap items-end gap-2">
      <FormField label={t("role")} htmlFor="staff-scope-role">
        <Select
          value={vaiTro || NONE}
          onValueChange={(value) => setVaiTro(value === NONE ? "" : value)}
          disabled={dangGui}
        >
          <SelectTrigger id="staff-scope-role" className="w-[180px]">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {roles.length === 0 ? (
              <SelectItem value={NONE}>{tCommon("notAvailable")}</SelectItem>
            ) : null}
            {roles.map((r) => (
              <SelectItem key={r} value={r}>
                {r}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </FormField>

      <FormField label={t("scope")} htmlFor="staff-scope-value">
        <Select
          value={String(phamVi)}
          onValueChange={(value) => setPhamVi(Number(value))}
          disabled={dangGui}
        >
          <SelectTrigger id="staff-scope-value" className="w-[260px]">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {SCOPE_OPTIONS.map((o) => (
              <SelectItem key={o.value} value={String(o.value)}>
                {tOpt(o.name.toLowerCase())} — {tNote(o.name.toLowerCase())}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </FormField>

      <Button
        type="button"
        variant="primary"
        disabled={dangGui}
        loading={dangGui}
        labels={{ loading: t("saving") }}
        onClick={() => void luu()}
      >
        {t("submit")}
      </Button>

      {loi ? <Alert tone="danger">{loi}</Alert> : null}
    </div>
  );
}
