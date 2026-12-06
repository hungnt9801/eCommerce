import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { IconButton } from "./IconButton";

function PlusIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M10 4v12M4 10h12"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
      />
    </svg>
  );
}

function CloseIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M5 5l10 10M15 5L5 15"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
      />
    </svg>
  );
}

function EditIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M4 16h3l8-8-3-3-8 8v3z"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinejoin="round"
      />
    </svg>
  );
}

const meta = {
  title: "Primitives/IconButton",
  component: IconButton,
  parameters: { layout: "centered" },
  args: { "aria-label": "Thêm mới", variant: "ghost", size: "md", children: <PlusIcon /> },
  argTypes: {
    variant: {
      control: "select",
      options: ["primary", "secondary", "outline", "ghost", "danger"],
    },
    size: { control: "select", options: ["md", "sm", "xs"] },
    disabled: { control: "boolean" },
  },
} satisfies Meta<typeof IconButton>;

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
        <IconButton aria-label="Thêm mới" variant="primary">
          <PlusIcon />
        </IconButton>
        <IconButton aria-label="Sửa" variant="secondary">
          <EditIcon />
        </IconButton>
        <IconButton aria-label="Xuất" variant="outline">
          <EditIcon />
        </IconButton>
        <IconButton aria-label="Bỏ lọc" variant="ghost">
          <CloseIcon />
        </IconButton>
        <IconButton aria-label="Xoá" variant="danger">
          <CloseIcon />
        </IconButton>
      </div>
      <div style={caption}>Cỡ (ghost)</div>
      <div style={row}>
        <IconButton aria-label="Md" variant="ghost" size="md">
          <PlusIcon />
        </IconButton>
        <IconButton aria-label="Sm" variant="ghost" size="sm">
          <PlusIcon />
        </IconButton>
        <IconButton aria-label="Xs" variant="ghost" size="xs">
          <PlusIcon />
        </IconButton>
      </div>
      <div style={caption}>Tắt</div>
      <div style={row}>
        <IconButton aria-label="Đang khoá" variant="secondary" disabled>
          <EditIcon />
        </IconButton>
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
