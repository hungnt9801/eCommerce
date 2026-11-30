import type { ReactNode } from "react";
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

function Section({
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
        color: "var(--text)",
        padding: "var(--space-6)",
        marginBottom: "var(--space-4)",
      }}
    >
      <div
        style={{
          fontFamily: "var(--font)",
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

const meta = {
  title: "Patterns/PageTabs",
  component: PageTabs,
  parameters: { layout: "fullscreen" },
  args: { items: ITEMS, value: "new", labels },
} satisfies Meta<typeof PageTabs>;

export default meta;

type Story = StoryObj<typeof meta>;

export const MacDinh: Story = {
  name: "Mặc định (sáng)",
  render: () => <PageTabs items={ITEMS} value="new" labels={labels} />,
};

export const Toi: Story = {
  name: "Tối",
  globals: { theme: "Tối" },
  render: () => (
    <Section title="Theme tối" theme="dark">
      <PageTabs items={ITEMS} value="new" labels={labels} />
    </Section>
  ),
};

export const Compact: Story = {
  name: "Compact",
  globals: { density: "compact" },
  render: () => (
    <Section title="Mật độ compact" density="compact">
      <PageTabs items={ITEMS} value="shipping" labels={labels} />
    </Section>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <PageTabs items={ITEMS} value="new" labels={labels} />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <PageTabs items={ITEMS} value="new" labels={labels} />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <PageTabs items={ITEMS} value="shipping" labels={labels} />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <PageTabs items={ITEMS} value="shipping" labels={labels} />
      </Section>
    </>
  ),
};

export const ZeroCount: Story = {
  name: "Badge đếm bằng 0",
  render: () => <PageTabs items={ITEMS} value="all" labels={labels} />,
};

export const DisabledItem: Story = {
  name: "Mục khoá",
  render: () => (
    <PageTabs
      items={[
        ...ITEMS.slice(0, 2),
        { ...ITEMS[2], disabled: true },
        ITEMS[3],
      ]}
      value="all"
      labels={labels}
    />
  ),
};

export const CustomRenderLink: Story = {
  name: "renderLink tuỳ biến",
  render: () => (
    <PageTabs
      items={ITEMS}
      value="new"
      labels={labels}
      renderLink={(item, props) => (
        <a {...props} data-router-link={item.value}>
          {props.children}
        </a>
      )}
    />
  ),
};
