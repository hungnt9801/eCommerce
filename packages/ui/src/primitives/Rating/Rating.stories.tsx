import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Rating, type RatingLabels } from "./Rating";

const labels: RatingLabels = {
  value: (n) => `${n} trên 5 sao`,
};

const meta = {
  title: "Primitives/Rating",
  component: Rating,
  parameters: { layout: "centered" },
  args: {
    value: 3,
    labels,
    size: "md",
    onValueChange: () => {},
  },
} satisfies Meta<typeof Rating>;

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
  marginBottom: "var(--space-2)",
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
      <div style={caption}>Chọn — 20px</div>
      <Rating value={3} onValueChange={() => {}} labels={labels} />
      <div style={{ ...caption, marginTop: "var(--space-4)" }}>Chỉ đọc — 3,5 sao</div>
      <Rating value={3.5} readOnly labels={labels} />
      <div style={{ ...caption, marginTop: "var(--space-4)" }}>Chỉ đọc — 0 sao, cỡ 16px</div>
      <Rating value={0} readOnly size="sm" labels={labels} />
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
