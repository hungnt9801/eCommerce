import type { ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { StatCard, type StatCardLabels } from "./StatCard";

const labels: StatCardLabels = {
  comparePeriod: "so với kỳ trước",
  up: "tăng",
  down: "giảm",
  flat: "không đổi",
  sparklineAlt: (days) => `Xu hướng ${days} ngày`,
  error: "Không tải được số liệu",
};

function Section({
  title,
  theme,
  density,
  children,
}: {
  title: string;
  theme?: "light" | "dark";
  density?: "comfortable" | "compact";
  children: ReactNode;
}) {
  return (
    <section
      data-theme={theme}
      data-density={density}
      style={{
        background: "var(--surface-app)",
        color: "var(--text)",
        padding: "var(--space-6)",
        marginBottom: "var(--space-4)",
      }}
    >
      <div
        style={{
          fontFamily: "var(--font)",
          fontSize: "var(--font-size-sm)",
          fontWeight: "var(--fw-semibold)",
          marginBottom: "var(--space-3)",
        }}
      >
        {title}
      </div>
      {children}
    </section>
  );
}

function Row({ children }: { children: ReactNode }) {
  return (
    <div
      style={{
        display: "grid",
        gridTemplateColumns: "repeat(auto-fit, minmax(200px, 1fr))",
        gap: "var(--space-4)",
      }}
    >
      {children}
    </div>
  );
}

function KpiRow() {
  return (
    <Row>
      <StatCard label="Doanh thu" value="1.470.000.000" unit="₫" labels={labels} />
      <StatCard label="Đơn hàng" value="1.284" labels={labels} />
      <StatCard label="Khách mới" value="312" labels={labels} />
      <StatCard label="Tồn kho" value="18.920" unit="SP" labels={labels} />
    </Row>
  );
}

function DeltaRow() {
  return (
    <Row>
      <StatCard
        label="Doanh thu"
        value="1.470.000.000"
        unit="₫"
        delta={{ value: 12.5, direction: "up" }}
        labels={labels}
      />
      <StatCard
        label="Đơn huỷ"
        value="24"
        delta={{ value: 3.1, direction: "down" }}
        labels={labels}
      />
      <StatCard
        label="Tồn kho"
        value="18.920"
        unit="SP"
        delta={{ value: 0, direction: "flat" }}
        labels={labels}
      />
    </Row>
  );
}

const meta = {
  title: "Patterns/StatCard",
  component: StatCard,
  parameters: { layout: "fullscreen" },
  args: {
    label: "Doanh thu",
    value: "1.470.000",
    labels,
  },
} satisfies Meta<typeof StatCard>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <KpiRow />,
};

export const Delta: Story = {
  name: "Delta",
  render: () => <DeltaRow />,
};

export const Sparkline: Story = {
  name: "Sparkline",
  render: () => (
    <Row>
      <StatCard
        label="Doanh thu 7 ngày"
        value="392.000.000"
        unit="₫"
        delta={{ value: 8.4, direction: "up" }}
        sparkline={{ points: [120, 135, 128, 160, 172, 168, 190] }}
        labels={labels}
      />
      <StatCard
        label="Đơn hàng 7 ngày"
        value="486"
        delta={{ value: 2.2, direction: "down" }}
        sparkline={{ points: [72, 80, 76, 68, 64, 70, 62] }}
        labels={labels}
      />
    </Row>
  ),
};

export const Loading: Story = {
  name: "Loading",
  render: () => (
    <Row>
      <StatCard label="Doanh thu" value="—" loading labels={labels} />
      <StatCard label="Đơn hàng" value="—" size="lg" loading labels={labels} />
    </Row>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <DeltaRow />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <DeltaRow />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <DeltaRow />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <DeltaRow />
      </Section>
    </>
  ),
};
