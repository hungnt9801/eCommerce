import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../Button/Button";
import { Drawer } from "./Drawer";

const meta = {
  title: "Primitives/Drawer",
  component: Drawer,
  parameters: { layout: "centered" },
  args: {
    side: "right",
    width: 400,
    dismissible: true,
    title: "Chi tiết lô nhập",
    description: "Thông tin lô và nhà cung cấp.",
    labels: { close: "Đóng" },
    trigger: <Button variant="primary">Mở ngăn kéo</Button>,
  },
  argTypes: {
    side: { control: "radio", options: ["right", "left"] },
    width: { control: { type: "number" } },
    dismissible: { control: "boolean" },
  },
} satisfies Meta<typeof Drawer>;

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

function Sample({ side = "right" }: { side?: "right" | "left" }) {
  return (
    <Drawer
      side={side}
      trigger={<Button variant="primary">Mở ngăn kéo</Button>}
      title="Chi tiết lô nhập"
      description="Thông tin lô và nhà cung cấp."
      labels={{ close: "Đóng" }}
      footer={
        <>
          <Button variant="secondary">Huỷ</Button>
          <Button variant="primary">Lưu</Button>
        </>
      }
    >
      <p style={{ margin: 0 }}>Kiểm tra số lượng và nhà cung cấp.</p>
    </Drawer>
  );
}

export const Default: Story = {
  render: (args) => (
    <Drawer
      {...args}
      footer={
        <>
          <Button variant="secondary">Huỷ</Button>
          <Button variant="primary">Lưu</Button>
        </>
      }
    >
      <p style={{ margin: 0 }}>Kiểm tra số lượng và nhà cung cấp.</p>
    </Drawer>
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
        <Sample side="left" />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Sample />
      </StateBlock>
    </div>
  ),
};
