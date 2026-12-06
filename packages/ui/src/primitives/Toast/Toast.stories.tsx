import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../Button/Button";
import { ToastProvider, useToast, type ToastLabels } from "./Toast";

const meta = {
  title: "Primitives/Toast",
  component: ToastProvider,
  parameters: { layout: "centered" },
  args: {
    position: "bottom-right",
    maxVisible: 3,
    labels: { close: "Đóng", loading: "Đang xử lý…" } satisfies ToastLabels,
  },
  argTypes: {
    position: {
      control: "radio",
      options: [
        "top-left",
        "top-center",
        "top-right",
        "bottom-left",
        "bottom-center",
        "bottom-right",
      ],
    },
    maxVisible: { control: { type: "number", min: 1, max: 5 } },
  },
} satisfies Meta<typeof ToastProvider>;

export default meta;

type Story = StoryObj<typeof meta>;

function Buttons() {
  const { show } = useToast();
  return (
    <div style={{ display: "flex", gap: "var(--space-2)", flexWrap: "wrap" }}>
      <Button variant="primary" onClick={() => show("success", "Đã lưu phiếu")}>
        Success
      </Button>
      <Button variant="danger" onClick={() => show("error", "Không lưu được phiếu")}>
        Error
      </Button>
      <Button variant="secondary" onClick={() => show("info", "Đã đồng bộ 12 đơn")}>
        Info
      </Button>
      <Button variant="outline" onClick={() => show("warning", "Sắp hết tồn kho")}>
        Warning
      </Button>
      <Button variant="secondary" onClick={() => show("loading", "Đang xử lý…")}>
        Loading
      </Button>
    </div>
  );
}

export const Default: Story = {
  render: (args) => (
    <ToastProvider {...args}>
      <Buttons />
    </ToastProvider>
  ),
};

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

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <ToastProvider labels={{ close: "Đóng" }}>
          <Buttons />
        </ToastProvider>
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <ToastProvider labels={{ close: "Đóng" }}>
          <Buttons />
        </ToastProvider>
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <ToastProvider labels={{ close: "Đóng" }}>
          <Buttons />
        </ToastProvider>
      </StateBlock>
    </div>
  ),
};
