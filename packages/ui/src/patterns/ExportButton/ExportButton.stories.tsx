import type { ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  ExportButton,
  type ExportButtonLabels,
} from "./ExportButton";

const labels: ExportButtonLabels = {
  export: "Xuất dữ liệu",
  exporting: "Đang xuất…",
  empty: "Không có dữ liệu để xuất",
  scopeHint: (count) => `Chỉ xuất ${count} dòng đang tải`,
  error: "Không xuất được tệp",
};

interface ProductRow {
  id: string;
  sku: string;
  name: string;
  price: number;
  qty: number;
  created: string;
}

const rows: ProductRow[] = [
  { id: "p1", sku: "SP-001", name: "Áo sơ mi trắng", price: 249000, qty: 1.25, created: "2026-11-01" },
  { id: "p2", sku: "SP-002", name: 'Quần jean "slim"', price: 459000, qty: 2, created: "2026-11-02" },
  { id: "p3", sku: "SP-003", name: "Giày da", price: 890000, qty: 0.5, created: "2026-11-04" },
];

const columns = [
  { key: "sku", label: "Mã hàng", csvValue: (row: ProductRow) => row.sku },
  { key: "name", label: "Tên hàng", csvValue: (row: ProductRow) => row.name },
  { key: "price", label: "Giá bán", csvValue: (row: ProductRow) => String(row.price) },
  { key: "qty", label: "Số lượng", csvValue: (row: ProductRow) => row.qty.toFixed(3) },
  { key: "created", label: "Ngày tạo", csvValue: () => "01/11/2026" },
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

function ExportSample() {
  return (
    <ExportButton<ProductRow>
      columns={columns}
      rows={rows}
      total={1284}
      screenSlug="product-item"
      labels={labels}
      onExport={() => {}}
    />
  );
}

const meta = {
  title: "Patterns/ExportButton",
  component: ExportButton as typeof ExportButton<ProductRow>,
  parameters: { layout: "fullscreen" },
  args: {
    columns,
    rows,
    screenSlug: "product-item",
    labels,
  },
} satisfies Meta<typeof ExportButton<ProductRow>>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <ExportSample />,
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <ExportSample />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <ExportSample />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <ExportSample />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <ExportSample />
      </Section>
    </>
  ),
};
