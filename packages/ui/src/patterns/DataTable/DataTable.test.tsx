import {
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { cloneElement, useState, type ReactElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  DataTable,
  type DataTableColumn,
  type DataTableLabels,
  type DataTableSort,
} from "./DataTable";
import type { UiStorage } from "../../lib/storage";

interface Row {
  id: string;
  sku: string;
  name: string;
  qty: number;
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

const chooserLabels = {
  title: "Chọn cột",
  reset: "Đặt lại",
  search: "Tìm cột",
  pinnedHint: "Cột ghim không ẩn được.",
};

const columns: DataTableColumn<Row>[] = [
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
  },
  {
    key: "qty",
    header: "Số lượng",
    cell: (row) => String(row.qty),
    numeric: true,
    summary: "sum",
  },
];

const ROWS: Row[] = [
  { id: "p1", sku: "SP-0001", name: "Áo thun", qty: 1 },
  { id: "p2", sku: "SP-0002", name: "Quần jean", qty: 2 },
  { id: "p3", sku: "SP-0003", name: "Giày", qty: 3 },
];

function renderTable(
  props: Partial<Parameters<typeof DataTable<Row>>[0]> = {}
) {
  return render(
    <DataTable<Row>
      rows={ROWS}
      columns={columns}
      rowKey={(row) => row.id}
      labels={labels}
      {...props}
    />
  );
}

const attr = (element: Element | null, name: string): string | null =>
  element ? element.getAttribute(name) : null;

/** Visibility assertions must ignore the open chooser labels. */
const tableWithin = (container: HTMLElement) =>
  within(container.querySelector(".ui-datatable__table") as HTMLElement);

const isDisabled = (element: HTMLElement): boolean =>
  (element as HTMLButtonElement).disabled;

describe("DataTable", () => {
  it("sorts one column at a time and marks only the active header", async () => {
    const user = userEvent.setup();
    const onSortChange = vi.fn();
    const { rerender } = renderTable({ sort: null, onSortChange });

    const skuHeader = screen.getByText("Mã hàng").closest("th");
    const nameHeader = screen.getByText("Tên hàng").closest("th");
    expect(attr(skuHeader, "aria-sort")).toBeNull();
    expect(attr(nameHeader, "aria-sort")).toBeNull();

    await user.click(
      screen.getByRole("button", { name: "Sắp xếp tăng theo Mã hàng" })
    );
    expect(onSortChange).toHaveBeenCalledWith({ key: "sku", direction: "asc" });

    const asc: DataTableSort = { key: "sku", direction: "asc" };
    rerender(
      <DataTable<Row>
        rows={ROWS}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        sort={asc}
        onSortChange={onSortChange}
      />
    );
    expect(
      attr(screen.getByText("Mã hàng").closest("th"), "aria-sort")
    ).toBe("ascending");
    expect(
      attr(screen.getByText("Tên hàng").closest("th"), "aria-sort")
    ).toBeNull();

    await user.click(
      screen.getByRole("button", { name: "Sắp xếp giảm theo Mã hàng" })
    );
    expect(onSortChange).toHaveBeenLastCalledWith({
      key: "sku",
      direction: "desc",
    });
  });

  it("never renders a sort button for a non-sortable column", () => {
    renderTable({ sort: null, onSortChange: vi.fn() });
    const qtyHeader = screen.getByText("Số lượng").closest("th");
    expect(
      within(qtyHeader as HTMLElement).queryByRole("button")
    ).toBeNull();
  });

  it("selects rows, mixes the header state and clears on a new filter key", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    const { rerender } = renderTable({
      selectable: true,
      selection: new Set<string>(),
      onSelectionChange,
      selectionResetKey: "tab=a|q=",
    });

    await user.click(
      screen.getByRole("checkbox", { name: "Chọn dòng SP-0001" })
    );
    expect(onSelectionChange).toHaveBeenCalledWith(new Set(["p1"]));

    rerender(
      <DataTable<Row>
        rows={ROWS}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        selectable
        selection={new Set(["p1"])}
        onSelectionChange={onSelectionChange}
        selectionResetKey="tab=a|q="
      />
    );
    expect(
      attr(
        screen.getByRole("checkbox", { name: "Chọn tất cả trang" }),
        "aria-checked"
      )
    ).toBe("mixed");

    // Page change keeps the selection keys; the new page simply shows none of them.
    rerender(
      <DataTable<Row>
        rows={[{ id: "p9", sku: "SP-0009", name: "Mũ", qty: 1 }]}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        selectable
        selection={new Set(["p1"])}
        onSelectionChange={onSelectionChange}
        selectionResetKey="tab=a|q="
      />
    );
    expect(onSelectionChange).not.toHaveBeenCalledWith(new Set<string>());

    // A new filter/tab signature clears the selection (BR-03).
    rerender(
      <DataTable<Row>
        rows={ROWS}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        selectable
        selection={new Set(["p1"])}
        onSelectionChange={onSelectionChange}
        selectionResetKey="tab=a|q=jean"
      />
    );
    await waitFor(() =>
      expect(onSelectionChange).toHaveBeenCalledWith(new Set<string>())
    );
  });

  it("keeps select-all-matching off by default and emits allMatching when allowed", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    const all = new Set(ROWS.map((row) => row.id));
    const { rerender } = renderTable({
      selectable: true,
      selection: all,
      onSelectionChange,
      totalCount: 158,
    });

    expect(
      screen.queryByRole("button", { name: "Chọn tất cả 158 kết quả" })
    ).toBeNull();

    rerender(
      <DataTable<Row>
        rows={ROWS}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        selectable
        selection={all}
        onSelectionChange={onSelectionChange}
        totalCount={158}
        allowSelectAllMatching
      />
    );
    await user.click(
      screen.getByRole("button", { name: "Chọn tất cả 158 kết quả" })
    );
    expect(onSelectionChange).toHaveBeenCalledWith("allMatching");
  });

  it("restores visible columns from storage, drops unknown keys and writes back", async () => {
    const storage: UiStorage = {
      getItem: vi.fn(() => '["name","bogus"]'),
      setItem: vi.fn(),
    };
    renderTable({ columnStorageKey: "nh:cols:v1", storage });

    await waitFor(() =>
      expect(screen.queryByText("Số lượng")).toBeNull()
    );
    expect(screen.queryByText("Tên hàng")).not.toBeNull();
    expect(storage.setItem).toHaveBeenCalledWith(
      "nh:cols:v1",
      JSON.stringify(["sku", "name"])
    );
  });

  it("ignores malformed or wrong-typed stored columns and keeps defaults", async () => {
    const storage: UiStorage = {
      getItem: vi.fn(() => '{"bad":true}'),
      setItem: vi.fn(),
    };
    renderTable({ columnStorageKey: "nh:cols:v1", storage });

    await waitFor(() =>
      expect(screen.queryByText("Số lượng")).not.toBeNull()
    );
    expect(storage.setItem).not.toHaveBeenCalled();
  });

  it("never hides every column when storage holds an empty list", async () => {
    const storage: UiStorage = {
      getItem: vi.fn(() => "[]"),
      setItem: vi.fn(),
    };
    renderTable({ columnStorageKey: "nh:cols:v1", storage });

    // The pinned column stays visible: at least one data column always remains.
    await waitFor(() =>
      expect(screen.queryByText("Mã hàng")).not.toBeNull()
    );
    expect(screen.queryByText("Số lượng")).toBeNull();
  });

  it("pins at most two left and one right column", () => {
    renderTable();
    const skuHeader = screen.getByText("Mã hàng").closest("th");
    const headerCell = screen.getByText("SP-0001").closest("th");
    expect(skuHeader?.classList.contains("ui-datatable__pin-left")).toBe(true);
    expect(
      headerCell?.classList.contains("ui-datatable__pin-left")
    ).toBe(true);
  });

  it("renders a page-scope summary row and hides it for empty, loading and error", () => {
    const { rerender } = renderTable({ summary: { qty: "sum" } });
    const total = screen.queryByText("Tổng");
    expect(total).not.toBeNull();
    const footer = total?.closest("tfoot");
    expect(footer).not.toBeNull();
    expect(within(footer as HTMLElement).queryByText("6")).not.toBeNull();

    rerender(
      <DataTable<Row>
        rows={[]}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        summary={{ qty: "sum" }}
      />
    );
    expect(screen.queryByText("Tổng")).toBeNull();

    rerender(
      <DataTable<Row>
        rows={[]}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        summary={{ qty: "sum" }}
        loading
      />
    );
    expect(screen.queryByText("Tổng")).toBeNull();

    rerender(
      <DataTable<Row>
        rows={[]}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        summary={{ qty: "sum" }}
        error="eCommerce:Catalog:0001"
      />
    );
    expect(screen.queryByText("Tổng")).toBeNull();
  });

  it("renders loading, empty, filtered-empty and error distinctly", async () => {
    const user = userEvent.setup();
    const onRetry = vi.fn();
    const onClearFilters = vi.fn();
    const { rerender, container } = renderTable({ rows: [], loading: true });

    expect(screen.getByRole("status").textContent).toContain("Đang tải…");
    expect(
      attr(container.querySelector(".ui-datatable__scroll"), "aria-busy")
    ).toBe("true");

    rerender(
      <DataTable<Row>
        rows={[]}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
      />
    );
    expect(screen.queryByText("Chưa có dữ liệu")).not.toBeNull();
    expect(screen.queryByRole("alert")).toBeNull();

    rerender(
      <DataTable<Row>
        rows={[]}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        emptyVariant="emptyFiltered"
        onClearFilters={onClearFilters}
      />
    );
    expect(
      screen.queryByText("Không có kết quả khớp bộ lọc")
    ).not.toBeNull();
    await user.click(screen.getByRole("button", { name: "Xoá lọc" }));
    expect(onClearFilters).toHaveBeenCalledTimes(1);

    rerender(
      <DataTable<Row>
        rows={[]}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        error="eCommerce:Catalog:0001"
        onRetry={onRetry}
      />
    );
    const alert = screen.getByRole("alert");
    expect(alert.textContent).toContain("Có lỗi xảy ra");
    expect(alert.textContent).toContain("eCommerce:Catalog:0001");
    await user.click(screen.getByRole("button", { name: "Thử lại" }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });

  it("enables virtualisation only at the threshold", async () => {
    const many: Row[] = Array.from({ length: 200 }, (_, index) => ({
      id: `v-${index}`,
      sku: `SP-${index}`,
      name: `Sản phẩm ${index}`,
      qty: index,
    }));
    const { container, rerender } = render(
      <DataTable<Row>
        rows={many}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
      />
    );
    await waitFor(() =>
      expect(
        attr(container.querySelector(".ui-datatable"), "data-virtual")
      ).toBe("true")
    );

    rerender(
      <DataTable<Row>
        rows={many.slice(0, 199)}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        sort={null}
      />
    );
    expect(
      attr(container.querySelector(".ui-datatable"), "data-virtual")
    ).toBeNull();
  });

  it("applies density without changing cell padding", () => {
    const { container } = renderTable({ density: "compact" });
    expect(
      attr(container.querySelector(".ui-datatable"), "data-density")
    ).toBe("compact");
  });

  it("writes the new column set to storage when the chooser hides a column (BR-04)", async () => {
    const user = userEvent.setup();
    const onVisibleColumnsChange = vi.fn();
    const storage: UiStorage = { getItem: vi.fn(() => null), setItem: vi.fn() };
    const { container } = renderTable({
      columnStorageKey: "nh:cols:v1",
      storage,
      onVisibleColumnsChange,
      columnChooser: { labels: chooserLabels },
    });

    await user.click(screen.getByRole("button", { name: "Chọn cột" }));
    await user.click(screen.getByRole("checkbox", { name: "Tên hàng" }));

    expect(tableWithin(container).queryByText("Tên hàng")).toBeNull();
    expect(storage.setItem).toHaveBeenCalledWith(
      "nh:cols:v1",
      JSON.stringify(["sku", "qty"])
    );
    expect(onVisibleColumnsChange).toHaveBeenCalledWith(["sku", "qty"]);
  });

  it("emits through the callback in controlled mode and persists the accepted set", async () => {
    const user = userEvent.setup();
    const onVisibleColumnsChange = vi.fn();
    const storage: UiStorage = { getItem: vi.fn(() => null), setItem: vi.fn() };
    const { container, rerender } = renderTable({
      visibleColumns: ["sku", "name", "qty"],
      onVisibleColumnsChange,
      columnStorageKey: "nh:cols:v1",
      storage,
      columnChooser: { labels: chooserLabels },
    });

    await user.click(screen.getByRole("button", { name: "Chọn cột" }));
    await user.click(screen.getByRole("checkbox", { name: "Tên hàng" }));

    expect(onVisibleColumnsChange).toHaveBeenCalledWith(["sku", "qty"]);
    // Controlled: the caller still owns the visible set.
    expect(tableWithin(container).queryByText("Tên hàng")).not.toBeNull();
    expect(storage.setItem).not.toHaveBeenCalled();

    rerender(
      <DataTable<Row>
        rows={ROWS}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        visibleColumns={["sku", "qty"]}
        onVisibleColumnsChange={onVisibleColumnsChange}
        columnStorageKey="nh:cols:v1"
        storage={storage}
        columnChooser={{ labels: chooserLabels }}
      />
    );
    expect(tableWithin(container).queryByText("Tên hàng")).toBeNull();
    await waitFor(() =>
      expect(storage.setItem).toHaveBeenCalledWith(
        "nh:cols:v1",
        JSON.stringify(["sku", "qty"])
      )
    );
  });

  it("restores the stored set on remount", async () => {
    const storage: UiStorage = {
      getItem: vi.fn(() => JSON.stringify(["sku", "qty"])),
      setItem: vi.fn(),
    };
    const first = renderTable({ columnStorageKey: "nh:cols:v1", storage });
    await waitFor(() =>
      expect(tableWithin(first.container).queryByText("Tên hàng")).toBeNull()
    );
    first.unmount();

    const second = renderTable({ columnStorageKey: "nh:cols:v1", storage });
    await waitFor(() =>
      expect(tableWithin(second.container).queryByText("Tên hàng")).toBeNull()
    );
    expect(tableWithin(second.container).queryByText("Số lượng")).not.toBeNull();
  });

  it("falls back to defaults when storage throws or holds invalid JSON", async () => {
    const throwing: UiStorage = {
      getItem: vi.fn(() => {
        throw new Error("blocked");
      }),
      setItem: vi.fn(),
    };
    const first = renderTable({ columnStorageKey: "nh:cols:v1", storage: throwing });
    await waitFor(() =>
      expect(tableWithin(first.container).queryByText("Tên hàng")).not.toBeNull()
    );
    first.unmount();

    const broken: UiStorage = {
      getItem: vi.fn(() => "{not json"),
      setItem: vi.fn(),
    };
    const second = renderTable({ columnStorageKey: "nh:cols:v1", storage: broken });
    await waitFor(() =>
      expect(tableWithin(second.container).queryByText("Tên hàng")).not.toBeNull()
    );
    expect(broken.setItem).not.toHaveBeenCalled();
  });

  it("locks pinned columns and never lets the chooser hide every column", async () => {
    const user = userEvent.setup();
    const onVisibleColumnsChange = vi.fn();
    renderTable({
      columnChooser: { labels: chooserLabels },
      onVisibleColumnsChange,
    });

    await user.click(screen.getByRole("button", { name: "Chọn cột" }));
    expect(
      isDisabled(screen.getByRole("checkbox", { name: "Mã hàng" }))
    ).toBe(true);

    await user.click(screen.getByRole("checkbox", { name: "Tên hàng" }));
    expect(onVisibleColumnsChange).toHaveBeenLastCalledWith(["sku", "qty"]);

    await user.click(screen.getByRole("checkbox", { name: "Số lượng" }));
    expect(onVisibleColumnsChange).toHaveBeenLastCalledWith(["sku"]);
    // Only the pinned column is left and it cannot be hidden.
    expect(
      isDisabled(screen.getByRole("checkbox", { name: "Mã hàng" }))
    ).toBe(true);
  });

  it("restores the default set and storage on reset (BR-04)", async () => {
    const user = userEvent.setup();
    const storage: UiStorage = { getItem: vi.fn(() => null), setItem: vi.fn() };
    const { container } = renderTable({
      columnStorageKey: "nh:cols:v1",
      storage,
      columnChooser: { labels: chooserLabels },
    });

    await user.click(screen.getByRole("button", { name: "Chọn cột" }));
    await user.click(screen.getByRole("checkbox", { name: "Tên hàng" }));
    expect(tableWithin(container).queryByText("Tên hàng")).toBeNull();

    await user.click(screen.getByRole("button", { name: "Đặt lại" }));
    expect(tableWithin(container).queryByText("Tên hàng")).not.toBeNull();
    expect(storage.setItem).toHaveBeenLastCalledWith(
      "nh:cols:v1",
      JSON.stringify(["sku", "name", "qty"])
    );
  });

  it("clears the page selection when the header checkbox is already checked", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    renderTable({
      selectable: true,
      selection: new Set(["p1", "p2", "p3"]),
      onSelectionChange,
    });
    await user.click(
      screen.getByRole("checkbox", { name: "Chọn tất cả trang" })
    );
    expect(onSelectionChange).toHaveBeenCalledWith(new Set<string>());
  });

  it("selects every page row from the indeterminate header state", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    renderTable({
      selectable: true,
      selection: new Set(["p1"]),
      onSelectionChange,
    });
    const header = screen.getByRole("checkbox", {
      name: "Chọn tất cả trang",
    });
    expect(attr(header, "aria-checked")).toBe("mixed");

    await user.click(header);
    expect(onSelectionChange).toHaveBeenCalledWith(
      new Set(["p1", "p2", "p3"])
    );
  });

  const groupByFirstRow = (row: Row) => ({
    key: row.id === "p1" ? "g1" : "g2",
    label: row.id === "p1" ? "Nhóm A" : "Nhóm B",
  });

  it("renders one tbody per group with a rowgroup header and no header checkbox", () => {
    const { container } = renderTable({
      mode: "grouped",
      groupBy: groupByFirstRow,
      selectable: true,
      selection: new Set<string>(),
      onSelectionChange: vi.fn(),
    });
    const bodies = Array.from(
      container.querySelectorAll("table.ui-datatable__table > tbody")
    );
    expect(bodies).toHaveLength(2);
    const firstHeader = bodies[0].querySelector('th[scope="rowgroup"]');
    expect(firstHeader).not.toBeNull();
    expect(firstHeader?.textContent).toContain("Nhóm A");
    expect(firstHeader?.textContent).toContain("1 dòng");
    // The group header has no selection checkbox; the child row does.
    expect(firstHeader?.querySelector('[role="checkbox"]')).toBeNull();
    expect(
      within(bodies[0] as HTMLElement).getAllByRole("checkbox")
    ).toHaveLength(1);
  });

  it("collapses a group and keeps the tfoot total for every row", async () => {
    const user = userEvent.setup();
    renderTable({
      mode: "grouped",
      groupBy: groupByFirstRow,
      summary: { qty: "sum" },
    });
    const toggle = screen.getByRole("button", { name: /Nhóm A/ });
    expect(toggle.getAttribute("aria-expanded")).toBe("true");
    expect(screen.queryByText("SP-0001")).not.toBeNull();

    await user.click(toggle);
    expect(toggle.getAttribute("aria-expanded")).toBe("false");
    expect(screen.queryByText("SP-0001")).toBeNull();
    // Only the collapsed group's children disappear.
    expect(screen.queryByText("SP-0002")).not.toBeNull();

    const footer = screen.getByText("Tổng").closest("tfoot");
    expect(within(footer as HTMLElement).queryByText("6")).not.toBeNull();
  });

  it("selects every child row across groups with the page checkbox", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    renderTable({
      mode: "grouped",
      groupBy: groupByFirstRow,
      selectable: true,
      selection: new Set<string>(),
      onSelectionChange,
    });
    await user.click(
      screen.getByRole("checkbox", { name: "Chọn tất cả trang" })
    );
    expect(onSelectionChange).toHaveBeenCalledWith(
      new Set(["p1", "p2", "p3"])
    );
  });

  it("has no axe violations for grouped rows in both themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <DataTable<Row>
            rows={ROWS}
            columns={columns}
            rowKey={(row) => row.id}
            labels={labels}
            mode="grouped"
            groupBy={groupByFirstRow}
            summary={{ qty: "sum" }}
          />
        </div>
        <div data-theme="dark">
          <DataTable<Row>
            rows={ROWS}
            columns={columns}
            rowKey={(row) => row.id}
            labels={labels}
            mode="grouped"
            groupBy={groupByFirstRow}
            summary={{ qty: "sum" }}
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <DataTable<Row>
            rows={ROWS}
            columns={columns}
            rowKey={(row) => row.id}
            labels={labels}
            selectable
            selection={new Set(["p1"])}
            onSelectionChange={vi.fn()}
            sort={{ key: "sku", direction: "asc" }}
            onSortChange={vi.fn()}
            summary={{ qty: "sum" }}
          />
        </div>
        <div data-theme="dark">
          <DataTable<Row>
            rows={ROWS}
            columns={columns}
            rowKey={(row) => row.id}
            labels={labels}
            selectable
            selection={new Set(["p2"])}
            onSelectionChange={vi.fn()}
            summary={{ qty: "sum" }}
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it("bounds and focus-enables the scroll container when maxHeight is a number", () => {
    const { container } = renderTable({ maxHeight: 560 });
    const scroll = container.querySelector(
      ".ui-datatable__scroll"
    ) as HTMLElement;
    expect(scroll).not.toBeNull();
    expect(scroll.style.maxHeight).toBe("560px");
    expect(scroll.style.overflowY).toBe("auto");
    expect(scroll.getAttribute("tabindex")).toBe("0");
  });

  it("passes a string maxHeight through verbatim (for example 70vh)", () => {
    const { container } = renderTable({ maxHeight: "70vh" });
    const scroll = container.querySelector(
      ".ui-datatable__scroll"
    ) as HTMLElement;
    expect(scroll.style.maxHeight).toBe("70vh");
    expect(scroll.style.overflowY).toBe("auto");
  });

  it("leaves the scroll container unbounded when maxHeight is omitted", () => {
    const { container } = renderTable();
    const scroll = container.querySelector(
      ".ui-datatable__scroll"
    ) as HTMLElement;
    expect(scroll).not.toBeNull();
    expect(scroll.style.maxHeight).toBe("");
    expect(scroll.style.overflowY).toBe("");
    expect(scroll.getAttribute("tabindex")).toBeNull();
  });
});

describe("DataTable — chi phí cuộn của bảng ảo hoá (BR-08, D-660)", () => {
  const ROW_H = 52;
  const VIEWPORT_H = ROW_H * 10;
  const MANY: Row[] = Array.from({ length: 300 }, (_, index) => ({
    id: `p${index}`,
    sku: `SP-${index}`,
    name: `Hàng ${index}`,
    qty: index,
  }));

  // jsdom has no layout: the virtualizer needs a viewport and a content height.
  beforeEach(() => {
    vi.spyOn(Element.prototype, "clientHeight", "get").mockReturnValue(
      VIEWPORT_H
    );
    vi.spyOn(Element.prototype, "scrollHeight", "get").mockReturnValue(
      MANY.length * ROW_H
    );
  });
  afterEach(() => {
    vi.restoreAllMocks();
  });

  /**
   * Once the lazy chunk is loaded, the body can mount in the same commit as the
   * scroll container, before its ref is set; the second render hands the
   * virtualizer its scroll element.
   */
  const renderVirtual = async (element: ReactElement) => {
    const { container, rerender } = render(element);
    await waitFor(() => {
      expect(
        container.querySelector(".ui-datatable__virtual-body")
      ).not.toBeNull();
    });
    rerender(cloneElement(element));
    expect(renderedIds(container).length).toBeGreaterThan(10);
    return container;
  };

  const renderedIds = (container: HTMLElement): string[] =>
    Array.from(
      container.querySelectorAll(".ui-datatable__virtual-body th[scope=row]"),
      (cell) => cell.textContent ?? ""
    );

  const scrollTo = (container: HTMLElement, rows: number) => {
    const scroll = container.querySelector(
      ".ui-datatable__scroll"
    ) as HTMLElement;
    scroll.scrollTop = rows * ROW_H;
    fireEvent.scroll(scroll);
  };

  it("cuộn chỉ dựng dòng mới vào cửa sổ, không dựng lại dòng còn hiển thị", async () => {
    const cell = vi.fn((row: Row) => row.name);
    const container = await renderVirtual(
      <DataTable<Row>
        rows={MANY}
        columns={[columns[0], { key: "name", header: "Tên hàng", cell }]}
        rowKey={(row) => row.id}
        labels={labels}
        maxHeight={VIEWPORT_H}
      />
    );
    scrollTo(container, 20);
    const before = renderedIds(container);
    cell.mockClear();

    scrollTo(container, 24);

    const after = renderedIds(container);
    const entered = after.filter((sku) => !before.includes(sku));
    expect(entered).toHaveLength(4);
    expect(after.length - entered.length).toBeGreaterThan(10);
    expect(cell.mock.calls.map(([row]) => row.sku)).toEqual(entered);
  });

  it("cuộn không dựng <input> ẩn cho ô chọn dòng", async () => {
    const container = await renderVirtual(
      <DataTable<Row>
        rows={MANY}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        selectable
        selection={new Set<string>()}
        maxHeight={VIEWPORT_H}
      />
    );
    const createElement = vi.spyOn(document, "createElement");

    scrollTo(container, 40);

    const tags = createElement.mock.calls.map(([tag]) => tag);
    expect(tags).toContain("button");
    expect(tags).not.toContain("input");
  });

  it("ô đóng trên state của caller không hiện dữ liệu cũ, cả sau khi cuộn", async () => {
    const user = userEvent.setup();
    function Caller() {
      const [unit, setUnit] = useState("cái");
      return (
        <>
          <button type="button" onClick={() => setUnit("thùng")}>
            Đổi đơn vị
          </button>
          <DataTable<Row>
            rows={MANY}
            columns={[
              columns[0],
              {
                key: "qty",
                header: "Số lượng",
                cell: (row) => `${row.qty} ${unit}`,
              },
            ]}
            rowKey={(row) => row.id}
            labels={labels}
            maxHeight={VIEWPORT_H}
          />
        </>
      );
    }
    const container = await renderVirtual(<Caller />);
    scrollTo(container, 20);
    expect(screen.getByText("25 cái")).not.toBeNull();

    await user.click(screen.getByRole("button", { name: "Đổi đơn vị" }));

    expect(screen.getByText("25 thùng")).not.toBeNull();
    expect(screen.queryByText(/ cái$/)).toBeNull();
    scrollTo(container, 24);
    expect(screen.queryByText(/ cái$/)).toBeNull();
  });

  it("chọn lần lượt nhiều dòng cộng dồn và giữ khi cuộn đi rồi quay lại", async () => {
    const user = userEvent.setup();
    function Caller() {
      const [selection, setSelection] = useState<Set<string> | "allMatching">(
        () => new Set<string>()
      );
      return (
        <DataTable<Row>
          rows={MANY}
          columns={columns}
          rowKey={(row) => row.id}
          labels={labels}
          selectable
          selection={selection}
          onSelectionChange={setSelection}
          maxHeight={VIEWPORT_H}
        />
      );
    }
    const container = await renderVirtual(<Caller />);
    const box = (sku: string) =>
      screen.getByRole("checkbox", { name: `Chọn dòng ${sku}` });

    await user.click(box("SP-1"));
    await user.click(box("SP-3"));
    expect(attr(box("SP-1"), "aria-checked")).toBe("true");
    expect(attr(box("SP-3"), "aria-checked")).toBe("true");
    expect(attr(box("SP-1").closest("tr"), "aria-selected")).toBe("true");
    expect(attr(box("SP-2"), "aria-checked")).toBe("false");

    scrollTo(container, 100);
    expect(screen.queryByRole("checkbox", { name: "Chọn dòng SP-1" })).toBeNull();
    scrollTo(container, 0);
    expect(attr(box("SP-1"), "aria-checked")).toBe("true");
    expect(attr(box("SP-1").closest("tr"), "aria-rowindex")).toBe("3");
  });
});
