/**
 * **Test tích hợp QA `WP-45`** (`U45-3` lượt 2, `D-360` ⑤) — vùng ghi `qa`.
 *
 * Phủ các hợp đồng dùng chung giữa pattern (tầng `test/`, không sửa test `src/**`):
 * - `DataTable` grouped: mỗi nhóm một `<tbody>`, header `<th scope="rowgroup">`, nút `aria-expanded` (BR-16).
 * - `DataTable` virtual: `<table aria-rowcount>` + mỗi dòng render `aria-rowindex` 1-based (BR-08).
 * - `DataTable maxHeight`: `max-height` + `overflow-y:auto` + `tabindex=0`; không prop ⇒ không đặt gì (D-360 ⑥).
 * - `EditableGrid`: `Enter` xuống ô cùng cột, `Tab` theo thứ tự ô, `Esc` hoàn nguyên (BR-17).
 * - `TreeView`: `↑/↓` đổi node, `→/←` mở/gập và vào/ra con (BR-22).
 *
 * Các đột biến NC (ORCH chạy) phải làm tệp này ĐỎ: bỏ `scope="rowgroup"`; bỏ
 * `aria-rowcount`/`aria-rowindex`; đảo nhánh `Enter` EditableGrid; bỏ `ArrowRight/ArrowLeft` TreeView.
 */
import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";

import {
  DataTable,
  type DataTableColumn,
  type DataTableLabels,
} from "../src/patterns/DataTable/DataTable";
import {
  EditableGrid,
  type EditableGridColumn,
  type EditableGridLabels,
} from "../src/patterns/EditableGrid/EditableGrid";
import {
  TreeView,
  type TreeNode,
  type TreeViewLabels,
} from "../src/patterns/TreeView/TreeView";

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

interface SanPham {
  id: string;
  sku: string;
  nhom: string;
}

const sanPhamColumns: DataTableColumn<SanPham>[] = [
  { key: "sku", header: "Mã hàng", cell: (row) => row.sku, rowHeader: true },
];

const sanPhamRows: SanPham[] = [
  { id: "sp-1", sku: "SP-0001", nhom: "01/11/2026" },
  { id: "sp-2", sku: "SP-0002", nhom: "01/11/2026" },
  { id: "sp-3", sku: "SP-0003", nhom: "02/11/2026" },
];

describe("DataTable tích hợp — grouped (BR-16)", () => {
  it("mỗi nhóm một tbody, header th[scope=rowgroup], nút aria-expanded", async () => {
    const { container } = render(
      <DataTable<SanPham>
        rows={sanPhamRows}
        columns={sanPhamColumns}
        rowKey={(row) => row.id}
        labels={tableLabels}
        mode="grouped"
        groupBy={(row) => ({ key: row.nhom, label: row.nhom })}
        groupOrder={["01/11/2026", "02/11/2026"]}
      />,
    );
    const bodies = Array.from(
      container.querySelectorAll("tbody.ui-datatable__group-body"),
    );
    expect(bodies.length).toBe(2);
    for (const body of bodies) {
      const header = body.querySelector('th[scope="rowgroup"]');
      expect(header).not.toBeNull();
      const toggle = header?.querySelector("button");
      expect(toggle?.getAttribute("aria-expanded")).toBe("true");
      const rows = body.querySelectorAll("tr.ui-datatable__row");
      expect(rows.length).toBeGreaterThan(0);
    }
  });
});

describe("DataTable tích hợp — virtual aria (BR-08)", () => {
  it("aria-rowcount = dòng + header, rowindex 1-based trên dòng render", async () => {
    const many: SanPham[] = Array.from({ length: 250 }, (_, index) => ({
      id: `v-${index}`,
      sku: `SP-${index}`,
      nhom: "01/11/2026",
    }));
    const { container } = render(
      <DataTable<SanPham>
        rows={many}
        columns={sanPhamColumns}
        rowKey={(row) => row.id}
        labels={tableLabels}
        virtual
        maxHeight={400}
      />,
    );
    const table = container.querySelector(
      "table.ui-datatable__table",
    ) as HTMLElement;
    expect(table.getAttribute("aria-rowcount")).toBe("251");

    // Giá trị Suspense fallback render đồng bộ (100 dòng đầu) — đúng hợp đồng aria.
    const rows = Array.from(
      container.querySelectorAll("tbody tr.ui-datatable__row"),
    ) as HTMLElement[];
    expect(rows.length).toBeGreaterThan(0);
    rows.forEach((row, index) => {
      expect(row.getAttribute("aria-rowindex")).toBe(String(index + 2));
    });

    // Flush lazy import để React không cảnh báo cập nhật ngoài `act`.
    await act(async () => {
      await Promise.resolve();
    });
  });
});

describe("DataTable tích hợp — maxHeight (D-360 ⑥)", () => {
  it("maxHeight số ⇒ max-height px + overflow-y auto + tabindex=0", () => {
    const { container } = render(
      <DataTable<SanPham>
        rows={sanPhamRows}
        columns={sanPhamColumns}
        rowKey={(row) => row.id}
        labels={tableLabels}
        maxHeight={560}
      />,
    );
    const scroll = container.querySelector(
      ".ui-datatable__scroll",
    ) as HTMLElement;
    expect(scroll.style.maxHeight).toBe("560px");
    expect(scroll.style.overflowY).toBe("auto");
    expect(scroll.getAttribute("tabindex")).toBe("0");
  });

  it("không truyền maxHeight ⇒ không style/tabindex (hành vi cũ)", () => {
    const { container } = render(
      <DataTable<SanPham>
        rows={sanPhamRows}
        columns={sanPhamColumns}
        rowKey={(row) => row.id}
        labels={tableLabels}
      />,
    );
    const scroll = container.querySelector(
      ".ui-datatable__scroll",
    ) as HTMLElement;
    expect(scroll.style.maxHeight).toBe("");
    expect(scroll.style.overflowY).toBe("");
    expect(scroll.getAttribute("tabindex")).toBeNull();
  });
});

interface Dong {
  id: string;
  name: string;
  qty: string;
  price: string;
  [key: string]: string;
}

const gridLabels: EditableGridLabels = {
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

const gridColumns: EditableGridColumn<Dong>[] = [
  { key: "name", header: "Sản phẩm", type: "text" },
  { key: "qty", header: "Số lượng", type: "quantity" },
  { key: "price", header: "Đơn giá", type: "money" },
];

const gridRows: Dong[] = [
  { id: "line-1", name: "Áo thun", qty: "2", price: "149000" },
  { id: "line-2", name: "Quần jean", qty: "1", price: "399000" },
  { id: "line-3", name: "Giày", qty: "3", price: "640000" },
];

function renderGrid() {
  return render(
    <EditableGrid<Dong>
      rows={gridRows}
      columns={gridColumns}
      labels={gridLabels}
      lineKey={(row) => row.id}
      rowLabel={(row, n) => `${n} — ${row.name}`}
    />,
  );
}

const oSoLuong = (rowNumber: number, rowName: string): HTMLElement =>
  screen.getByRole("textbox", {
    name: `Số lượng, dòng ${rowNumber} — ${rowName}`,
  });

describe("EditableGrid tích hợp — Enter/Tab/Esc (BR-17)", () => {
  it("Enter xuống ô cùng cột dòng kế", async () => {
    const user = userEvent.setup();
    renderGrid();
    oSoLuong(1, "Áo thun").focus();
    await user.keyboard("{Enter}");
    expect(document.activeElement).toBe(oSoLuong(2, "Quần jean"));
  });

  it("Tab theo thứ tự ô", async () => {
    const user = userEvent.setup();
    renderGrid();
    oSoLuong(1, "Áo thun").focus();
    await user.tab();
    expect(document.activeElement).toBe(
      screen.getByRole("textbox", { name: "Đơn giá, dòng 1 — Áo thun" }),
    );
  });

  it("Esc hoàn nguyên giá trị ô đang sửa", async () => {
    const user = userEvent.setup();
    renderGrid();
    const input = oSoLuong(1, "Áo thun") as HTMLInputElement;
    await user.type(input, "9");
    await user.keyboard("{Escape}");
    expect(input.value).toBe("2");
  });
});

const treeLabels: TreeViewLabels = {
  expand: (name) => `Mở rộng ${name}`,
  collapse: (name) => `Thu gọn ${name}`,
  loading: "Đang tải…",
  empty: "Chưa có danh mục",
  error: "Có lỗi xảy ra",
  retry: "Thử lại",
};

const treeNodes: TreeNode[] = [
  {
    id: "a",
    label: "Alpha",
    children: [
      { id: "a1", label: "Alpine", children: [{ id: "a1x", label: "A1X" }] },
      { id: "a2", label: "Amber" },
    ],
  },
  { id: "b", label: "Beta" },
];

function treeItem(name: string): HTMLElement {
  const element = screen.getByText(name).closest('[role="treeitem"]');
  if (!element) throw new Error(`treeitem not found: ${name}`);
  return element as HTMLElement;
}

function renderTree() {
  return render(
    <TreeView
      nodes={treeNodes}
      ariaLabel="Danh mục sản phẩm"
      labels={treeLabels}
    />,
  );
}

describe("TreeView tích hợp — phím mũi tên (BR-22)", () => {
  it("ArrowUp/ArrowDown đổi node", async () => {
    const user = userEvent.setup();
    renderTree();
    treeItem("Alpha").focus();
    await user.keyboard("{ArrowDown}");
    await waitFor(() => expect(document.activeElement).toBe(treeItem("Alpine")));
    await user.keyboard("{ArrowUp}");
    await waitFor(() => expect(document.activeElement).toBe(treeItem("Alpha")));
  });

  it("ArrowRight mở/vào con, ArrowLeft gập/về cha", async () => {
    const user = userEvent.setup();
    renderTree();
    treeItem("Alpine").focus();
    await user.keyboard("{ArrowRight}");
    await waitFor(() =>
      expect(treeItem("Alpine").getAttribute("aria-expanded")).toBe("true"),
    );
    await user.keyboard("{ArrowRight}");
    await waitFor(() => expect(document.activeElement).toBe(treeItem("A1X")));
    await user.keyboard("{ArrowLeft}");
    await waitFor(() => expect(document.activeElement).toBe(treeItem("Alpine")));
    await user.keyboard("{ArrowLeft}");
    await waitFor(() =>
      expect(treeItem("Alpine").getAttribute("aria-expanded")).toBe("false"),
    );
  });
});
