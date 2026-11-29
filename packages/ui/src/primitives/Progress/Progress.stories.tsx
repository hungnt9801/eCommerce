import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Progress, ProgressCircle } from "./Progress";

const meta = {
  title: "Primitives/Progress",
  component: Progress,
  parameters: { layout: "padded" },
  args: {
    value: 40,
    label: "Tiến độ nhập Excel",
    showValue: true,
    tone: "primary",
    size: "md",
  },
  argTypes: {
    value: { control: { type: "number", min: 0, max: 100 } },
    tone: { control: "select", options: ["primary", "success", "danger"] },
    size: { control: "select", options: ["sm", "md"] },
  },
} satisfies Meta<typeof Progress>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

function StateBlock({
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
        borderRadius: "var(--radius)",
        padding: "var(--space-4)",
        marginBottom: "var(--space-4)",
      }}
    >
      <div
        style={{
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

function Sample() {
  return (
    <div
      style={{
        display: "grid",
        gap: "var(--space-4)",
        maxWidth: "420px",
      }}
    >
      <Progress value={25} label="Đang tải tệp" showValue tone="primary" />
      <Progress value={100} label="Đã đồng bộ" showValue tone="success" />
      <Progress value={60} label="Có lỗi" showValue tone="danger" />
      <Progress value={80} label="Thanh mảnh" showValue size="sm" />
      <Progress value={null} label="Đang không xác định" />
      <div style={{ display: "flex", gap: "var(--space-4)" }}>
        <ProgressCircle value={30} label="Vòng 16 — 30%" />
        <ProgressCircle value={70} label="Vòng 20 — 70%" size={20} tone="success" />
        <ProgressCircle value={null} label="Vòng quay" />
      </div>
    </div>
  );
}

export const Default: Story = {
  render: (args) => (
    <div style={panel}>
      <Progress {...args} />
    </div>
  ),
};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <Sample />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <Sample />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Sample />
      </StateBlock>
    </div>
  ),
};
