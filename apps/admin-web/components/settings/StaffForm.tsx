"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card, CardTitle } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import type { DepartmentDto, StoreDto } from "@/lib/customer";

const NONE = "__none__";

/**
 * **THÊM NHÂN VIÊN** — `WP-07`, quyền `eCommerce.Settings.Manage`.
 *
 * 🚨 **HAI ĐỊNH DANH, HAI MỤC ĐÍCH** (xem `Staff` ở BE): `code` là **mã trên chứng từ**, tài khoản đăng nhập
 * là **khoá của phạm vi dữ liệu**. 📌 Form này **không** tạo tài khoản ABP (việc của màn Identity) — nhân
 * viên chưa có tài khoản vẫn lưu được (`identityUserId = null`), và khi đó phạm vi dữ liệu áp cho họ
 * **chưa có tác dụng** (không đăng nhập được).
 *
 * 🔒 D5/D6 (UI-48): giữ `name` ô, payload và single-flight; chỉ đổi lớp trình bày sang `Card` +
 * `FormField` + primitive. Mục rỗng dùng sentinel (Radix coi `value=""` là chưa chọn) rồi map về `null`.
 */
export function StaffForm({
  stores,
  departments,
  roles,
}: {
  stores: StoreDto[];
  departments: DepartmentDto[];
  roles: string[];
}) {
  const router = useRouter();
  const t = useTranslations("common.staff");
  const tCommon = useTranslations("common");
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [thanhCong, setThanhCong] = useState(false);

  async function luu(form: FormData) {
    if (dangGui) return;

    setDangGui(true);
    setLoi(null);
    setThanhCong(false);

    const chon = (ten: string): string => {
      const giaTri = (form.get(ten) as string) || "";
      return giaTri === NONE ? "" : giaTri;
    };

    const body = {
      code: ((form.get("code") as string) || "").trim(),
      name: ((form.get("name") as string) || "").trim(),
      identityUserId: null,
      storeId: chon("storeId") || null,
      departmentId: chon("departmentId") || null,
      roleName: chon("roleName") || null,
      phone: null,
      note: null,
      isActive: true,
    };

    try {
      const res = await fetch("/api/proxy/v1/settings/staff", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(failure.code ? `${failure.code} — ${failure.message}` : failure.message);
        return;
      }

      setThanhCong(true);
      router.refresh();
    } catch {
      setLoi(t("network"));
    } finally {
      setDangGui(false);
    }
  }

  return (
    <Card as="section">
      <form className="space-y-3" action={(fd) => void luu(fd)}>
        <CardTitle as="h2">{t("addTitle")}</CardTitle>

        <div className="flex flex-wrap items-end gap-2">
          <FormField label={t("code")} htmlFor="staff-code" required>
            <Input id="staff-code" className="w-[120px]" name="code" required />
          </FormField>

          <FormField label={t("name")} htmlFor="staff-name" required>
            <Input id="staff-name" className="w-[200px]" name="name" required />
          </FormField>

          <FormField label={t("role")} htmlFor="staff-role">
            <Select name="roleName" defaultValue={NONE} disabled={dangGui}>
              <SelectTrigger id="staff-role" className="w-[180px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={NONE}>{t("roleUnassigned")}</SelectItem>
                {roles.map((r) => (
                  <SelectItem key={r} value={r}>
                    {r}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("store")} htmlFor="staff-store">
            <Select name="storeId" defaultValue={NONE} disabled={dangGui}>
              <SelectTrigger id="staff-store" className="w-[180px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={NONE}>{tCommon("notAvailable")}</SelectItem>
                {stores.map((s) => (
                  <SelectItem key={s.id} value={s.id}>
                    {s.code} — {s.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("department")} htmlFor="staff-department">
            <Select name="departmentId" defaultValue={NONE} disabled={dangGui}>
              <SelectTrigger id="staff-department" className="w-[180px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={NONE}>{tCommon("notAvailable")}</SelectItem>
                {departments.map((d) => (
                  <SelectItem key={d.id} value={d.id}>
                    {d.code} — {d.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>

          <Button
            type="submit"
            variant="primary"
            loading={dangGui}
            labels={{ loading: t("adding") }}
          >
            {t("add")}
          </Button>
        </div>

        {loi ? <Alert tone="danger">{loi}</Alert> : null}
        {thanhCong ? <Alert tone="success">{t("added")}</Alert> : null}
      </form>
    </Card>
  );
}
