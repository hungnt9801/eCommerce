import { useState, type ReactNode } from "react";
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

const wideColumns: ColumnChooserColumn[] = [
  { key: "sku", label: "Mã hàng", pinned: "left" },
  { key: "name", label: "Tên hàng" },
  { key: "barcode", label: "Mã vạch" },
  { key: "category", label: "Nhóm hàng" },
  { key: "price", label: "Giá bán" },
  { key: "cost", label: "Giá vốn" },
  { key: "stock", label: "Tồn kho" },
  { key: "unit", label: "Đơn vị tính" },
  { key: "status", label: "Trạng thái" },
  { key: "supplier", label: "Nhà cung cấp" },
  { key: "updatedAt", label: "Cập nhật" },
  { key: "createdAt", label: "Ngày tạo" },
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

function InteractiveChooser({
  source = columns,
}: {
  source?: ColumnChooserColumn[];
}) {
  const defaults = source.slice(0, 4).map((column) => column.key);
  const [visible, setVisible] = useState(defaults);

  return (
    <div style={{ display: "grid", gap: "var(--space-3)" }}>
      <ColumnChooser
        columns={source}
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

export const MacDinh: Story = {
  name: "Mặc định (sáng)",
  render: () => (
    <Section title="Ẩn/hiện cột">
      <InteractiveChooser />
    </Section>
  ),
};

export const Toi: Story = {
  name: "Tối",
  globals: { theme: "Tối" },
  render: () => (
    <Section title="Theme tối" theme="dark">
      <InteractiveChooser />
    </Section>
  ),
};

export const Compact: Story = {
  name: "Compact",
  globals: { density: "compact" },
  render: () => (
    <Section title="Mật độ compact" density="compact">
      <InteractiveChooser />
    </Section>
  ),
};

export const Searchable: Story = {
  name: "Searchable (> 10 cột)",
  render: () => (
    <Section title="Ô tìm xuất hiện khi có hơn 10 cột">
      <InteractiveChooser source={wideColumns} />
    </Section>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <div style={{ padding: "var(--space-4)" }}>
      <Section title="6 cột (không ô tìm)">
        <InteractiveChooser />
      </Section>
      <Section title="12 cột (có ô tìm)">
        <InteractiveChooser source={wideColumns} />
      </Section>
    </div>
  ),
};
