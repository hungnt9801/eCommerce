import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card, CardTitle } from "@ecommerce/ui/primitives/Card";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { apiGetSafe } from "@/lib/api";
import {
  type DepartmentDto,
  type PermissionMatrixDto,
  type PhamViCuaToiDto,
  type RoleDataScopeDto,
  type StaffDto,
  type StoreDto,
} from "@/lib/customer";
import { StaffForm } from "@/components/settings/StaffForm";
import { ScopeSelect } from "@/components/settings/ScopeSelect";
import { PermissionMatrix } from "@/components/settings/PermissionMatrix";
import { RoleScopeTable, StaffListTable } from "@/components/settings/StaffListTable";

/**
 * **NHÂN VIÊN & MA TRẬN QUYỀN** (`/{business}/settings/staff`) — `WP-07`.
 *
 * Ba khối, đúng ba câu hỏi người quản lý hỏi:
 * ① **Ai đang làm việc** (nhân viên · cửa hàng · phòng ban · vai trò);
 * ② **Mỗi vai trò thấy dữ liệu nào** (`All`/`Store`/`Own`) — 🔑 đây là thứ quyết định *"nhân viên bật
 *    'chỉ xem dữ liệu của mình' chỉ thấy đơn mình tạo"* (DoD của `WP-07`);
 * ③ **Vai trò nào có quyền gì** (ma trận đọc từ định nghĩa permission thật).
 *
 * 🚨 **Cả ba khối đều đọc từ server** — không có danh sách viết tay trong page: thêm permission/vai trò mới
 * là màn hình tự có (nếu chép tay thì người vận hành **không cấp được**, và không ai biết là thiếu).
 *
 * 🔒 D5/D6 (UI-48): giữ đúng 6 lời gọi `apiGetSafe`, `scopeLabel`, khối phạm vi hiệu lực, empty hướng dẫn
 * và link Khách hàng; chỉ đổi lớp trình bày sang pattern/primitive `@ecommerce/ui`.
 */
export default async function StaffSettingsPage({ params }: { params: Promise<{ business: string }> }) {
  const { business } = await params;
  const t = await getTranslations("common.staff");
  const tScope = await getTranslations("common.staff.scope.options");
  const tPage = await getTranslations("common.pageHeader");
  const tCommon = await getTranslations("common");

  const [nhanVien, cuaHang, phongBan, phamVi, maTran, cuaToi] = await Promise.all([
    apiGetSafe<StaffDto[] | null>("/api/v1/settings/staff", null),
    apiGetSafe<StoreDto[] | null>("/api/v1/settings/stores", null),
    apiGetSafe<DepartmentDto[] | null>("/api/v1/settings/departments", null),
    apiGetSafe<RoleDataScopeDto[] | null>("/api/v1/settings/data-scopes", null),
    apiGetSafe<PermissionMatrixDto | null>("/api/v1/settings/permissions", null),
    apiGetSafe<PhamViCuaToiDto | null>("/api/v1/settings/data-scopes/me", null),
  ]);

  // `null` là **sentinel lỗi** cho 5 nguồn bắt buộc (`D-372`); `cuaToi = null` chỉ là
  // "không có phạm vi riêng" nên **không** tính lỗi.
  const loi = [nhanVien, cuaHang, phongBan, phamVi, maTran].some((x) => x === null);

  const nv = nhanVien ?? [];
  const ch = cuaHang ?? [];
  const pb = phongBan ?? [];
  const pv = phamVi ?? [];
  const mt = maTran ?? { groups: [], roles: [], grantedByRole: {} };
  const roles = mt.roles ?? [];

  const dash = tCommon("notAvailable");
  const scopeLabel = (scope: string | null | undefined): string => {
    switch (scope) {
      case "Store":
        return tScope("store");
      case "Own":
        return tScope("own");
      case "All":
        return tScope("all");
      default:
        return scope ?? dash;
    }
  };

  return (
    <div className="space-y-3" data-testid="settings-staff">
      <PageHeader
        title={t("title")}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
        actions={
          <Button asChild variant="secondary">
            <Link href={`/${business}/customer/list`}>{t("customersLink")}</Link>
          </Button>
        }
      />

      {cuaToi ? (
        <Alert tone="info">
          {t("myScope")}: <b>{scopeLabel(cuaToi.phamVi)}</b>
          {cuaToi.lyDo ? ` — ${cuaToi.lyDo}` : ""}
        </Alert>
      ) : null}

      {loi ? (
        <div className="space-y-2">
          <ErrorState title={t("table.error")} description={t("network")} />
          <Button asChild variant="secondary">
            <Link href={`/${business}/settings/staff`}>{tCommon("retry")}</Link>
          </Button>
        </div>
      ) : (
        <>
          <StaffForm stores={ch} departments={pb} roles={roles} />

          <Card as="section">
            <CardTitle as="h2">{t("table.caption")}</CardTitle>
            <StaffListTable rows={nv} />
          </Card>

          <Card as="section">
            <CardTitle as="h2">{t("scopeTitle")}</CardTitle>
            <div className="space-y-2">
              <ScopeSelect roles={roles} macDinh={roles.find((r) => r.toLowerCase() === "admin") ?? roles[0]} />
              <RoleScopeTable roles={roles} phamVi={pv} />
              <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
                {t("scope.note")}
              </p>
            </div>
          </Card>

          <PermissionMatrix matrix={mt} />
        </>
      )}
    </div>
  );
}
