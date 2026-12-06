"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import {
  type NotificationTemplateDto,
  canhBaoThieuTrang,
  nhanKenh,
  nhanMucDich,
  nhanTrangThaiTemplate,
} from "@/lib/notification";

/**
 * **BẢNG MẪU THÔNG BÁO + LỌC PHÍA CLIENT** — `NOT-001`.
 *
 * Lọc **client** (`FilterForm` biến thể `mode="controlled"`, không đổi URL);
 * danh sách tải một trang `pageSize=200`. Giữ cảnh báo thiếu trang và luôn hiện
 * `Archived` (tin cũ còn ghim version đã publish).
 *
 * 🔒 D5/D6: chỉ đổi lớp trình bày; `pageSize`, lời gọi API, luồng mở chi tiết
 * (chỉ qua link `Soạn version`/`Xem`) giữ nguyên.
 */

/** Sentinel cho "Tất cả" — `SelectItem` của Radix không nhận `value=""`. */
const ALL = "__all__";

export function TemplateTable({
  business,
  items,
  total,
  coQuyenPublish,
  error,
}: {
  business: string;
  items: NotificationTemplateDto[];
  total: number;
  coQuyenPublish: boolean;
  error: string | null;
}) {
  const t = useTranslations("common.notifications.templates");
  const tc = useTranslations("common.dataTable");
  const te = useTranslations("common.notifications.enums");
  const router = useRouter();

  const [kenh, setKenh] = useState("");
  const [mucDich, setMucDich] = useState("");
  const [trangThai, setTrangThai] = useState("");
  const [daAp, setDaAp] = useState({ kenh: "", mucDich: "", trangThai: "" });

  const daLoc = useMemo(
    () =>
      items.filter((row) => {
        if (daAp.kenh !== "" && String(row.channelKind ?? "") !== daAp.kenh) return false;
        if (daAp.mucDich !== "" && String(row.purpose ?? "") !== daAp.mucDich) return false;
        if (daAp.trangThai !== "" && String(row.status ?? "") !== daAp.trangThai) return false;
        return true;
      }),
    [items, daAp],
  );

  const thieuTrang = canhBaoThieuTrang(total, items.length);
  const coLoc = daAp.kenh !== "" || daAp.mucDich !== "" || daAp.trangThai !== "";

  function apDung(): void {
    setDaAp({ kenh, mucDich, trangThai });
  }

  function xoaLoc(): void {
    setKenh("");
    setMucDich("");
    setTrangThai("");
    setDaAp({ kenh: "", mucDich: "", trangThai: "" });
  }

  const dataTableLabels: DataTableLabels = {
    caption: t("table.caption"),
    loading: tc("loading"),
    empty: t("table.empty"),
    emptyFiltered: t("table.emptyFiltered"),
    error: t("table.error"),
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

  const columns: DataTableColumn<NotificationTemplateDto>[] = [
    {
      key: "code",
      header: t("table.columns.code"),
      width: 150,
      cell: (row) => (
        <span className="font-mono text-[12px]" style={{ color: "var(--primary)" }}>
          {row.code}
        </span>
      ),
    },
    {
      key: "name",
      header: t("table.columns.name"),
      cell: (row) => <span className="font-medium">{row.name}</span>,
    },
    {
      key: "channel",
      header: t("table.columns.channel"),
      width: 110,
      cell: (row) => nhanKenh(row.channelKind, te),
    },
    {
      key: "language",
      header: t("table.columns.language"),
      width: 90,
      cell: (row) => row.locale ?? "—",
    },
    {
      key: "purpose",
      header: t("table.columns.purpose"),
      width: 150,
      cell: (row) => nhanMucDich(row.purpose, te),
    },
    {
      key: "status",
      header: t("table.columns.status"),
      width: 140,
      cell: (row) => (
        <Badge tone={row.status === 1 ? "success" : row.status === 0 ? "warning" : "neutral"}>
          {nhanTrangThaiTemplate(row.status, te)}
        </Badge>
      ),
    },
    {
      key: "version",
      header: t("table.columns.version"),
      width: 150,
      cell: (row) =>
        row.currentPublishedVersionId ? (
          <span className="font-mono text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {row.currentPublishedVersionId.slice(0, 8)}…
          </span>
        ) : (
          <span className="text-[11px]" style={{ color: "var(--warning-on-soft)" }}>
            {t("table.notPublished")}
          </span>
        ),
    },
    {
      key: "action",
      header: t("table.columns.action"),
      width: 130,
      hideable: false,
      cell: (row) => {
        const archived = row.status === 2;
        const nhan = archived ? t("list.view") : coQuyenPublish ? t("list.edit") : t("list.view");
        return (
          <Link
            className="ui-btn ui-btn--sm"
            href={`/${business}/notifications/templates/${row.id}`}
            title={coQuyenPublish ? t("list.editTitle") : t("list.viewTitle")}
          >
            {nhan}
          </Link>
        );
      },
    },
  ];

  return (
    <div className="space-y-3">
      <Card as="section">
        <div className="flex flex-wrap items-end gap-2">
          <label className="block">
            <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("list.filterChannel")}
            </span>
            <Select value={kenh || ALL} onValueChange={(value) => setKenh(value === ALL ? "" : value)}>
              <SelectTrigger className="mt-0.5" style={{ width: 99, display: "block" }}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={ALL}>{t("list.filterAll")}</SelectItem>
                <SelectItem value="0">{nhanKenh(0, te)}</SelectItem>
                <SelectItem value="1">{nhanKenh(1, te)}</SelectItem>
                <SelectItem value="2">{nhanKenh(2, te)}</SelectItem>
              </SelectContent>
            </Select>
          </label>

          <label className="block">
            <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("list.filterPurpose")}
            </span>
            <Select value={mucDich || ALL} onValueChange={(value) => setMucDich(value === ALL ? "" : value)}>
              <SelectTrigger className="mt-0.5" style={{ width: 175, display: "block" }}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={ALL}>{t("list.filterAll")}</SelectItem>
                <SelectItem value="0">{nhanMucDich(0, te)}</SelectItem>
                <SelectItem value="1">{nhanMucDich(1, te)}</SelectItem>
                <SelectItem value="2">{nhanMucDich(2, te)}</SelectItem>
              </SelectContent>
            </Select>
          </label>

          <label className="block">
            <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("list.filterStatus")}
            </span>
            <Select value={trangThai || ALL} onValueChange={(value) => setTrangThai(value === ALL ? "" : value)}>
              <SelectTrigger className="mt-0.5" style={{ width: 116, display: "block" }}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={ALL}>{t("list.filterAll")}</SelectItem>
                <SelectItem value="0">{nhanTrangThaiTemplate(0, te)}</SelectItem>
                <SelectItem value="1">{nhanTrangThaiTemplate(1, te)}</SelectItem>
                <SelectItem value="2">{nhanTrangThaiTemplate(2, te)}</SelectItem>
              </SelectContent>
            </Select>
          </label>

          <Button type="button" variant="primary" onClick={apDung}>
            {t("list.submit")}
          </Button>
          {coLoc || kenh || mucDich || trangThai ? (
            <Button type="button" variant="ghost" onClick={xoaLoc}>
              {tc("clearFilters")}
            </Button>
          ) : null}

          <div className="ml-auto text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("list.showing", { shown: daLoc.length, loaded: items.length })}
          </div>
        </div>
      </Card>

      {thieuTrang ? (
        <Alert tone="warning">
          {t("list.truncated", {
            shown: items.length,
            total,
            remaining: total - items.length,
          })}
        </Alert>
      ) : null}

      <DataTable<NotificationTemplateDto>
        rows={daLoc}
        columns={columns}
        rowKey={(row) => row.id ?? ""}
        labels={dataTableLabels}
        loading={false}
        error={error ?? undefined}
        onRetry={() => router.refresh()}
        emptyVariant={coLoc ? "emptyFiltered" : "empty"}
        onClearFilters={xoaLoc}
      />

      <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("table.note")}
      </p>
    </div>
  );
}
