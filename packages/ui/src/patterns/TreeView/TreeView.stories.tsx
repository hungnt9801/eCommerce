import { useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { TreeView, type TreeNode, type TreeViewLabels } from "./TreeView";

const labels: TreeViewLabels = {
  expand: (name) => `Mở rộng ${name}`,
  collapse: (name) => `Thu gọn ${name}`,
  loading: "Đang tải…",
  empty: "Chưa có danh mục",
  error: "Có lỗi xảy ra",
  retry: "Thử lại",
};

const nodes: TreeNode[] = [
  {
    id: "drink",
    label: "Đồ uống",
    children: [
      {
        id: "coffee",
        label: "Cà phê",
        children: [
          { id: "coffee-machine", label: "Cà phê pha máy" },
          { id: "coffee-filter", label: "Cà phê phin" },
        ],
      },
      {
        id: "tea",
        label: "Trà",
        children: [
          { id: "tea-green", label: "Trà xanh" },
          { id: "tea-black", label: "Trà đen" },
        ],
      },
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

function TreeSample({
  selectionMode = "single",
  checkable = false,
}: {
  selectionMode?: "none" | "single" | "multiple";
  checkable?: boolean;
}) {
  const [selected, setSelected] = useState<string[]>(["coffee"]);
  return (
    <div
      style={{
        maxWidth: 360,
        background: "var(--surface)",
        padding: "var(--space-3)",
        borderRadius: "var(--radius)",
        border: "1px solid var(--border)",
      }}
    >
      <TreeView
        nodes={nodes}
        selectionMode={selectionMode}
        checkable={checkable}
        selected={selected}
        onSelectionChange={setSelected}
        ariaLabel="Danh mục sản phẩm"
        labels={labels}
      />
    </div>
  );
}

const meta = {
  title: "Patterns/TreeView",
  component: TreeView,
  parameters: { layout: "fullscreen" },
  args: { nodes, labels, ariaLabel: "Danh mục sản phẩm" },
} satisfies Meta<typeof TreeView>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <TreeSample />,
};

export const MultiSelect: Story = {
  name: "MultiSelect",
  render: () => (
    <TreeSample selectionMode="multiple" checkable />
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <TreeSample selectionMode="multiple" checkable />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <TreeSample selectionMode="multiple" checkable />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <TreeSample selectionMode="multiple" checkable />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <TreeSample selectionMode="multiple" checkable />
      </Section>
    </>
  ),
};
