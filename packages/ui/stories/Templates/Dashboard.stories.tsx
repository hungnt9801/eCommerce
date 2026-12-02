import type { CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Button,
  Card,
  CardHeader,
  CardTitle,
  Chart,
  ErrorState,
  PageHeader,
  Skeleton,
  StatCard,
  int,
  money,
  qty,
  type ChartLabels,
  type ChartRow,
  type ChartSeries,
  type PageHeaderLabels,
  type StatCardLabels,
} from "../../src/index";

/**
 * **Template `Templates/Dashboard`** (BR-21/BR-24, §3.10). Ghép `PageHeader` →
 * 4 `StatCard` (`size="lg"`, mỗi thẻ là link tới màn chi tiết) → `Chart` 7 ngày
 * (bar xếp chồng, có `summary` + bảng thay thế A-17) → `Card` khối luồng.
 *
 * - Dữ liệu giả **tất định** trong story, **0** gọi API/`fetch`; mọi chuỗi hiển
 *   thị nằm ở story/labels (`D-353`), component gói nhận qua props.
 * - Sáng/tối/compact đổi bằng toolbar Storybook (`data-theme`/`data-density`).
 * - Ba trạng thái: `Loading` (skeleton từng pattern) · `Empty` (**`—`** +
 *   "chưa tổng hợp", **không** phải lỗi) · `Error` (`ErrorState` + "Thử lại",
 *   ẩn 4 thẻ + chart theo `D-381`).
 */

const BUSINESS = "demo";

const pageStyle: CSSProperties = {
  display: "grid",
  gap: "var(--space-4)",
  padding: "var(--space-6)",
};

const kpiGridStyle: CSSProperties = {
  display: "grid",
  gridTemplateColumns: "repeat(4, minmax(0, 1fr))",
  gap: "var(--space-3)",
};

const hintStyle: CSSProperties = {
  margin: 0,
  fontSize: "var(--font-size-sm)",
  color: "var(--text-muted-strong)",
};

const flowListStyle: CSSProperties = {
  margin: 0,
  paddingLeft: "var(--space-5)",
  display: "grid",
  gap: "var(--space-1)",
  fontSize: "var(--font-size-sm)",
  color: "var(--text-muted-strong)",
};

const headerLabels: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

const statLabels: StatCardLabels = {
  comparePeriod: "so với hôm qua",
  up: "tăng",
  down: "giảm",
  flat: "không đổi",
  sparklineAlt: (days) => `Xu hướng ${days} ngày`,
  error: "Không tải được số liệu",
};

const chartLabels: ChartLabels = {
  imgAlt: "Biểu đồ doanh thu 7 ngày gần nhất",
  showTable: "Xem bảng số liệu",
  tableCaption: "Số liệu doanh thu 7 ngày",
  columnLabel: "Ngày",
  columnTotal: "Tổng",
  empty: "Chưa có dữ liệu để vẽ biểu đồ.",
  loading: "Đang tải biểu đồ…",
};

const series: ChartSeries[] = [
  { key: "banLe", name: "Bán lẻ", tone: "primary" },
  { key: "donHang", name: "Đơn hàng", tone: "secondary" },
];

const chartData: ChartRow[] = [
  { label: "26/11", values: { banLe: 8200000, donHang: 5400000 } },
  { label: "27/11", values: { banLe: 9100000, donHang: 6200000 } },
  { label: "28/11", values: { banLe: 7800000, donHang: 4900000 } },
  { label: "29/11", values: { banLe: 10400000, donHang: 6800000 } },
  { label: "30/11", values: { banLe: 11200000, donHang: 7300000 } },
  { label: "01/12", values: { banLe: 9600000, donHang: 6100000 } },
  { label: "02/12", values: { banLe: 12480000, donHang: 8060000 } },
];

const chartSummary =
  "Doanh thu 7 ngày đạt 113.540.000 ₫, trong đó bán lẻ 68.780.000 ₫ và đơn hàng 44.760.000 ₫.";

const emptyChartSummary = "Chưa có số liệu doanh thu 7 ngày.";

interface KpiSpec {
  key: string;
  label: string;
  value: string;
  unit?: string;
  href: string;
  delta?: { value: number; direction: "up" | "down" | "flat"; label?: string };
}

const DEFAULT_KPIS: KpiSpec[] = [
  {
    key: "revenue",
    label: "Doanh thu hôm nay",
    value: money(12480000),
    unit: "₫",
    href: `/${BUSINESS}/report/revenue`,
    delta: { value: 8.2, direction: "up", label: "so với hôm qua" },
  },
  {
    key: "invoices",
    label: "Hoá đơn bán lẻ",
    value: int(86),
    href: `/${BUSINESS}/pos/bill/list`,
    delta: { value: 3.5, direction: "up", label: "so với hôm qua" },
  },
  {
    key: "orders",
    label: "Đơn hàng hôm nay",
    value: int(42),
    href: `/${BUSINESS}/order/manage`,
    delta: { value: 5, direction: "up", label: "so với hôm qua" },
  },
  {
    key: "stock",
    label: "Tồn kho khả dụng",
    value: qty(18450),
    unit: "SP",
    href: `/${BUSINESS}/report/inventory`,
    delta: { value: 2.4, direction: "down", label: "8 SKU sắp hết" },
  },
];

const flowItems = [
  "Đăng nhập một lần qua Auth.js/OIDC rồi mở khoá từng màn theo quyền.",
  "Quyền kiểm ở server; menu chỉ ẩn — không thay cho kiểm quyền.",
  "Dữ liệu đọc từ read-model đã tổng hợp, không quét chứng từ mỗi lần mở.",
  "Số KPI hôm nay cập nhật theo job tổng hợp chạy mỗi 15 phút.",
  "Chưa tổng hợp thì hiện —, không giả 0 đồng.",
];

export type DashboardState = "default" | "loading" | "empty" | "error";

function FlowSkeleton() {
  return (
    <div style={{ display: "grid", gap: "var(--space-2)" }} aria-hidden="true">
      <Skeleton height={14} width="72%" />
      <Skeleton height={14} width="64%" />
      <Skeleton height={14} width="80%" />
      <Skeleton height={14} width="58%" />
      <Skeleton height={14} width="68%" />
    </div>
  );
}

function DashboardPage({ state }: { state: DashboardState }) {
  const loading = state === "loading";
  const empty = state === "empty";
  const error = state === "error";

  const kpis = empty
    ? DEFAULT_KPIS.map((kpi) => ({
        ...kpi,
        value: "—",
        unit: undefined,
        delta: undefined,
      }))
    : DEFAULT_KPIS;

  return (
    <main style={pageStyle}>
      <PageHeader
        labels={headerLabels}
        title="Trang chủ"
        description="Ngày kinh doanh 02/12/2026 · Mốc đã tổng hợp: 02/12/2026"
        actions={
          <Button asChild variant="secondary">
            <a href={`/${BUSINESS}/report/revenue`}>Xem báo cáo doanh thu</a>
          </Button>
        }
      />

      {error ? (
        <ErrorState
          title="Không tải được số liệu trang chủ"
          description="Lời gọi KPI hoặc doanh thu 7 ngày thất bại. Kiểm tra kết nối rồi thử lại."
          onRetry={() => {}}
          retryLabel="Thử lại"
        />
      ) : (
        <>
          <section aria-label="Chỉ số hôm nay" style={kpiGridStyle}>
            {kpis.map((kpi) => (
              <StatCard
                key={kpi.key}
                size="lg"
                label={kpi.label}
                value={kpi.value}
                unit={kpi.unit}
                href={kpi.href}
                delta={loading ? undefined : kpi.delta}
                loading={loading}
                labels={statLabels}
              />
            ))}
          </section>

          {empty ? (
            <p style={hintStyle}>
              Chưa tổng hợp số liệu cho hôm nay — các chỉ số hiển thị — thay
              vì 0.
            </p>
          ) : null}

          <Card>
            <CardHeader>
              <CardTitle as="h2">Doanh thu 7 ngày</CardTitle>
            </CardHeader>
            <Chart
              id="dashboard-revenue"
              kind="bar"
              data={empty ? [] : chartData}
              series={series}
              summary={empty ? emptyChartSummary : chartSummary}
              labels={chartLabels}
              loading={loading}
              formatValue={(value) => `${money(value)} ₫`}
            />
          </Card>

          <Card>
            <CardHeader>
              <CardTitle as="h2">Luồng đang chạy</CardTitle>
            </CardHeader>
            {loading ? (
              <FlowSkeleton />
            ) : (
              <ul style={flowListStyle}>
                {flowItems.map((item) => (
                  <li key={item}>{item}</li>
                ))}
              </ul>
            )}
          </Card>
        </>
      )}
    </main>
  );
}

const meta = {
  title: "Templates/Dashboard",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <DashboardPage state="default" />,
};

export const Loading: Story = {
  name: "Loading",
  render: () => <DashboardPage state="loading" />,
};

export const Empty: Story = {
  name: "Empty",
  render: () => <DashboardPage state="empty" />,
};

export const Error: Story = {
  name: "Error",
  render: () => <DashboardPage state="error" />,
};
