import { useState, type CSSProperties, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../Button/Button";
import { DropdownMenu, type MenuItem } from "./DropdownMenu";

const items: MenuItem[] = [
  { type: "label", label: "Thao tác" },
  { type: "item", label: "Xem chi tiết" },
  { type: "item", label: "In hoá đơn" },
  { type: "separator" },
  { type: "checkbox", label: "Đánh dấu đã xử lý", checked: false },
  { type: "item", label: "Huỷ đơn", destructive: true },
];

// a11y note (A-08, P2): the menu follows the Radix modal menu model required by
// BR-09 — content outside the open menu gets `aria-hidden` and the focus trap
// keeps focus inside. A static axe scan still sees those outside focusables as
// `aria-hidden-focus`; that is expected for this pattern, not a missing trap.
// Do not set `modal={false}` here (it would drop the trap).

const meta = {
  title: "Primitives/DropdownMenu",
  component: DropdownMenu,
  parameters: { layout: "centered" },
  args: {
    items,
    trigger: <Button variant="secondary">Thao tác ▾</Button>,
    closeOnSelect: true,
  },
  argTypes: {
    closeOnSelect: { control: "boolean" },
  },
} satisfies Meta<typeof DropdownMenu>;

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

function Sample({ closeOnSelect = true }: { closeOnSelect?: boolean }) {
  return (
    <DropdownMenu
      items={items}
      closeOnSelect={closeOnSelect}
      trigger={<Button variant="secondary">Thao tác ▾</Button>}
    />
  );
}

export const Default: Story = {
  render: (args) => <DropdownMenu {...args} />,
};

/** Single-choice group — `role="menuitemradio"` with `aria-checked`. */
function RadioSample() {
  const [density, setDensity] = useState("comfortable");
  const radioItems: MenuItem[] = [
    {
      type: "radio-group",
      label: "Mật độ",
      value: density,
      onValueChange: setDensity,
      items: [
        { value: "comfortable", label: "Comfortable" },
        { value: "compact", label: "Compact" },
      ],
    },
  ];

  return (
    <DropdownMenu
      items={radioItems}
      trigger={<Button variant="secondary">Tuỳ chọn ▾</Button>}
    />
  );
}

export const WithRadioGroup: Story = {
  name: "RadioGroup",
  render: () => <RadioSample />,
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
        <Sample />
      </StateBlock>
    </div>
  ),
};
