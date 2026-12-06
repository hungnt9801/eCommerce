import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { PageTabs, type PageTabsItem, type PageTabsLabels } from "./PageTabs";

const labels: PageTabsLabels = { nav: "Trạng thái đơn" };

const ITEMS: PageTabsItem[] = [
  { value: "all", label: "Tất cả", count: 158, href: "/orders" },
  { value: "new", label: "Đơn mới", count: 24, href: "/orders?status=new" },
  {
    value: "shipping",
    label: "Đang giao",
    count: 0,
    href: "/orders?status=shipping",
  },
  {
    value: "cancel",
    label: "Đã huỷ",
    href: "/orders?status=cancel",
  },
];

const meta = {
  title: "Patterns/PageTabs",
  component: PageTabs,
  parameters: { layout: "fullscreen" },
  args: { items: ITEMS, value: "new", labels },
} satisfies Meta<typeof PageTabs>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Badges: Story = {
  name: "Badges",
  render: () => <PageTabs items={ITEMS} value="new" labels={labels} />,
};
