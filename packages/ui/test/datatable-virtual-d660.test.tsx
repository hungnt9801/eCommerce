/**
 * **QA W30-4b** (`D-660`, BR-08 `docs/ui/05-bang-loc.md`) — vùng ghi `qa`.
 *
 * Dòng ảo hoá đã bọc `memo` và ô chọn dòng không còn `<input>` ẩn. Các ca dưới đây phủ phần
 * test `src/**` chưa chạm: chọn tất cả / bỏ chọn khi cuộn, sắp xếp, ẩn cột, `Enter` trên dòng
 * và trên ô chọn, bảng grouped / không ảo hoá. Chạy:
 * `pnpm exec vitest run -c test/vitest.qa.config.ts test/datatable-virtual-d660.test.tsx`.
 */
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { cloneElement, useState, type ReactElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  DataTable,
  type DataTableColumn,
  type DataTableLabels,
  type DataTableProps,
  type DataTableSort,
} from "../src/patterns/DataTable/DataTable";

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

interface Row {
  id: string;
  sku: string;
  qty: number;
}

const ROW_H = 52;
const MANY: Row[] = Array.from({ length: 300 }, (_, i) => ({
  id: `p${i}`,
  sku: `SP-${i}`,
  qty: i,
}));
const columns: DataTableColumn<Row>[] = [
  { key: "sku", header: "Mã hàng", cell: (row) => row.sku, rowHeader: true },
  { key: "qty", header: "Số lượng", cell: (row) => `SL ${row.qty}`, sortable: true },
];

beforeEach(() => {
  vi.spyOn(Element.prototype, "clientHeight", "get").mockReturnValue(ROW_H * 10);
  vi.spyOn(Element.prototype, "scrollHeight", "get").mockReturnValue(MANY.length * ROW_H);
});
afterEach(() => {
  vi.restoreAllMocks();
});

const ids = (container: HTMLElement) =>
  Array.from(
    container.querySelectorAll("tbody tr.ui-datatable__row th[scope=row]"),
    (th) => th.textContent ?? ""
  );

async function renderVirtual(element: ReactElement) {
  const { container, rerender } = render(element);
  await waitFor(() => {
    expect(container.querySelector(".ui-datatable__virtual-body")).not.toBeNull();
  });
  // Lần render thứ hai đưa phần tử cuộn cho virtualizer (lỗi có sẵn khi chunk đã nạp).
  rerender(cloneElement(element));
  expect(ids(container).length).toBeGreaterThan(10);
  return container;
}

function scrollTo(container: HTMLElement, rows: number) {
  const el = container.querySelector(".ui-datatable__scroll") as HTMLElement;
  el.scrollTop = rows * ROW_H;
  fireEvent.scroll(el);
}

const rowBoxes = (container: HTMLElement) =>
  Array.from(container.querySelectorAll("tbody [role=checkbox]"));
const allChecked = (container: HTMLElement, value: "true" | "false") => {
  const boxes = rowBoxes(container);
  expect(boxes.length).toBeGreaterThan(10);
  expect(new Set(boxes.map((b) => b.getAttribute("aria-checked")))).toEqual(new Set([value]));
};
const headerBox = () => screen.getByRole("checkbox", { name: "Chọn tất cả trang" });
const box = (sku: string) => screen.getByRole("checkbox", { name: `Chọn dòng ${sku}` });

function Selectable(props: Partial<DataTableProps<Row>>) {
  const [selection, setSelection] = useState<Set<string> | "allMatching">(() => new Set<string>());
  return (
    <>
      <button type="button" onClick={() => setSelection(new Set<string>())}>
        Xoá chọn ngoài bảng
      </button>
      <DataTable<Row>
        rows={MANY}
        columns={columns}
        rowKey={(row) => row.id}
        labels={labels}
        maxHeight={ROW_H * 10}
        selectable
        selection={selection}
        onSelectionChange={setSelection}
        {...props}
      />
    </>
  );
}

describe("W30-4b — bảng ảo hoá sau khi memo dòng (BR-08, D-660)", () => {
  it("TC-01 chọn tất cả / bỏ một / bỏ tất cả đúng ở mọi đoạn cuộn", async () => {
    const user = userEvent.setup();
    const container = await renderVirtual(<Selectable />);

    await user.click(headerBox());
    allChecked(container, "true");
    scrollTo(container, 150);
    allChecked(container, "true");

    await user.click(box("SP-152"));
    expect(box("SP-152").getAttribute("aria-checked")).toBe("false");
    expect(box("SP-153").getAttribute("aria-checked")).toBe("true");
    expect(headerBox().getAttribute("aria-checked")).toBe("mixed");

    await user.click(headerBox());
    allChecked(container, "true");
    await user.click(headerBox());
    allChecked(container, "false");
    scrollTo(container, 0);
    allChecked(container, "false");
  });

  it("TC-02 caller xoá selection từ ngoài bảng ⇒ dòng đang hiện đổi theo", async () => {
    const user = userEvent.setup();
    const container = await renderVirtual(<Selectable />);
    await user.click(box("SP-1"));
    expect(box("SP-1").getAttribute("aria-checked")).toBe("true");

    await user.click(screen.getByRole("button", { name: "Xoá chọn ngoài bảng" }));

    allChecked(container, "false");
    expect(container.querySelector("tbody tr[aria-selected]")).toBeNull();
  });

  it("TC-03 sắp xếp: thứ tự dòng đổi, lựa chọn đi theo mã, aria-rowindex theo vị trí", async () => {
    const user = userEvent.setup();
    function Sorted() {
      const [sort, setSort] = useState<DataTableSort | null>(null);
      const rows = sort?.direction === "asc" ? [...MANY].reverse() : MANY;
      return <Selectable rows={rows} sort={sort} onSortChange={setSort} />;
    }
    const container = await renderVirtual(<Sorted />);
    await user.click(box("SP-2"));

    await user.click(screen.getByRole("button", { name: "Sắp xếp tăng theo Số lượng" }));

    expect(ids(container)[0]).toBe("SP-299");
    expect(screen.queryByRole("checkbox", { name: "Chọn dòng SP-2" })).toBeNull();
    scrollTo(container, 300);
    expect(box("SP-2").getAttribute("aria-checked")).toBe("true");
    expect(box("SP-2").closest("tr")?.getAttribute("aria-rowindex")).toBe("299");
    expect(box("SP-3").getAttribute("aria-checked")).toBe("false");
    expect(container.querySelector("table")?.getAttribute("aria-rowcount")).toBe("301");
  });

  it("TC-04 ẩn cột (visibleColumns) ⇒ mọi dòng đang memo đều mất ô đó", async () => {
    const user = userEvent.setup();
    function Hidden() {
      const [visible, setVisible] = useState(["sku", "qty"]);
      return (
        <>
          <button type="button" onClick={() => setVisible(["sku"])}>
            Ẩn số lượng
          </button>
          <Selectable visibleColumns={visible} />
        </>
      );
    }
    const container = await renderVirtual(<Hidden />);
    scrollTo(container, 50);
    expect(screen.getByText("SL 55")).not.toBeNull();

    await user.click(screen.getByRole("button", { name: "Ẩn số lượng" }));

    expect(screen.queryByText(/^SL /)).toBeNull();
    scrollTo(container, 54);
    expect(screen.queryByText(/^SL /)).toBeNull();
  });

  it("TC-05 Enter/Space/chuột trên ô chọn không kích hoạt dòng; Enter trên dòng thì có", async () => {
    const user = userEvent.setup();
    const activate = vi.fn();
    const container = await renderVirtual(<Selectable onRowActivate={(row) => activate(row.sku)} />);
    scrollTo(container, 100);
    const checkbox = box("SP-101");

    await user.click(checkbox);
    expect(checkbox.getAttribute("aria-checked")).toBe("true");
    expect(document.activeElement).toBe(checkbox);
    await user.keyboard("{Enter}");
    expect(box("SP-101").getAttribute("aria-checked")).toBe("true");
    await user.keyboard(" ");
    expect(box("SP-101").getAttribute("aria-checked")).toBe("false");
    expect(document.activeElement).toBe(checkbox);
    expect(activate).not.toHaveBeenCalled();

    (checkbox.closest("tr") as HTMLElement).focus();
    await user.keyboard("{Enter}");
    expect(activate.mock.calls).toEqual([["SP-101"]]);
  });

  it("TC-06 grouped và bảng dưới ngưỡng: không aria-rowindex/rowcount, chọn vẫn chạy", async () => {
    const user = userEvent.setup();
    for (const extra of [
      { rows: MANY.slice(0, 20) },
      {
        rows: MANY.slice(0, 20),
        mode: "grouped" as const,
        groupBy: (row: Row) => ({ key: String(row.qty % 2), label: `Nhóm ${row.qty % 2}` }),
      },
    ]) {
      const { container, unmount } = render(<Selectable {...extra} />);
      expect(container.querySelector("[aria-rowindex], [aria-rowcount]")).toBeNull();
      expect(rowBoxes(container)).toHaveLength(20);
      await user.click(box("SP-4"));
      expect(box("SP-4").getAttribute("aria-checked")).toBe("true");
      expect(box("SP-5").getAttribute("aria-checked")).toBe("false");
      unmount();
    }
  });
});
