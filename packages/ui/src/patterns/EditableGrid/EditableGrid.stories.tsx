import { useRef, useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  EditableGrid,
  type EditableGridColumn,
  type EditableGridLabels,
} from "./EditableGrid";
import { money } from "../../lib/format";

interface Line {
  id: string;
  name: string;
  qty: string;
  price: string;
  discount: string;
  [key: string]: string;
}

const labels: EditableGridLabels = {
  caption: "Chi tiết hàng hoá",
  rowNumber: "STT",
  actions: "Thao tác",
  addRow: "Thêm dòng",
  deleteRow: (rowNumber) => `Xoá dòng ${rowNumber}`,
  cell: (columnLabel, rowLabel) => `${columnLabel}, dòng ${rowLabel}`,
  cellInvalid: "Giá trị không hợp lệ",
  totalRow: "Tổng",
  minRowsHint: (minRows) => `Phải còn ít nhất ${minRows} dòng`,
  loading: "Đang tải…",
  error: "Có lỗi xảy ra",
  retry: "Thử lại",
};

const columns: EditableGridColumn<Line>[] = [
  { key: "name", header: "Sản phẩm", type: "text", width: 260 },
  { key: "qty", header: "Số lượng", type: "quantity", width: 120 },
  { key: "price", header: "Đơn giá", type: "money", width: 150 },
  { key: "discount", header: "Chiết khấu", type: "number", width: 120 },
];

const invalidColumns: EditableGridColumn<Line>[] = columns.map((column) =>
  column.key === "qty"
    ? {
        ...column,
        invalid: (value: string) =>
          value.trim() === "" || value.trim() === "0",
      }
    : column
);

const ROWS: Line[] = [
  { id: "line-1", name: "Áo thun cotton", qty: "2", price: "149000", discount: "0" },
  { id: "line-2", name: "Quần jean", qty: "1", price: "399000", discount: "5" },
  { id: "line-3", name: "Giày thể thao", qty: "3", price: "640000", discount: "0" },
];

const INVALID_ROWS: Line[] = [
  ROWS[0],
  { ...ROWS[1], qty: "0" },
  ROWS[2],
];

function priceTotal(rows: Line[]): string {
  const total = rows.reduce(
    (sum, row) => sum + Number(row.price.replace(",", ".")),
    0
  );
  return money(total);
}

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

function InteractiveGrid({
  readOnly = false,
  invalid = false,
}: {
  readOnly?: boolean;
  invalid?: boolean;
}) {
  const [rows, setRows] = useState<Line[]>(invalid ? INVALID_ROWS : ROWS);
  const nextId = useRef(ROWS.length + 1);

  return (
    <EditableGrid<Line>
      rows={rows}
      columns={invalid ? invalidColumns : columns}
      labels={labels}
      lineKey={(row) => row.id}
      rowLabel={(row) => row.name}
      readOnly={readOnly}
      totals={{ price: priceTotal(rows) }}
      onChange={(rowKey, columnKey, rawValue) => {
        setRows((previous) =>
          previous.map((row) =>
            row.id === rowKey ? { ...row, [columnKey]: rawValue } : row
          )
        );
      }}
      onAddRow={() => {
        const id = `line-${nextId.current}`;
        nextId.current += 1;
        setRows((previous) => [
          ...previous,
          { id, name: "", qty: "1", price: "0", discount: "0" },
        ]);
      }}
      onDeleteRow={(rowKey) => {
        setRows((previous) => previous.filter((row) => row.id !== rowKey));
      }}
    />
  );
}

function StaticGrid() {
  return (
    <EditableGrid<Line>
      rows={ROWS}
      columns={columns}
      labels={labels}
      lineKey={(row) => row.id}
      rowLabel={(row) => row.name}
      totals={{ price: priceTotal(ROWS) }}
      onChange={() => {}}
      onAddRow={() => {}}
      onDeleteRow={() => {}}
    />
  );
}

const meta = {
  title: "Patterns/EditableGrid",
  component: EditableGrid,
  parameters: { layout: "fullscreen" },
  args: {
    rows: ROWS,
    columns,
    labels,
    lineKey: (row: Line) => row.id,
  },
} satisfies Meta<typeof EditableGrid<Line>>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <InteractiveGrid />,
};

export const ReadOnly: Story = {
  name: "ReadOnly",
  render: () => <InteractiveGrid readOnly />,
};

export const Invalid: Story = {
  name: "Invalid",
  render: () => <InteractiveGrid invalid />,
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <StaticGrid />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <StaticGrid />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <StaticGrid />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <StaticGrid />
      </Section>
    </>
  ),
};
