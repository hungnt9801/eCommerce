import { useState, type CSSProperties, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { DatePicker, type DatePickerProps, type DatePickerValue } from "./DatePicker";

const labels = {
  ariaLabel: "Chọn ngày",
  prevMonth: "Tháng trước",
  nextMonth: "Tháng sau",
};

const meta = {
  title: "Primitives/DatePicker",
  component: DatePicker,
  parameters: { layout: "centered" },
  args: {
    mode: "single",
    locale: "vi",
    placeholder: "Chọn ngày",
    labels,
  },
  argTypes: {
    mode: { control: "radio", options: ["single", "range"] },
    locale: { control: "radio", options: ["vi", "en"] },
  },
} satisfies Meta<typeof DatePicker>;

export default meta;

type Story = StoryObj<typeof meta>;

function Demo(props: DatePickerProps) {
  const [value, setValue] = useState<DatePickerValue>(null);
  return (
    <div style={{ width: 280 }}>
      <DatePicker {...props} value={value} onChange={setValue} />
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
        <Demo
          {...args}
          mode="range"
          placeholder="Chọn khoảng"
          labels={{ ...labels, ariaLabel: "Chọn khoảng" }}
        />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Demo {...args} />
      </StateBlock>
    </div>
  ),
};
