import { useState } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  DataTable,
  type DataTableColumn,
  type DataTableLabels,
  type DataTableSort,
} from "./DataTable";
import { int, money } from "../../lib/format";

interface Product {
  id: string;
  sku: string;
  name: string;
  qty: number;
  price: number;
  status: string;
}

const labels: DataTableLabels = {
  caption: "Danh sách sản phẩm",
  loading: "Đang tải…",
  empty: "Chưa có dữ liệu",
  emptyFiltered: "Không có kết quả khớp bộ lọc",
  error: "Có lỗi xảy ra",
  retry: "Thử lại",
  selectRow: (name) => `Chọn dòng ${name}`,
  selectAllPage: "Chọn tất cả trang",
  selectAllMatching: (total) => `Chọn tất cả ${total} kết quả`,
  clearSelection: "Bỏ chọn",
  sortAsc: (column) => `Sắp xếp tăng theo ${column}`,
  sortDesc: (column) => `Sắp xếp giảm theo ${column}`,
  sortNone: (column) => `Bỏ sắp xếp theo ${column}`,
  groupCount: (count) => `${count} dòng`,
  totalRow: "Tổng",
  clearFilters: "Xoá lọc",
};

const columns: DataTableColumn<Product>[] = [
  {
    key: "sku",
    header: "Mã hàng",
    cell: (row) => row.sku,
    sortable: true,
    pinned: "left",
    rowHeader: true,
    width: 140,
  },
  {
    key: "name",
    header: "Tên hàng",
    cell: (row) => row.name,
    sortable: true,
    width: 260,
  },
  {
    key: "qty",
    header: "Tồn kho",
    cell: (row) => int(row.qty),
    sortable: true,
    numeric: true,
    width: 120,
  },
  {
    key: "price",
    header: "Giá bán",
    cell: (row) => money(row.price),
    sortable: true,
    numeric: true,
    width: 140,
  },
  {
    key: "status",
    header: "Trạng thái",
    cell: (row) => row.status,
    pinned: "right",
    hideable: false,
    width: 140,
  },
];

const STATUSES = ["Đang bán", "Ngừng bán", "Hết hàng"];

function makeRows(count: number): Product[] {
  return Array.from({ length: count }, (_, index) => ({
    id: `sp-${index + 1}`,
    sku: `SP-${String(index + 1).padStart(4, "0")}`,
    name: `Sản phẩm mẫu ${index + 1}`,
    qty: ((index * 37) % 500) + 1,
    price: 50000 + ((index * 7919) % 900000),
    status: STATUSES[index % STATUSES.length],
  }));
}

const ROWS = makeRows(20);

function renderTable(
  props: Partial<Parameters<typeof DataTable<Product>>[0]> = {}
) {
  return (
    <DataTable<Product>
      rows={ROWS}
      columns={columns}
      rowKey={(row) => row.id}
      labels={labels}
      summary={{ qty: "sum", price: "sum" }}
      selectable
      selection={new Set<string>()}
      {...props}
    />
  );
}

const groupByStatus = (row: Product) => ({
  key: row.status,
  label: row.status,
});

const groupedProps = {
  mode: "grouped",
  groupBy: groupByStatus,
  groupOrder: [...STATUSES],
} satisfies Partial<Parameters<typeof DataTable<Product>>[0]>;

const meta = {
  title: "Patterns/DataTable",
  component: DataTable,
  parameters: { layout: "fullscreen" },
  args: {
    rows: ROWS,
    columns,
    rowKey: (row: Product) => row.id,
    labels,
  },
} satisfies Meta<typeof DataTable<Product>>;

export default meta;

type Story = StoryObj<typeof meta>;

function InteractiveTable() {
  const [sort, setSort] = useState<DataTableSort | null>(null);
  const [selection, setSelection] = useState<Set<string> | "allMatching">(
    new Set<string>()
  );
  return (
    <DataTable<Product>
      rows={ROWS}
      columns={columns}
      rowKey={(row) => row.id}
      labels={labels}
      sort={sort}
      onSortChange={setSort}
      selection={selection}
      onSelectionChange={setSelection}
      selectable
      summary={{ qty: "sum", price: "sum" }}
      stickyHeader
    />
  );
}

export const Default: Story = {
  name: "Default",
  render: () => <InteractiveTable />,
};

export const Grouped: Story = {
  name: "Grouped",
  render: () => renderTable(groupedProps),
};

export const Rows20: Story = {
  name: "20Rows",
  render: () => renderTable(),
};

export const Rows1000: Story = {
  name: "1000Rows",
  render: () => {
    const rows = makeRows(1000);
    return (
      <div style={{ height: "70vh", overflow: "hidden" }}>
        <DataTable<Product>
          rows={rows}
          columns={columns}
          rowKey={(row) => row.id}
          labels={labels}
          virtual
          stickyHeader
          summary={{ qty: "sum" }}
        />
      </div>
    );
  },
};

export const Loading: Story = {
  render: () => renderTable({ rows: [], loading: true }),
};

export const Empty: Story = {
  render: () => renderTable({ rows: [] }),
};

export const EmptyFiltered: Story = {
  name: "EmptyFiltered",
  render: () =>
    renderTable({
      rows: [],
      emptyVariant: "emptyFiltered",
      onClearFilters: () => {},
    }),
};

export const Error: Story = {
  name: "Error",
  render: () =>
    renderTable({
      rows: [],
      error: "eCommerce:Catalog:0001",
      onRetry: () => {},
    }),
};

export const Pinned: Story = {
  name: "Pinned",
  render: () => (
    <div style={{ width: 720 }}>
      {renderTable({ selectable: false, stickyHeader: true })}
    </div>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => renderTable({ density: "compact" }),
};

export const Selected: Story = {
  name: "Selected",
  render: () =>
    renderTable({
      selection: new Set(["sp-1", "sp-2"]),
      onSelectionChange: () => {},
    }),
};
