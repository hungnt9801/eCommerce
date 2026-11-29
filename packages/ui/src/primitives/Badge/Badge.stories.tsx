import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Badge, CountBadge } from "./Badge";

const TONES = [
  "neutral",
  "success",
  "warning",
  "warning2",
  "danger",
  "info",
  "primary",
] as const;

const meta = {
  title: "Primitives/Badge",
  component: Badge,
  parameters: { layout: "centered" },
  args: { children: "Đã ghi sổ", tone: "success", dot: false },
  argTypes: {
    tone: { control: "select", options: TONES },
    dot: { control: "boolean" },
  },
} satisfies Meta<typeof Badge>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const row: CSSProperties = {
  display: "flex",
  flexWrap: "wrap",
  alignItems: "center",
  gap: "var(--space-2)",
  marginBottom: "var(--space-3)",
};

const caption: CSSProperties = {
  fontSize: "var(--font-size-xs)",
  color: "var(--text-muted)",
  marginBottom: "var(--space-1)",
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
    <>
      <div style={caption}>Tông màu</div>
      <div style={row}>
        <Badge tone="neutral">Nháp</Badge>
        <Badge tone="success">Đã ghi sổ</Badge>
        <Badge tone="warning">Chờ duyệt</Badge>
        <Badge tone="warning2">Tạm giữ</Badge>
        <Badge tone="danger">Đã huỷ</Badge>
        <Badge tone="info">Đang giao</Badge>
        <Badge tone="primary">Mới</Badge>
      </div>
      <div style={caption}>Có chấm</div>
      <div style={row}>
        <Badge tone="success" dot>
          Đang bán
        </Badge>
        <Badge tone="neutral" dot>
          Ngừng bán
        </Badge>
      </div>
      <div style={caption}>Badge đếm</div>
      <div style={row}>
        <CountBadge count={0} />
        <CountBadge count={3} />
        <CountBadge count={128} />
      </div>
    </>
  );
}

export const Default: Story = {};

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
