import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../Button/Button";
import { Popover } from "./Popover";

const meta = {
  title: "Primitives/Popover",
  component: Popover,
  parameters: { layout: "centered" },
  args: {
    trigger: <Button variant="secondary">Mở bộ lọc</Button>,
    children: (
      <div style={{ display: "flex", flexDirection: "column", gap: "var(--space-2)" }}>
        <strong style={{ color: "var(--text)" }}>Bộ lọc nhanh</strong>
        <span style={{ color: "var(--text-muted-strong)", fontSize: "var(--font-size-sm)" }}>
          Nội dung tuỳ ý do bên gọi truyền vào.
        </span>
      </div>
    ),
    side: "bottom",
    align: "start",
    modal: false,
    "aria-label": "Bộ lọc nhanh",
  },
  argTypes: {
    side: { control: "select", options: ["top", "right", "bottom", "left"] },
    align: { control: "select", options: ["start", "center", "end"] },
    modal: { control: "boolean" },
  },
} satisfies Meta<typeof Popover>;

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

function Sample({ modal = false }: { modal?: boolean }) {
  return (
    <Popover
      modal={modal}
      aria-label="Bộ lọc nhanh"
      trigger={<Button variant="secondary">Mở bộ lọc</Button>}
    >
      <div style={{ display: "flex", flexDirection: "column", gap: "var(--space-2)" }}>
        <strong style={{ color: "var(--text)" }}>Bộ lọc nhanh</strong>
        <span style={{ color: "var(--text-muted-strong)", fontSize: "var(--font-size-sm)" }}>
          Nội dung tuỳ ý do bên gọi truyền vào.
        </span>
      </div>
    </Popover>
  );
}

export const Default: Story = {
  render: (args) => <Popover {...args} />,
};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <Sample />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <Sample modal />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Sample />
      </StateBlock>
    </div>
  ),
};
