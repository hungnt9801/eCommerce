"use client";

import { useTranslations } from "next-intl";
import { StatCard, type StatCardLabels } from "@ecommerce/ui/patterns/StatCard";

/**
 * **4 ô KPI của Trang chủ** (`UI-49` §3.10, BR-05/BR-20) — wrapper `"use client"`
 * vì `StatCard` là client và `labels.sparklineAlt` là **hàm** (không qua được biên RSC).
 *
 * 🔒 D6: page server tính sẵn **chuỗi** `value` (đã định dạng theo `locale`) rồi truyền
 *    xuống; wrapper chỉ gắn `labels` i18n + `href`. `—` (`common.notAvailable`) là empty,
 *    **không** phải lỗi; `0` hợp lệ vẫn hiện `0`.
 */
export type DashboardStatItem = {
  key: string;
  label: string;
  value: string;
  href: string;
};

export function DashboardStats({ items }: { items: DashboardStatItem[] }) {
  const t = useTranslations("dashboard.statCard");

  const labels: StatCardLabels = {
    comparePeriod: t("comparePeriod"),
    up: t("up"),
    down: t("down"),
    flat: t("flat"),
    sparklineAlt: (days) => t("sparklineAlt", { days: String(days) }),
    error: t("error"),
  };

  return (
    <div className="grid grid-cols-4 gap-3">
      {items.map((item) => (
        <StatCard
          key={item.key}
          size="lg"
          label={item.label}
          value={item.value}
          href={item.href}
          labels={labels}
        />
      ))}
    </div>
  );
}
