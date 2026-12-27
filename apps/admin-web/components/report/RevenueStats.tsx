"use client";

import { useTranslations } from "next-intl";
import { StatCard, type StatCardLabels } from "@ecommerce/ui/patterns/StatCard";

import { int, money } from "@/lib/format";
import type { BaoCaoDoanhThuDto } from "@/lib/report";

/** Nhãn bắt buộc của `StatCard`, dùng chung với vùng lãi gộp. */
export function statCardLabels(t: ReturnType<typeof useTranslations<"common">>): StatCardLabels {
  return {
    comparePeriod: t("reports.revenue.statCard.comparePeriod"),
    up: t("reports.revenue.statCard.up"),
    down: t("reports.revenue.statCard.down"),
    flat: t("reports.revenue.statCard.flat"),
    sparklineAlt: (days) => t("reports.revenue.statCard.sparklineAlt", { days: String(days) }),
    error: t("reports.revenue.statCard.error"),
  };
}

/**
 * **4 ô KPI của Báo cáo doanh thu** (`UI-49` §3.6, BR-05/BR-11) — wrapper `"use client"`
 * vì `StatCard` là client và `labels.sparklineAlt` là **hàm** (không qua được biên RSC).
 *
 * 🔒 D6: giữ **nguyên** hành vi số — `daTongHop = false` ⇒ `—` (empty, không phải 0),
 *    `0` hợp lệ vẫn hiện `0`, `null`/`undefined` ⇒ `—` (`common.notAvailable`).
 */
export function RevenueStats({
  data,
  daTongHop,
}: {
  data: BaoCaoDoanhThuDto | null;
  /** `bc.daTongHop` đã chuẩn hoá ở page; `false` ⇒ 4 ô hiện `—`. */
  daTongHop: boolean;
}) {
  const t = useTranslations("common");

  const labels = statCardLabels(t);

  const soTien = (n: number | null | undefined): string =>
    daTongHop ? money(n) : t("notAvailable");
  const soLuong = (n: number | null | undefined): string =>
    daTongHop ? int(n) : t("notAvailable");

  return (
    <div className="grid grid-cols-4 gap-3">
      <StatCard size="md" label={t("reports.revenue.kpi.total")} value={soTien(data?.tongDoanhThu)} labels={labels} />
      <StatCard size="md" label={t("reports.revenue.kpi.retail")} value={soTien(data?.doanhThuBanLe)} labels={labels} />
      <StatCard size="md" label={t("reports.revenue.kpi.orders")} value={soTien(data?.doanhThuDonHang)} labels={labels} />
      <StatCard size="md" label={t("reports.revenue.kpi.documents")} value={soLuong(data?.tongSoChungTu)} labels={labels} />
    </div>
  );
}
