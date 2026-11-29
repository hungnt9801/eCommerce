import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../Button/Button";
import { Dialog } from "./Dialog";

const meta = {
  title: "Primitives/Dialog",
  component: Dialog,
  parameters: { layout: "centered" },
  args: {
    size: "md",
    dismissible: true,
    title: "Xác nhận duyệt lô",
    description: "Lô nhập sẽ được duyệt và không thể hoàn tác.",
    labels: { close: "Đóng" },
    trigger: <Button variant="primary">Mở hộp thoại</Button>,
  },
  argTypes: {
    size: { control: "radio", options: ["sm", "md", "lg"] },
    dismissible: { control: "boolean" },
  },
} satisfies Meta<typeof Dialog>;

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

function Sample({ dismissible = true }: { dismissible?: boolean }) {
  return (
    <Dialog
      dismissible={dismissible}
      trigger={<Button variant="primary">Mở hộp thoại</Button>}
      title="Xác nhận duyệt lô"
      description="Lô nhập sẽ được duyệt và không thể hoàn tác."
      labels={{ close: "Đóng" }}
      footer={
        <>
          <Button variant="secondary">Huỷ</Button>
          <Button variant="primary">Duyệt lô</Button>
        </>
      }
    >
      <p style={{ margin: 0 }}>
        Kiểm tra số lượng và nhà cung cấp trước khi duyệt.
      </p>
    </Dialog>
  );
}

export const Default: Story = {
  render: (args) => (
    <Dialog
      {...args}
      footer={
        <>
          <Button variant="secondary">Huỷ</Button>
          <Button variant="primary">Duyệt lô</Button>
        </>
      }
    >
      <p style={{ margin: 0 }}>
        Kiểm tra số lượng và nhà cung cấp trước khi duyệt.
      </p>
    </Dialog>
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
        <Sample dismissible={false} />
      </StateBlock>
    </div>
  ),
};
