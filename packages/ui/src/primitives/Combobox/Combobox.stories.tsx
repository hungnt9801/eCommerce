import { useState, type CSSProperties, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Combobox, type ComboboxItem, type ComboboxProps } from "./Combobox";

const items: ComboboxItem[] = [
  { value: "tao", label: "Táo — 001" },
  { value: "cam", label: "Cam — 002" },
  { value: "xoai", label: "Xoài — 003" },
  { value: "nho", label: "Nho — 004" },
];

const labels = {
  empty: "Không tìm thấy sản phẩm",
  clear: "Xoá",
  loading: "Đang tải…",
  error: "Không tải được danh sách",
};

const meta = {
  title: "Primitives/Combobox",
  component: Combobox,
  parameters: { layout: "centered" },
  args: {
    items,
    labels,
    placeholder: "Chọn sản phẩm",
    ariaLabel: "Chọn sản phẩm",
    multiple: false,
    loading: false,
    error: false,
    disabled: false,
  },
  argTypes: {
    multiple: { control: "boolean" },
    loading: { control: "boolean" },
    error: { control: "boolean" },
    disabled: { control: "boolean" },
  },
} satisfies Meta<typeof Combobox>;

export default meta;

type Story = StoryObj<typeof meta>;

function Demo(props: ComboboxProps) {
  const [value, setValue] = useState<string | string[] | null>(
    props.multiple ? [] : null
  );
  return (
    <div style={{ width: 320 }}>
      <Combobox {...props} value={value} onValueChange={setValue} />
    </div>
  );
}

export const Default: Story = {
  render: (args) => <Demo {...args} />,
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
  render: (args) => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <Demo {...args} />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <Demo {...args} multiple />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Demo {...args} />
      </StateBlock>
    </div>
  ),
};
