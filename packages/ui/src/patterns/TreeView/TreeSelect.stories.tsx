import { useState } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { TreeSelect, type TreeSelectLabels } from "./TreeSelect";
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
