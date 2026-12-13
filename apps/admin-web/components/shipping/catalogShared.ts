import { useTranslations } from "next-intl";
import type { DataTableLabels } from "@ecommerce/ui/patterns/DataTable";

import { khoaLoiVanDon } from "@/lib/shipping";
import type { KetQuaCatalog } from "@/lib/shipping-catalog";

export type LoiCatalog = Extract<KetQuaCatalog<unknown>, { kieu: "loi" }>;

/** Nhãn `DataTable` (caption/empty riêng từng bảng; phần còn lại dùng chung `common.dataTable`). */
export function useNhanBang(caption: string, empty: string, emptyFiltered: string, error: string): DataTableLabels {
  const tc = useTranslations("common.dataTable");
  return {
    caption,
    loading: tc("loading"),
    empty,
    emptyFiltered,
    error,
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

/**
 * Thông điệp lỗi ghi: mã `eCommerce:Shipping:0101…0113` → `common.shipping.errors.S01xx` (nội suy từ `error.data`);
 * `403` không mã → quyền; còn lại → thông điệp server hoặc chung.
 */
export function thongDiepLoiCatalog(
  t: ReturnType<typeof useTranslations>,
  loi: LoiCatalog,
  dash: string,
): string {
  const khoa = khoaLoiVanDon(loi.maLoi);
  if (khoa) {
    const d = loi.duLieu;
    return t(`errors.${khoa}`, {
      provider: d.provider ?? dash,
      reason: d.reason ?? dash,
      n: d.n ?? dash,
      from: d.from ?? dash,
      to: d.to ?? dash,
    });
  }
  if (loi.status === 403) return t("errors.forbidden");
  return loi.thongDiep || t("errors.generic");
}
