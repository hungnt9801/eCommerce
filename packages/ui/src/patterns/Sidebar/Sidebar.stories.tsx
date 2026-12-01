import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { userEvent, within } from "storybook/test";

import {
  Sidebar,
  type SidebarGroup,
  type SidebarLabels,
} from "./Sidebar";

const labels: SidebarLabels = {
  expand: "Mở rộng menu",
  collapse: "Thu gọn menu",
  nav: "Điều hướng chính",
  empty: "Chưa có mục điều hướng",
};

function BoxIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M3 6.5 10 3l7 3.5v7L10 17l-7-3.5v-7Z"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinejoin="round"
      />
      <path d="M3 6.5 10 10l7-3.5M10 10v7" stroke="currentColor" strokeWidth="1.5" />
    </svg>
  );
}

function CartIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M2 3h2l2.5 9h8L17 6H5"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <circle cx="8" cy="16" r="1.2" fill="currentColor" />
      <circle cx="14" cy="16" r="1.2" fill="currentColor" />
    </svg>
  );
}

function ChartIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M3 17h14M6 17V9M10 17V4M14 17v-6"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
    </svg>
  );
}

const GROUPS: SidebarGroup[] = [
  {
    id: "sales",
    label: "Bán hàng",
    items: [
      {
        id: "overview",
        label: "Tổng quan",
        href: "/demo/dashboard",
        icon: <ChartIcon />,
        active: true,
      },
      {
        id: "orders",
        label: "Đơn hàng",
        href: "/demo/orders",
        icon: <CartIcon />,
      },
      {
        id: "returns",
        label: "Trả hàng",
        href: "/demo/returns",
        disabled: true,
        note: "Sắp có",
      },
    ],
  },
  {
    id: "inventory",
    label: "Kho hàng",
    items: [
      {
        id: "bills",
        label: "Phiếu nhập kho",
        href: "/demo/inventory/bill",
        icon: <BoxIcon />,
      },
      {
        id: "stock",
        label: "Tồn kho",
        href: "/demo/product/inventory",
        icon: <BoxIcon />,
      },
    ],
  },
  {
    id: "reports",
    label: "Báo cáo",
    items: [
      {
        id: "inventory-report",
        label: "Báo cáo kho",
        href: "/demo/report/inventory",
        icon: <ChartIcon />,
      },
    ],
  },
];

const ACTIVE_GROUPS: SidebarGroup[] = GROUPS.map((group) => ({
  ...group,
  items: group.items.map((item) => ({ ...item, active: item.id === "bills" })),
}));

const frame: CSSProperties = {
  display: "flex",
  minHeight: "560px",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

function Frame({
  theme,
  density,
  children,
}: {
  theme?: "light" | "dark";
  density?: "comfortable" | "compact";
  children: ReactNode;
}) {
  return (
    <div data-theme={theme} data-density={density} style={frame}>
      {children}
    </div>
  );
}

const meta = {
  title: "Patterns/Sidebar",
  component: Sidebar,
  parameters: { layout: "fullscreen" },
  args: { groups: GROUPS, labels },
} satisfies Meta<typeof Sidebar>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Expanded: Story = {
  name: "Mở (256px)",
  render: () => (
    <Frame>
      <Sidebar groups={GROUPS} labels={labels} />
    </Frame>
  ),
};

export const Collapsed: Story = {
  name: "Thu gọn (64px)",
  render: () => (
    <Frame>
      <Sidebar groups={GROUPS} defaultCollapsed labels={labels} />
    </Frame>
  ),
};

export const ActiveItem: Story = {
  name: "Mục đang chọn",
  render: () => (
    <Frame>
      <Sidebar groups={ACTIVE_GROUPS} labels={labels} />
    </Frame>
  ),
};

export const GroupCollapsed: Story = {
  name: "Gấp một nhóm",
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await userEvent.click(canvas.getByRole("button", { name: /Kho hàng/ }));
  },
  render: () => (
    <Frame>
      <Sidebar groups={GROUPS} labels={labels} />
    </Frame>
  ),
};

export const Dark: Story = {
  name: "Tối",
  render: () => (
    <Frame theme="dark">
      <Sidebar groups={GROUPS} labels={labels} />
    </Frame>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => (
    <Frame density="compact">
      <Sidebar groups={GROUPS} labels={labels} />
    </Frame>
  ),
};
