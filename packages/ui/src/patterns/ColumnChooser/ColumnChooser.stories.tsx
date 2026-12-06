import { useState } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  ColumnChooser,
  type ColumnChooserColumn,
  type ColumnChooserLabels,
} from "./ColumnChooser";

const labels: ColumnChooserLabels = {
  title: "Ẩn/hiện cột",
  reset: "Đặt lại",
  search: "Tìm cột",
  pinnedHint: "Cột ghim không ẩn được",
};

const columns: ColumnChooserColumn[] = [
  { key: "sku", label: "Mã hàng", pinned: "left" },
  { key: "name", label: "Tên hàng" },
  { key: "price", label: "Giá bán" },
  { key: "stock", label: "Tồn kho" },
  { key: "status", label: "Trạng thái" },
  { key: "createdAt", label: "Ngày tạo" },
];

function InteractiveChooser() {
  const defaults = columns.slice(0, 4).map((column) => column.key);
  const [visible, setVisible] = useState(defaults);

  return (
    <div style={{ display: "grid", gap: "var(--space-3)" }}>
      <ColumnChooser
        columns={columns}
        visible={visible}
        onChange={setVisible}
        onReset={() => setVisible(defaults)}
        labels={labels}
      />
      <p
        style={{
          margin: 0,
          fontFamily: "var(--font)",
          fontSize: "var(--font-size-sm)",
          color: "var(--text-muted-strong)",
        }}
      >
        Đang hiện: {visible.join(", ")}
      </p>
    </div>
  );
}

const meta = {
  title: "Patterns/ColumnChooser",
  component: ColumnChooser,
  parameters: { layout: "fullscreen" },
  args: {
    columns,
    visible: ["sku", "name", "price", "stock"],
    onChange: () => {},
    onReset: () => {},
    labels,
  },
} satisfies Meta<typeof ColumnChooser>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <InteractiveChooser />,
};
