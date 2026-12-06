import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../Button/Button";
import { AlertDialog } from "./AlertDialog";

const meta = {
  title: "Primitives/AlertDialog",
  component: AlertDialog,
  parameters: { layout: "centered" },
  args: {
    tone: "danger",
    title: "Huỷ hoá đơn",
    description: "Thao tác không hoàn tác được. Hoá đơn sẽ bị huỷ vĩnh viễn.",
    labels: { confirm: "Huỷ hoá đơn", cancel: "Không" },
    trigger: <Button variant="danger">Huỷ hoá đơn</Button>,
    onConfirm: () => {},
  },
  argTypes: {
    tone: { control: "radio", options: ["danger", "default"] },
  },
} satisfies Meta<typeof AlertDialog>;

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

function Sample({ tone = "danger" }: { tone?: "danger" | "default" }) {
  return (
    <AlertDialog
      tone={tone}
      trigger={<Button variant="danger">Huỷ hoá đơn</Button>}
      title="Huỷ hoá đơn"
      description="Thao tác không hoàn tác được. Hoá đơn sẽ bị huỷ vĩnh viễn."
      labels={{ confirm: "Huỷ hoá đơn", cancel: "Không" }}
      onConfirm={() => {}}
    />
  );
}

export const Default: Story = {
  render: (args) => <AlertDialog {...args} />,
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
        <Sample tone="default" />
      </StateBlock>
    </div>
  ),
};
