import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { userEvent, within } from "storybook/test";

import { BusinessSwitcher } from "./BusinessSwitcher";

const labels = { label: "Doanh nghiệp", aria: "Chọn doanh nghiệp" };

const businesses = [
  { id: "a", name: "Cửa hàng A" },
  { id: "b", name: "Cửa hàng B" },
];

const strip: CSSProperties = {
  display: "flex",
  alignItems: "center",
  gap: "var(--space-3)",
  padding: "var(--space-2) var(--space-4)",
  background: "var(--surface-topbar)",
  color: "var(--topbar-text)",
  fontFamily: "var(--font)",
};

function OnTopbar({ theme, density, children }: { theme?: "light" | "dark"; density?: "comfortable" | "compact"; children: ReactNode }) {
  return (
    <div data-theme={theme} data-density={density} style={strip}>
      {children}
    </div>
  );
}

const meta = {
  title: "Patterns/BusinessSwitcher",
  component: BusinessSwitcher,
  parameters: { layout: "fullscreen" },
  args: {
    businesses,
    currentId: "a",
    onSwitch: () => {},
    labels,
  },
} satisfies Meta<typeof BusinessSwitcher>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Một doanh nghiệp (nhãn tĩnh)",
  render: () => (
    <OnTopbar>
      <BusinessSwitcher
        businesses={businesses.slice(0, 1)}
        currentId="a"
        onSwitch={() => {}}
        labels={labels}
      />
    </OnTopbar>
  ),
};

export const Multi: Story = {
  name: "Nhiều doanh nghiệp (menu mở)",
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button"));
  },
  render: () => (
    <OnTopbar>
      <BusinessSwitcher
        businesses={businesses}
        currentId="a"
        onSwitch={() => {}}
        labels={labels}
      />
    </OnTopbar>
  ),
};

export const Dark: Story = {
  name: "Tối",
  render: () => (
    <OnTopbar theme="dark">
      <BusinessSwitcher
        businesses={businesses}
        currentId="a"
        onSwitch={() => {}}
        labels={labels}
      />
    </OnTopbar>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => (
    <OnTopbar density="compact">
      <BusinessSwitcher
        businesses={businesses}
        currentId="a"
        onSwitch={() => {}}
        labels={labels}
      />
    </OnTopbar>
  ),
};
