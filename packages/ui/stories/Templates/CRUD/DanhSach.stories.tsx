import { useState } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  BulkActionBar,
  Button,
  ColumnChooser,
  DataTable,
  ExportButton,
  FilterBar,
  Input,
  PageHeader,
  PageTabs,
  Pagination,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  int,
  money,
  type BulkAction,
  type BulkActionBarLabels,
  type ColumnChooserColumn,
  type ColumnChooserLabels,
  type DataTableColumn,
  type DataTableLabels,
  type DataTableSelection,
  type ExportButtonColumn,
  type ExportButtonLabels,
  type FilterBarLabels,
  type PageHeaderLabels,
  type PageTabsItem,
  type PageTabsLabels,
  type PaginationLabels,
} from "../../../src/index";

/**
 * **Template `Templates/CRUD/DanhSach`** (BR-23, §6.13). Một story ghép pattern
 * đúng thứ tự Nhanh: `PageHeader` → `PageTabs` → `FilterBar` → toolbar phải
 * (`1–20 / N` · `Pagination` · `ColumnChooser`) → `BulkActionBar` (khi chọn) →
 * `DataTable` (dòng tổng) → `Pagination` đáy. Dữ liệu sinh tất định trong story,
 * **không** gọi API. Theme sáng/tối/compact đổi qua toolbar Storybook.
 */

interface Product {
  id: string;
  sku: string;
  name: string;
  qty: number;
  price: number;
  status: string;
}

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

const DEFAULT_COLUMN_KEYS = columns.map((column) => column.key);

const chooserColumns: ColumnChooserColumn[] = columns.map((column) => ({
  key: column.key,
  label: typeof column.header === "string" ? column.header : column.key,
  pinned: column.pinned,
  hideable: column.hideable,
}));

const exportColumns: ExportButtonColumn<Product>[] = [
  { key: "sku", label: "Mã hàng", csvValue: (row) => row.sku },
  { key: "name", label: "Tên hàng", csvValue: (row) => row.name },
  { key: "qty", label: "Tồn kho", csvValue: (row) => String(row.qty) },
  { key: "price", label: "Giá bán", csvValue: (row) => String(row.price) },
  { key: "status", label: "Trạng thái", csvValue: (row) => row.status },
];

const tabs: PageTabsItem[] = [
  { value: "all", label: "Tất cả", count: 158, href: "/products" },
  { value: "active", label: "Đang bán", count: 120, href: "/products?status=active" },
  { value: "stopped", label: "Ngừng bán", count: 26, href: "/products?status=stopped" },
  { value: "out", label: "Hết hàng", count: 12, href: "/products?status=out" },
];

const headerLabels: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

const tabsLabels: PageTabsLabels = { nav: "Lọc theo trạng thái" };

const filterLabels: FilterBarLabels = {
  submit: "Lọc",
  reset: "Xoá lọc",
  savedTitle: "Lưu bộ lọc",
  saveCurrent: "Lưu bộ lọc hiện tại",
  savedHeading: "Bộ lọc đã lưu",
  applySaved: (name) => `Áp dụng «${name}»`,
  deleteSaved: (name) => `Xoá «${name}»`,
  appliedCount: (count) => `${count} điều kiện`,
  dialogTitle: "Lưu bộ lọc",
  dialogDescription: "Đặt tên để dùng lại bộ lọc này lần sau.",
  nameLabel: "Tên bộ lọc",
  namePlaceholder: "Ví dụ: Hàng sắp hết",
  confirm: "Lưu",
  cancel: "Huỷ",
  close: "Đóng",
  storageNote: "Bộ lọc chỉ lưu trên máy này.",
  overwriteTitle: "Ghi đè bộ lọc?",
  overwriteDescription: (name) => `Đã có bộ lọc «${name}». Ghi đè bằng bộ lọc hiện tại?`,
  deleteTitle: "Xoá bộ lọc?",
  deleteDescription: (name) => `Bộ lọc «${name}» sẽ bị xoá khỏi máy này.`,
};

const paginationLabels: PaginationLabels = {
  range: (from, to, total) =>
    total === 0 ? `0 / ${total}` : `${from}–${to} / ${total}`,
  pageOf: (page, pageCount) => `Trang ${page}/${pageCount}`,
  pageSize: "Số dòng",
  prev: "Trước",
  next: "Sau",
};

const chooserLabels: ColumnChooserLabels = {
  title: "Ẩn/hiện cột",
  reset: "Đặt lại",
  search: "Tìm cột",
  pinnedHint: "Cột ghim không ẩn được",
};

const tableLabels: DataTableLabels = {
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

const bulkLabels: BulkActionBarLabels = {
  selected: (count) => `Đã chọn ${count}`,
  selectedRegion: "Thao tác hàng loạt",
  clear: "Bỏ chọn",
  running: "Đang xử lý…",
  success: (count) => `${count} thành công`,
  skipped: (count) => `${count} bỏ qua`,
  failed: (count) => `${count} lỗi`,
  actionsMenu: "Thao tác",
};

const exportLabels: ExportButtonLabels = {
  export: "Xuất dữ liệu",
  exporting: "Đang xuất…",
  empty: "Không có dữ liệu để xuất",
  scopeHint: (count) => `Chỉ xuất ${count} dòng đang tải`,
  error: "Không xuất được tệp",
};

const bulkActions: BulkAction[] = [
  { key: "approve", label: "Duyệt", onSelect: () => {} },
  {
    key: "delete",
    label: "Xoá",
    tone: "danger",
    confirm: {
      title: "Xoá hàng loạt?",
      description: "Các dòng đã chọn sẽ bị xoá khỏi danh sách.",
      confirm: "Xoá",
      cancel: "Huỷ",
    },
    onSelect: () => {},
  },
];

interface PageProps {
  rows: Product[];
  total: number;
  loading?: boolean;
  error?: string;
  emptyVariant?: "empty" | "emptyFiltered";
  initialSelected?: string[];
  /** Bounds the table scroll container; additive (`D-360` ①). */
  maxHeight?: number | string;
}

function DanhSachPage({
  rows,
  total,
  loading = false,
  error,
  emptyVariant,
  initialSelected = [],
  maxHeight,
}: PageProps) {
  const [selection, setSelection] = useState<DataTableSelection>(
    () => new Set(initialSelected)
  );
  const [visibleColumns, setVisibleColumns] =
    useState<string[]>(DEFAULT_COLUMN_KEYS);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  const selectedCount =
    selection === "allMatching" ? total : selection.size;

  const pagination = (
    <Pagination
      page={page}
      pageSize={pageSize}
      total={total}
      labels={paginationLabels}
      disabled={loading}
      onPageChange={setPage}
      onPageSizeChange={(size) => {
        setPageSize(size);
        setPage(1);
      }}
    />
  );

  return (
    <main
      style={{
        display: "grid",
        gap: "var(--space-4)",
        padding: "var(--space-6)",
      }}
    >
      <PageHeader
        labels={headerLabels}
        breadcrumb={[
          { label: "Tổng quan", href: "/" },
          { label: "Hàng hoá", href: "/products" },
          { label: "Danh sách sản phẩm" },
        ]}
        title="Danh sách sản phẩm"
        description="Quản lý toàn bộ hàng hoá, tồn kho và giá bán trên mọi kênh."
        actions={
          <>
            <ExportButton<Product>
              columns={exportColumns}
              rows={rows}
              total={total}
              screenSlug="product-item"
              labels={exportLabels}
              onExport={() => {}}
            />
            <Button variant="primary">Thêm mới</Button>
          </>
        }
      />

      <PageTabs items={tabs} value="all" labels={tabsLabels} />

      <FilterBar
        labels={filterLabels}
        appliedCount={0}
        onSubmit={() => {}}
        onReset={() => {}}
      >
        <Input name="q" aria-label="Tìm kiếm" placeholder="Tìm theo mã, tên hàng" />
        <Select name="status" defaultValue="all">
          <SelectTrigger aria-label="Trạng thái" style={{ width: 180 }}>
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Tất cả</SelectItem>
            <SelectItem value="active">Đang bán</SelectItem>
            <SelectItem value="stopped">Ngừng bán</SelectItem>
            <SelectItem value="out">Hết hàng</SelectItem>
          </SelectContent>
        </Select>
      </FilterBar>

      <div
        style={{
          display: "flex",
          justifyContent: "flex-end",
          alignItems: "center",
          gap: "var(--space-3)",
          flexWrap: "wrap",
        }}
      >
        {pagination}
        <ColumnChooser
          columns={chooserColumns}
          visible={visibleColumns}
          onChange={setVisibleColumns}
          onReset={() => setVisibleColumns(DEFAULT_COLUMN_KEYS)}
          labels={chooserLabels}
        />
      </div>

      {selectedCount > 0 ? (
        <BulkActionBar
          selectedCount={selectedCount}
          onClear={() => setSelection(new Set<string>())}
          actions={bulkActions}
          labels={bulkLabels}
        />
      ) : null}

      <DataTable<Product>
        rows={rows}
        columns={columns}
        rowKey={(row) => row.id}
        labels={tableLabels}
        selectable
        selection={selection}
        onSelectionChange={setSelection}
        visibleColumns={visibleColumns}
        onVisibleColumnsChange={setVisibleColumns}
        summary={{ qty: "sum", price: "sum" }}
        loading={loading}
        error={error}
        onRetry={() => {}}
        emptyVariant={emptyVariant}
        onClearFilters={() => {}}
        stickyHeader
        maxHeight={maxHeight}
      />

      {pagination}
    </main>
  );
}

const meta = {
  title: "Templates/CRUD/DanhSach",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Rows20: Story = {
  name: "20Rows",
  render: () => (
    <DanhSachPage
      rows={makeRows(20)}
      total={158}
      initialSelected={["sp-1", "sp-2"]}
    />
  ),
};

export const Rows1000: Story = {
  name: "1000Rows",
  render: () => (
    <DanhSachPage rows={makeRows(1000)} total={1000} maxHeight="70vh" />
  ),
};

export const Loading: Story = {
  name: "Loading",
  render: () => <DanhSachPage rows={[]} total={0} loading />,
};

export const Empty: Story = {
  name: "Empty",
  render: () => <DanhSachPage rows={[]} total={0} />,
};

export const EmptyFiltered: Story = {
  name: "EmptyFiltered",
  render: () => (
    <DanhSachPage rows={[]} total={0} emptyVariant="emptyFiltered" />
  ),
};

export const Error: Story = {
  name: "Error",
  render: () => (
    <DanhSachPage rows={[]} total={0} error="eCommerce:Catalog:0001" />
  ),
};
