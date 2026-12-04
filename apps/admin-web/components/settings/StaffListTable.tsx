"use client";

import { useTranslations } from "next-intl";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

import type { RoleDataScopeDto, StaffDto } from "@/lib/customer";

/**
 * **2 bảng của màn Nhân viên** — adapter client mỏng cho `DataTable`
 * (`docs/ui/08-chuyen-dot-1.md` §3.12, BR-17). Server page tải dữ liệu rồi
 * truyền xuống; wrapper chỉ nối cột + nhãn.
 *
 * 🔒 Một tệp wrapper duy nhất chứa **cả** bảng danh sách nhân viên và bảng
 * phạm vi theo vai trò (BR-01): hai export, không tạo tệp wrapper thứ hai.
 * 🔒 D5/D6: không đổi URL/endpoint/payload; chỉ đổi lớp trình bày.
 */

function dataTableLabels(
  t: (key: string) => string,
  tc: (key: string, values?: Record<string, string | number>) => string,
  caption: string,
): DataTableLabels {
  return {
    caption,
    loading: tc("loading"),
    empty: t("empty"),
    emptyFiltered: t("emptyFiltered"),
    error: t("error"),
    retry: tc("retry"),
    selectRow: (rowName) => tc("selectRow", { rowName }),
    selectAllPage: tc("selectAllPage"),
    selectAllMatching: (count) => tc("selectAllMatching", { count: String(count) }),
    clearSelection: tc("clearSelection"),
    sortAsc: (column) => tc("sortAsc", { column }),
    sortDesc: (column) => tc("sortDesc", { column }),
    sortNone: (column) => tc("sortNone", { column }),
    groupCount: (count) => tc("groupCount", { count: String(count) }),
    totalRow: tc("totalRow"),
    clearFilters: tc("clearFilters"),
  };
}

function scopeLabel(
  scope: string | null | undefined,
  t: (key: "all" | "store" | "own") => string,
  dash: string,
): string {
  switch (scope) {
    case "Store":
      return t("store");
    case "Own":
      return t("own");
    case "All":
      return t("all");
    default:
      return scope ?? dash;
  }
}

export function StaffListTable({ rows }: { rows: StaffDto[] }) {
  const t = useTranslations("common.staff");
  const tt = useTranslations("common.staff.table");
  const tScope = useTranslations("common.staff.scope.options");
  const tc = useTranslations("common.dataTable");
  const tCommon = useTranslations("common");

  const dash = tCommon("notAvailable");

  const columns: DataTableColumn<StaffDto>[] = [
    {
      key: "code",
      header: tt("columns.code"),
      width: 110,
      cell: (row) => <span className="font-mono text-[11px]">{row.code ?? dash}</span>,
    },
    {
      key: "name",
      header: tt("columns.name"),
      rowHeader: true,
      cell: (row) => row.name ?? dash,
    },
    {
      key: "account",
      header: tt("columns.account"),
      width: 130,
      cell: (row) =>
        row.identityUserId ? (
          <span className="font-mono text-[11px]">{row.identityUserId.slice(0, 8)}…</span>
        ) : (
          <span style={{ color: "var(--text-muted-strong)" }}>{t("accountUnassigned")}</span>
        ),
    },
    {
      key: "store",
      header: tt("columns.store"),
      width: 150,
      cell: (row) => row.storeName ?? dash,
    },
    {
      key: "department",
      header: tt("columns.department"),
      width: 150,
      cell: (row) => row.departmentName ?? dash,
    },
    {
      key: "role",
      header: tt("columns.role"),
      width: 130,
      cell: (row) => row.roleName ?? dash,
    },
    {
      key: "scope",
      header: tt("columns.scope"),
      width: 150,
      cell: (row) => scopeLabel(row.phamViHieuLuc, tScope, dash),
    },
    {
      key: "active",
      header: tt("columns.active"),
      width: 110,
      cell: (row) => (row.isActive ? t("activeYes") : t("activeNo")),
    },
  ];

  return (
    <DataTable<StaffDto>
      rows={rows}
      columns={columns}
      rowKey={(row) => row.id}
      labels={dataTableLabels(tt, tc, tt("caption"))}
      loading={false}
      emptyVariant="empty"
    />
  );
}

/** Một dòng bảng phạm vi; nhãn đã dịch ở client để `en` không lẫn tiếng Việt. */
type ScopeRow = { role: string; scope: string; meaning: string };

export function RoleScopeTable({
  roles,
  phamVi,
}: {
  roles: string[];
  phamVi: RoleDataScopeDto[];
}) {
  const ts = useTranslations("common.staff.scope");
  const tt = useTranslations("common.staff.scope.table");
  const tScope = useTranslations("common.staff.scope.options");
  const tNotes = useTranslations("common.staff.scope.notes");
  const tc = useTranslations("common.dataTable");
  const tCommon = useTranslations("common");

  const dash = tCommon("notAvailable");
  const theoVaiTro = new Map(phamVi.map((x) => [x.roleName, x]));

  const rows: ScopeRow[] = roles.map((role) => {
    const dong = theoVaiTro.get(role);
    const scope = dong?.scope ?? null;

    return {
      role,
      scope: dong ? scopeLabel(scope, tScope, dash) : ts("defaultAll"),
      meaning: dong
        ? scopeNote(scope, tNotes) ?? dong.scopeLabel ?? dash
        : ts("systemDefault"),
    };
  });

  const columns: DataTableColumn<ScopeRow>[] = [
    {
      key: "role",
      header: ts("role"),
      rowHeader: true,
      cell: (row) => <span className="font-mono text-[11px]">{row.role}</span>,
    },
    {
      key: "scope",
      header: ts("scope"),
      cell: (row) => row.scope,
    },
    {
      key: "meaning",
      header: ts("meaning"),
      cell: (row) => <span style={{ color: "var(--text-muted-strong)" }}>{row.meaning}</span>,
    },
  ];

  return (
    <DataTable<ScopeRow>
      rows={rows}
      columns={columns}
      rowKey={(row) => row.role}
      labels={dataTableLabels(tt, tc, tt("caption"))}
      loading={false}
      emptyVariant="empty"
    />
  );
}

function scopeNote(
  scope: string | null | undefined,
  t: (key: "all" | "store" | "own") => string,
): string | null {
  switch (scope) {
    case "Store":
      return t("store");
    case "Own":
      return t("own");
    case "All":
      return t("all");
    default:
      return null;
  }
}
