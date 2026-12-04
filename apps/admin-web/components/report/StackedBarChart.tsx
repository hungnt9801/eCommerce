import { getTranslations } from "next-intl/server";
import { Chart, type ChartLabels, type ChartRow, type ChartSeries } from "@ecommerce/ui/patterns/Chart";

/**
 * **Adapter mỏng trên `Chart`** (`UI-49` §1.1, BR-01/BR-13/BR-14) cho Dashboard.
 *
 * 🔒 Giữ **nguyên** tên/export/props `{points, aMau, bMau}` để call site Dashboard không đổi;
 *    hai tham số màu cũ (`aMau`/`bMau`, trước đây có một mã xám dạng hex) **không còn dùng** — màu
 *    do token `tone` của `Chart` quyết định (`primary`/`secondary`), không hex trong component.
 *    `summary` bắt buộc (A-17) dựng từ dữ liệu; `labels` đọc qua `next-intl`.
 */
export type BarDiem = {
  label: string;
  a: number;
  b: number;
  aTen: string;
  bTen: string;
};

export async function StackedBarChart({
  points,
  id = "stacked-bar-chart",
}: {
  points: BarDiem[];
  /** Giữ chỗ API cũ; màu thực tế lấy từ token của `Chart`. */
  aMau: string;
  /** Giữ chỗ API cũ; màu thực tế lấy từ token của `Chart`. */
  bMau: string;
  /** Nguồn `{id}-summary` (D-382); khối >1 biểu đồ phải truyền id duy nhất. */
  id?: string;
}) {
  const t = await getTranslations("common.chart");

  const data: ChartRow[] = points.map((p) => ({
    label: p.label,
    values: { a: p.a, b: p.b },
  }));

  const series: ChartSeries[] = [
    { key: "a", name: t("series.primary"), tone: "primary" },
    { key: "b", name: t("series.secondary"), tone: "secondary" },
  ];

  const summary =
    points.length === 0
      ? t("empty")
      : points
          .map((p) => `${p.label}: ${(p.a + p.b).toLocaleString("vi-VN")}`)
          .join(" · ");

  const labels: ChartLabels = {
    imgAlt: t("revenueAlt"),
    showTable: t("showTable"),
    tableCaption: t("tableCaption"),
    columnLabel: t("columnLabel"),
    columnTotal: t("columnTotal"),
    empty: t("empty"),
    loading: t("loading"),
  };

  return (
    <Chart
      id={id}
      kind="bar"
      data={data}
      series={series}
      summary={summary}
      labels={labels}
      formatValue={(value) => value.toLocaleString("vi-VN")}
    />
  );
}
