"use client";

import { useTranslations } from "next-intl";
import type { DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

/**
 * Bộ nhãn `DataTable` dùng chung cho hai bảng của màn Điểm thưởng (lịch sử bút toán · khách lệch đối soát).
 * Nhãn riêng của bảng (`caption`/`empty`/`error`) lấy từ `common.loyalty.<nhom>.*`; phần còn lại dùng chung
 * `common.dataTable`. `empty` ≠ `error` (F3) — hai khoá khác nhau.
 */
export function useLoyaltyTableLabels(nhom: "ledger" | "reconciliation"): DataTableLabels {
  const t = useTranslations("common.loyalty");
  const tc = useTranslations("common.dataTable");

  const rieng =
    nhom === "ledger"
      ? { caption: t("ledger.caption"), empty: t("ledger.empty"), error: t("ledger.error") }
      : {
          caption: t("reconciliation.itemsCaption"),
          empty: t("reconciliation.itemsEmpty"),
          error: t("reconciliation.error"),
        };

  return {
    caption: rieng.caption,
    loading: tc("loading"),
    empty: rieng.empty,
    emptyFiltered: rieng.empty,
    error: rieng.error,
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
