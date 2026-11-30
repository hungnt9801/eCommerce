import { useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  TreeSelect,
  type TreeSelectLabels,
} from "./TreeSelect";
import type { TreeNode } from "./TreeView";

const labels: TreeSelectLabels = {
  expand: (name) => `Mở rộng ${name}`,
  collapse: (name) => `Thu gọn ${name}`,
  loading: "Đang tải…",
  empty: "Chưa có danh mục",
  error: "Có lỗi xảy ra",
  retry: "Thử lại",
  placeholder: "Chọn danh mục",
  summary: (count) => `${count} mục đã chọn`,
  clear: "Xoá",
  confirm: "Xong",
  search: "Tìm danh mục",
};

const nodes: TreeNode[] = [
  {
    id: "drink",
    label: "Đồ uống",
    children: [
      { id: "coffee", label: "Cà phê" },
      { id: "tea", label: "Trà" },
    ],
  },
  {
    id: "cake",
    label: "Bánh ngọt",
    children: [
      { id: "bread", label: "Bánh mì" },
      { id: "cream", label: "Bánh kem" },
    ],
  },
  { id: "dry", label: "Thực phẩm khô" },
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

function TreeSelectSample() {
  const [value, setValue] = useState<string[]>(["coffee", "tea"]);
  return (
    <TreeSelect
      nodes={nodes}
      value={value}
      onChange={setValue}
      searchable
      selectionMode="multiple"
      ariaLabel="Danh mục sản phẩm"
      labels={labels}
    />
  );
}

const meta = {
  title: "Patterns/TreeSelect",
  component: TreeSelect,
  parameters: { layout: "fullscreen" },
  args: {
    nodes,
    value: [],
    onChange: () => {},
    labels,
    ariaLabel: "Danh mục sản phẩm",
  },
} satisfies Meta<typeof TreeSelect>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <TreeSelectSample />,
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <TreeSelectSample />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <TreeSelectSample />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <TreeSelectSample />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <TreeSelectSample />
      </Section>
    </>
  ),
};
