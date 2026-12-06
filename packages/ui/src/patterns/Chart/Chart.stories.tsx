import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Chart } from "./Chart";
import { RatioChart } from "./RatioChart";
import { Sparkline as SparklineChart } from "./Sparkline";
import type { ChartLabels, ChartRow, ChartSeries } from "./chart-types";

const labels: ChartLabels = {
  imgAlt: "Biểu đồ doanh thu theo ngày",
  showTable: "Xem bảng dữ liệu",
  tableCaption: "Dữ liệu biểu đồ doanh thu",
  columnLabel: "Ngày",
  columnTotal: "Tổng",
  empty: "Chưa có dữ liệu để vẽ biểu đồ.",
  loading: "Đang tải dữ liệu biểu đồ",
};

const series: ChartSeries[] = [
  { key: "retail", name: "Bán lẻ", tone: "primary" },
  { key: "online", name: "Sàn TMĐT", tone: "secondary" },
];

const data: ChartRow[] = [
  { label: "01/12", values: { retail: 12, online: 8 } },
  { label: "02/12", values: { retail: 18, online: 6 } },
  { label: "03/12", values: { retail: 9, online: 14 } },
  { label: "04/12", values: { retail: 22, online: 12 } },
  { label: "05/12", values: { retail: 16, online: 19 } },
  { label: "06/12", values: { retail: 25, online: 15 } },
  { label: "07/12", values: { retail: 20, online: 23 } },
];

const money = (value: number) => `${value.toLocaleString("vi-VN")} ₫`;

const meta = {
  title: "Patterns/Chart",
  component: Chart,
  parameters: { layout: "fullscreen" },
  args: {
    kind: "bar",
    data,
    series,
    summary:
      "Doanh thu 7 ngày đạt 251 triệu đồng, tăng ở cả bán lẻ và sàn TMĐT.",
    labels,
  },
} satisfies Meta<typeof Chart>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Bar: Story = {
  name: "Bar",
  render: (args) => <Chart {...args} formatValue={money} />,
};

export const Line: Story = {
  name: "Line",
  render: (args) => <Chart {...args} kind="line" formatValue={money} />,
};

export const Ratio: Story = {
  name: "Ratio",
  render: () => (
    <div
      style={{
        display: "grid",
        gridTemplateColumns: "repeat(auto-fit, minmax(280px, 1fr))",
        gap: "var(--space-6)",
      }}
    >
      <RatioChart
        variant="bar"
        items={[
          { label: "Bán lẻ", value: 52, tone: "primary" },
          { label: "Sàn TMĐT", value: 28, tone: "secondary" },
          { label: "Bán buôn", value: 14, tone: "success" },
          { label: "Khác", value: 6, tone: "tertiary" },
        ]}
        summary="Bán lẻ chiếm 52% doanh thu, sàn TMĐT 28%."
        labels={labels}
        formatValue={(value) => `${value}%`}
      />
      <RatioChart
        variant="donut"
        centerLabel="Doanh thu"
        items={[
          { label: "Bán lẻ", value: 52, tone: "primary" },
          { label: "Sàn TMĐT", value: 28, tone: "secondary" },
          { label: "Bán buôn", value: 14, tone: "success" },
          { label: "Khác", value: 6, tone: "tertiary" },
        ]}
        summary="Bán lẻ chiếm 52% doanh thu, sàn TMĐT 28%."
        labels={labels}
        formatValue={(value) => `${value}%`}
      />
    </div>
  ),
};

export const Sparkline: Story = {
  name: "Sparkline",
  render: () => (
    <div
      style={{
        display: "grid",
        gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))",
        gap: "var(--space-6)",
      }}
    >
      <SparklineChart
        points={[12, 15, 14, 18, 21, 20, 25]}
        labels={{ alt: "Xu hướng bán lẻ 7 ngày" }}
        tone="primary"
      />
      <SparklineChart
        points={[8, 9, 7, 12, 14, 16, 15]}
        labels={{ alt: "Xu hướng sàn TMĐT 7 ngày" }}
        tone="secondary"
      />
      <SparklineChart
        points={[5, 5, 5, 5, 5]}
        labels={{ alt: "Xu hướng không đổi" }}
        tone="tertiary"
      />
    </div>
  ),
};

export const Empty: Story = {
  name: "Empty",
  render: () => (
    <div
      style={{
        display: "grid",
        gridTemplateColumns: "repeat(auto-fit, minmax(280px, 1fr))",
        gap: "var(--space-6)",
      }}
    >
      <Chart
        kind="bar"
        data={[]}
        series={series}
        summary="Chưa có doanh thu để tổng hợp."
        labels={labels}
        id="empty-bar"
      />
      <RatioChart
        items={[]}
        summary="Chưa có tỉ lệ doanh thu."
        labels={labels}
        id="empty-ratio"
      />
    </div>
  ),
};
