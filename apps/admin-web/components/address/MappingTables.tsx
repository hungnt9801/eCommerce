"use client";

import { useTranslations } from "next-intl";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

import {
  type AddressMappingDto,
  type UnitMappingImportDto,
  KET_CUC_LO,
  LOAI_ANH_XA,
} from "@/lib/address";
import { dateOnly, dateTime, int } from "@/lib/format";

function useNhanBang(caption: string, empty: string): DataTableLabels {
  const tc = useTranslations("common.dataTable");
  const t = useTranslations("common.addressMapping");
  return {
    caption,
    loading: tc("loading"),
    empty,
    emptyFiltered: t("mappings.emptyFiltered"),
    error: t("loadError"),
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

/** Các lô đã nạp, gồm cả lô bị chặn (§10.3, `D-461`). */
export function ImportsTable({ items }: { items: UnitMappingImportDto[] }) {
  const t = useTranslations("common.addressMapping.imports");
  const labels = useNhanBang(t("caption"), t("empty"));

  const soCot = (key: "soDongThem" | "soDongNgungHieuLuc" | "soDongKhongConHieuLuc") => ({
    key,
    header: t(key),
    width: 100,
    numeric: true,
    cell: (row: UnitMappingImportDto) => int(row[key] ?? 0),
  });

  const columns: DataTableColumn<UnitMappingImportDto>[] = [
    { key: "source", header: t("sourceName"), width: 170, cell: (row) => row.sourceName || "—" },
    { key: "legal", header: t("legalBasis"), width: 200, cell: (row) => row.legalBasis || "—" },
    { key: "effective", header: t("effectiveFrom"), width: 110, cell: (row) => dateOnly(row.effectiveFrom) },
    { key: "imported", header: t("importedAt"), width: 140, cell: (row) => dateTime(row.importedAtUtc) },
    {
      key: "outcome",
      header: t("outcome"),
      width: 160,
      cell: (row) => (
        <Badge tone={row.outcome === "Applied" ? "success" : "danger"}>
          {(KET_CUC_LO as readonly string[]).includes(row.outcome ?? "")
            ? t(`outcomes.${row.outcome}`)
            : (row.outcome ?? "—")}
        </Badge>
      ),
    },
    {
      key: "error",
      header: t("errorCode"),
      width: 190,
      cell: (row) => (row.errorCode ? <span className="font-mono text-[11px]">{row.errorCode}</span> : "—"),
    },
    soCot("soDongThem"),
    soCot("soDongNgungHieuLuc"),
    soCot("soDongKhongConHieuLuc"),
  ];

  return (
    <DataTable<UnitMappingImportDto>
      rows={items}
      columns={columns}
      rowKey={(row) => row.id ?? ""}
      labels={labels}
      loading={false}
      emptyVariant="empty"
    />
  );
}

/** Dòng ánh xạ (chỉ đọc) để điều tra ca `Partial`. */
export function MappingsTable({ items, filtered }: { items: AddressMappingDto[]; filtered: boolean }) {
  const t = useTranslations("common.addressMapping.mappings");
  const tCap = useTranslations("common.addressMapping.level");
  const labels = useNhanBang(t("caption"), t("empty"));

  const donVi = (version?: number, level?: number, code?: string | null) =>
    `v${version ?? "?"} · ${level === 1 || level === 2 || level === 3 ? tCap(`l${level}`) : (level ?? "?")} · ${code ?? "—"}`;

  const columns: DataTableColumn<AddressMappingDto>[] = [
    { key: "from", header: t("from"), width: 190, cell: (row) => donVi(row.fromSchemaVersion, row.fromLevel, row.fromCode) },
    { key: "to", header: t("to"), width: 190, cell: (row) => donVi(row.toSchemaVersion, row.toLevel, row.toCode) },
    {
      key: "kind",
      header: t("kind"),
      width: 130,
      cell: (row) => (
        <Badge tone={row.mappingKind === "Partial" ? "danger" : "neutral"}>
          {(LOAI_ANH_XA as readonly string[]).includes(row.mappingKind ?? "")
            ? t(`kinds.${row.mappingKind}`)
            : (row.mappingKind ?? "—")}
        </Badge>
      ),
    },
    { key: "coverage", header: t("coverageNote"), width: 220, cell: (row) => row.coverageNote || "—" },
    { key: "legal", header: t("legalBasis"), width: 200, cell: (row) => row.legalBasis || "—" },
    { key: "active", header: t("active"), width: 100, cell: (row) => (row.isActive ? t("yes") : t("no")) },
  ];

  return (
    <DataTable<AddressMappingDto>
      rows={items}
      columns={columns}
      rowKey={(row) => row.id ?? ""}
      labels={labels}
      loading={false}
      emptyVariant={filtered ? "emptyFiltered" : "empty"}
    />
  );
}
