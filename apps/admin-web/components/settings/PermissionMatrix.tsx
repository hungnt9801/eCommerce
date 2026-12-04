"use client";

import { Fragment, useState } from "react";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Card, CardTitle } from "@ecommerce/ui/primitives/Card";
import { Checkbox } from "@ecommerce/ui/primitives/Checkbox";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { Table, TableBody, TableCaption, TableCell, TableContainer, TableHead, TableHeader, TableRow } from "@ecommerce/ui/primitives/Table";

import { docLoiApi } from "@/lib/api-error";
import type { PermissionMatrixDto } from "@/lib/customer";

/**
 * **MA TRẬN QUYỀN** (permission × vai trò) — `WP-07`, quyền `eCommerce.Settings.Manage`.
 *
 * 🚨 **DANH SÁCH QUYỀN ĐẾN TỪ SERVER** (`PermissionDefinitionProvider`), **KHÔNG** phải bảng viết tay trong
 * FE: một bảng chép tay sẽ **không** có quyền thêm sau này ⇒ người vận hành **không cấp được**, và
 * **không ai biết** là thiếu (màn hình trông vẫn đầy đủ). 📌 Cùng nguyên tắc `D-41`/`D-33`.
 *
 * 🔑 **Ô vuông = grant TRỰC TIẾP cho role**. ABP còn cho **thừa hưởng** từ vai trò cha — 📌 nên ô trống
 * **không** luôn có nghĩa "không có quyền"; dòng ghi chú dưới bảng nói rõ điều đó để người vận hành
 * không kết luận sai.
 *
 * 🔒 UI-48 (BR-18, A-13, `critical label`): mọi checkbox dùng primitive `Checkbox` có `aria-label`
 * `common.staff.matrix.cell(permission, role)`; không còn ô checkbox tự viết.
 */
export function PermissionMatrix({ matrix }: { matrix: PermissionMatrixDto }) {
  const t = useTranslations("common.staff");
  const [granted, setGranted] = useState<Record<string, Set<string>>>(() => {
    const m: Record<string, Set<string>> = {};
    for (const role of matrix.roles ?? []) {
      m[role] = new Set(matrix.grantedByRole?.[role] ?? []);
    }
    return m;
  });

  const [dangGui, setDangGui] = useState<string | null>(null);
  const [loi, setLoi] = useState<string | null>(null);

  async function doi(role: string, permission: string, bat: boolean) {
    const khoa = `${role}::${permission}`;
    setDangGui(khoa);
    setLoi(null);

    // 📌 Cập nhật lạc quan để bấm 10 ô liên tiếp không bị "giật"; nếu server từ chối thì **hoàn lại**.
    const truoc = new Set(granted[role] ?? []);
    setGranted((cu) => {
      const moi = { ...cu };
      const s = new Set(moi[role] ?? []);
      if (bat) s.add(permission);
      else s.delete(permission);
      moi[role] = s;
      return moi;
    });

    try {
      const res = await fetch("/api/proxy/v1/settings/permissions", {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ roleName: role, permissionName: permission, isGranted: bat }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(failure.code ? `${failure.code} — ${failure.message}` : failure.message);
        setGranted((cu) => ({ ...cu, [role]: truoc }));
        return;
      }

      // 🔑 Lấy **sự thật** server trả (không tin state vừa gửi) — store có thể chuẩn hoá khác.
      const ketQua = (await res.json()) as { isGranted?: boolean };
      const daLuu = ketQua.isGranted === true;

      setGranted((cu) => {
        const moi = { ...cu };
        const s = new Set(moi[role] ?? []);
        if (daLuu) s.add(permission);
        else s.delete(permission);
        moi[role] = s;
        return moi;
      });
    } catch {
      setLoi(t("matrix.network"));
      setGranted((cu) => ({ ...cu, [role]: truoc }));
    } finally {
      setDangGui(null);
    }
  }

  const roles = matrix.roles ?? [];
  const groups = matrix.groups ?? [];

  return (
    <Card as="section" data-testid="staff-matrix">
      <CardTitle as="h2">{t("matrixTitle")}</CardTitle>

      <div className="space-y-2">
        {loi ? <Alert tone="danger">{loi}</Alert> : null}

        {groups.length === 0 ? (
          <EmptyState size="sm" title={t("matrix.empty")} />
        ) : (
          <>
            <TableContainer>
              <Table>
                <TableCaption visuallyHidden>{t("matrixTitle")}</TableCaption>
                <TableHeader>
                  <TableRow>
                    <TableHead
                      className="sticky left-0"
                      style={{ background: "var(--surface)" }}
                    >
                      {t("matrix.permission")}
                    </TableHead>
                    {roles.map((r) => (
                      <TableHead key={r} className="text-center">
                        {r}
                      </TableHead>
                    ))}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {groups.map((g) => (
                    <Fragment key={`g-${g.name}`}>
                      <TableRow>
                        <TableHead
                          scope="rowgroup"
                          colSpan={1 + roles.length}
                          style={{ background: "var(--surface-alt)" }}
                        >
                          {g.name}
                        </TableHead>
                      </TableRow>
                      {(g.permissions ?? []).map((p) => {
                        // 📌 Chuẩn hoá **một chỗ** (spec OpenAPI để mọi prop tham chiếu là nullable).
                        const tenQuyen = p.name ?? "";
                        const nhanQuyen = p.displayName ?? tenQuyen;

                        return (
                          <TableRow key={tenQuyen}>
                            <TableCell
                              style={{ paddingLeft: p.parentName ? 24 : undefined }}
                            >
                              <span title={tenQuyen}>{nhanQuyen}</span>
                              {p.laQuyenDoc ? (
                                <span
                                  className="ml-1 text-[10px]"
                                  style={{ color: "var(--text-muted-strong)" }}
                                >
                                  {t("matrix.readOnly")}
                                </span>
                              ) : null}
                            </TableCell>
                            {roles.map((r) => {
                              const dang = (granted[r] ?? new Set<string>()).has(tenQuyen);
                              const khoa = `${r}::${tenQuyen}`;

                              return (
                                <TableCell key={khoa} className="text-center">
                                  <Checkbox
                                    checked={dang}
                                    disabled={dangGui === khoa}
                                    aria-label={t("matrix.cell", {
                                      permission: nhanQuyen,
                                      role: r,
                                    })}
                                    onCheckedChange={(value) =>
                                      void doi(r, tenQuyen, value === true)
                                    }
                                  />
                                </TableCell>
                              );
                            })}
                          </TableRow>
                        );
                      })}
                    </Fragment>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>

            <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("matrix.inheritedNote")}
            </p>
          </>
        )}
      </div>
    </Card>
  );
}
