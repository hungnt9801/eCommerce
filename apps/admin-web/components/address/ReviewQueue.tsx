"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert, type AlertTone } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

import { type AddressReviewDto, LY_DO_REVIEW, TRANG_THAI_REVIEW, diaChiGocTomTat } from "@/lib/address";
import { dateTime } from "@/lib/format";
import { ReviewDetail } from "@/components/address/ReviewDetail";

function tonTrangThai(status: string | null | undefined): "success" | "danger" | "warning" | "neutral" {
  if (status === "Confirmed") return "success";
  if (status === "Rejected") return "danger";
  if (status === "Pending") return "warning";
  return "neutral";
}

/** Bảng hàng đợi + chi tiết ca đang mở (một ca tại một thời điểm). */
export function ReviewQueue({ items, filtered }: { items: AddressReviewDto[]; filtered: boolean }) {
  const t = useTranslations("common.addressReview");
  const tc = useTranslations("common.dataTable");
  const router = useRouter();
  const [moId, setMoId] = useState<string | null>(null);
  const [thongBao, setThongBao] = useState<{ tone: AlertTone; text: string } | null>(null);

  const dangMo = items.find((x) => x.reviewLedgerId === moId) ?? null;

  function ketThuc(tone: AlertTone, text: string) {
    setThongBao({ tone, text });
    setMoId(null);
    router.refresh();
  }

  const labels: DataTableLabels = {
    caption: t("table.caption"),
    loading: tc("loading"),
    empty: t("table.empty"),
    emptyFiltered: t("table.emptyFiltered"),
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

  const columns: DataTableColumn<AddressReviewDto>[] = [
    {
      key: "occurred",
      header: t("table.occurredAt"),
      width: 140,
      cell: (row) => <span className="tabular">{dateTime(row.occurredAtUtc)}</span>,
    },
    { key: "original", header: t("table.original"), width: 320, cell: (row) => diaChiGocTomTat(row) || "—" },
    { key: "source", header: t("table.source"), width: 140, cell: (row) => row.sourceEntityType || "—" },
    {
      key: "reason",
      header: t("table.reason"),
      width: 190,
      cell: (row) =>
        (LY_DO_REVIEW as readonly string[]).includes(row.reasonCode ?? "")
          ? t(`reason.${row.reasonCode}`)
          : (row.reasonCode ?? "—"),
    },
    {
      key: "status",
      header: t("table.status"),
      width: 130,
      cell: (row) => (
        <Badge tone={tonTrangThai(row.status)}>
          {(TRANG_THAI_REVIEW as readonly string[]).includes(row.status ?? "")
            ? t(`status.${row.status}`)
            : (row.status ?? "—")}
        </Badge>
      ),
    },
    {
      key: "deadline",
      header: t("table.deadline"),
      width: 140,
      cell: (row) => <span className="tabular">{dateTime(row.reviewDeadlineUtc)}</span>,
    },
    {
      key: "open",
      header: t("table.action"),
      width: 90,
      hideable: false,
      cell: (row) => {
        const mo = row.reviewLedgerId === moId;
        return (
          <Button
            type="button"
            variant="ghost"
            aria-expanded={mo}
            onClick={() => {
              setThongBao(null);
              setMoId(mo ? null : (row.reviewLedgerId ?? null));
            }}
          >
            {mo ? t("table.close") : t("table.open")}
          </Button>
        );
      },
    },
  ];

  return (
    <div className="space-y-3">
      {thongBao ? <Alert tone={thongBao.tone}>{thongBao.text}</Alert> : null}

      <DataTable<AddressReviewDto>
        rows={items}
        columns={columns}
        rowKey={(row) => row.reviewLedgerId ?? ""}
        labels={labels}
        loading={false}
        emptyVariant={filtered ? "emptyFiltered" : "empty"}
      />

      {dangMo ? (
        <ReviewDetail
          key={dangMo.reviewLedgerId}
          review={dangMo}
          onDone={(text) => ketThuc("success", text)}
          onStale={(text) => ketThuc("warning", text)}
        />
      ) : null}
    </div>
  );
}
