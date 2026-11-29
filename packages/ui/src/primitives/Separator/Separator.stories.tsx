import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Separator } from "./Separator";

const meta = {
  title: "Primitives/Separator",
  component: Separator,
  parameters: { layout: "centered" },
  args: { orientation: "horizontal", decorative: true },
  argTypes: {
    orientation: { control: "radio", options: ["horizontal", "vertical"] },
    decorative: { control: "boolean" },
  },
} satisfies Meta<typeof Separator>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const caption: CSSProperties = {
  fontSize: "var(--font-size-xs)",
  color: "var(--text-muted)",
  marginBottom: "var(--space-1)",
};

const verticalRow: CSSProperties = {
  display: "flex",
  alignItems: "center",
  gap: "var(--space-3)",
  height: 56,
  marginBottom: "var(--space-3)",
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
      <div style={caption}>Ngang</div>
      <div style={{ marginBottom: "var(--space-3)" }}>
        <Separator />
      </div>
      <div style={caption}>Dọc</div>
      <div style={verticalRow}>
        <span>Tồn kho</span>
        <Separator orientation="vertical" />
        <span>Tạm giữ</span>
        <Separator orientation="vertical" />
        <span>Có thể bán</span>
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
