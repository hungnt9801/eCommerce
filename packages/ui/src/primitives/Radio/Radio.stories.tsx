import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Radio, RadioGroup } from "./Radio";

const meta = {
  title: "Primitives/Radio",
  component: RadioGroup,
  parameters: { layout: "centered" },
  args: {
    "aria-label": "Kênh bán",
    defaultValue: "shop",
    children: (
      <>
        <Radio value="shop" aria-label="Cửa hàng" />
        <Radio value="web" aria-label="Website" />
        <Radio value="marketplace" aria-label="Sàn TMĐT" />
      </>
    ),
  },
} satisfies Meta<typeof RadioGroup>;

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

function Sample({ idPrefix }: { idPrefix: string }) {
  return (
    <>
      <div style={caption}>Chọn một</div>
      <RadioGroup
        aria-labelledby={`${idPrefix}-label`}
        defaultValue="shop"
        style={{ marginBottom: "var(--space-4)" }}
      >
        <span id={`${idPrefix}-label`}>Kênh bán</span>
        <Radio value="shop" aria-label="Cửa hàng" />
        <Radio value="web" aria-label="Website" />
        <Radio value="marketplace" aria-label="Sàn TMĐT" />
      </RadioGroup>
      <div style={caption}>Tắt / lỗi</div>
      <RadioGroup aria-label="Trạng thái" defaultValue="on">
        <Radio value="on" aria-label="Bật" disabled />
        <Radio value="off" aria-label="Tắt" />
        <Radio value="bad" aria-label="Không hợp lệ" invalid />
      </RadioGroup>
    </>
  );
}

export const Default: Story = {};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <Sample idPrefix="light" />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <Sample idPrefix="dark" />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Sample idPrefix="compact" />
      </StateBlock>
    </div>
  ),
};
