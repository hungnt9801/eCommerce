import type { ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Timeline, type TimelineLabels } from "./Timeline";

const labels: TimelineLabels = {
  empty: "Chưa có hoạt động",
  loadMore: "Xem thêm",
  retry: "Thử lại",
  error: "Có lỗi xảy ra",
  loading: "Đang tải…",
  tone: (tone) =>
    ({
      info: "Thông tin",
      success: "Hoàn tất",
      warning: "Cảnh báo",
      danger: "Lỗi",
    })[tone],
};

const items = [
  {
    id: "1",
    time: "2026-11-04T10:30:00+07:00",
    title: "Tạo đơn hàng",
    actor: "Nguyễn An",
    tone: "success" as const,
  },
  {
    id: "2",
    time: "2026-11-04T11:05:00+07:00",
    title: "Xác nhận thanh toán",
    actor: "Hệ thống",
    description: "Chuyển khoản 1.470.000 ₫",
    tone: "info" as const,
  },
  {
    id: "3",
    time: "2026-11-04T14:20:00+07:00",
    title: "Giao vận bị hoãn",
    actor: "GHN",
    description: "Địa chỉ chưa liên hệ được",
    tone: "warning" as const,
  },
  {
    id: "4",
    time: "2026-11-05T08:12:00+07:00",
    title: "Huỷ giao vận",
    actor: "Nguyễn An",
    tone: "danger" as const,
  },
];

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

function TimelineSample() {
  return (
    <div style={{ maxWidth: 520, background: "var(--surface)", padding: "var(--space-4)" }}>
      <Timeline items={items} hasMore onLoadMore={() => {}} labels={labels} />
    </div>
  );
}

const meta = {
  title: "Patterns/Timeline",
  component: Timeline,
  parameters: { layout: "fullscreen" },
  args: { items, labels },
} satisfies Meta<typeof Timeline>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <TimelineSample />,
};

export const Empty: Story = {
  name: "Empty",
  render: () => (
    <div style={{ maxWidth: 520, background: "var(--surface)", padding: "var(--space-4)" }}>
      <Timeline items={[]} labels={labels} />
    </div>
  ),
};

export const Error: Story = {
  name: "Error",
  render: () => (
    <div style={{ maxWidth: 520, background: "var(--surface)", padding: "var(--space-4)" }}>
      <Timeline items={[]} error onRetry={() => {}} labels={labels} />
    </div>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <TimelineSample />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <TimelineSample />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <TimelineSample />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <TimelineSample />
      </Section>
    </>
  ),
};
