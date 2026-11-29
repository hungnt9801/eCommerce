import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "./Button";

const meta = {
  title: "Primitives/Button",
  component: Button,
  parameters: { layout: "centered" },
  args: { children: "Thêm mới", variant: "primary", size: "md" },
  argTypes: {
    variant: {
      control: "select",
      options: ["primary", "secondary", "outline", "ghost", "danger", "link"],
    },
    size: { control: "select", options: ["md", "sm", "xs"] },
    loading: { control: "boolean" },
    disabled: { control: "boolean" },
  },
} satisfies Meta<typeof Button>;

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
      <div style={caption}>Biến thể (md)</div>
      <div style={row}>
        <Button variant="primary">Thêm mới</Button>
        <Button variant="secondary">Sửa</Button>
        <Button variant="outline">Xuất</Button>
        <Button variant="ghost">Bỏ lọc</Button>
        <Button variant="danger">Xoá</Button>
        <Button variant="link">Chi tiết</Button>
      </div>
      <div style={caption}>Cỡ (primary)</div>
      <div style={row}>
        <Button variant="primary" size="md">
          Md
        </Button>
        <Button variant="primary" size="sm">
          Sm
        </Button>
        <Button variant="primary" size="xs">
          Xs
        </Button>
      </div>
      <div style={caption}>Trạng thái</div>
      <div style={row}>
        <Button variant="primary" loading labels={{ loading: "Đang lưu…" }}>
          Lưu
        </Button>
        <Button variant="primary" disabled>
          Khoá
        </Button>
        <Button variant="secondary" loading labels={{ loading: "Đang tải…" }}>
          Tải
        </Button>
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
