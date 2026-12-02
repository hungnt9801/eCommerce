import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import {
  EditableGrid,
  type EditableGridColumn,
  type EditableGridLabels,
} from "./EditableGrid";

interface Line {
  id: string;
  name: string;
  qty: string;
  price: string;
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
  { key: "name", header: "Sản phẩm", type: "text" },
  { key: "qty", header: "Số lượng", type: "quantity" },
  { key: "price", header: "Đơn giá", type: "money" },
];

const ROWS: Line[] = [
  { id: "line-1", name: "Áo thun", qty: "2", price: "149000" },
  { id: "line-2", name: "Quần jean", qty: "1", price: "399000" },
  { id: "line-3", name: "Giày", qty: "3", price: "640000" },
];

function renderGrid(
  props: Partial<Parameters<typeof EditableGrid<Line>>[0]> = {}
) {
  return render(
    <EditableGrid<Line>
      rows={ROWS}
      columns={columns}
      labels={labels}
      lineKey={(row) => row.id}
      rowLabel={(row, n) => `${n} — ${row.name}`}
      {...props}
    />
  );
}

const qtyInput = (rowNumber: number, rowName: string) =>
  screen.getByRole("textbox", {
    name: `Số lượng, dòng ${rowNumber} — ${rowName}`,
  });

describe("EditableGrid", () => {
  it("labels every editable cell with column and row", () => {
    // Áo thun is the second line here so the label matches the §3.9 example.
    renderGrid({ rows: [ROWS[1], ROWS[0], ROWS[2]] });
    expect(
      screen.getByRole("textbox", { name: "Số lượng, dòng 2 — Áo thun" })
    ).not.toBeNull();
    expect(
      screen.getByRole("textbox", { name: "Đơn giá, dòng 1 — Quần jean" })
    ).not.toBeNull();
  });

  it("keeps the raw string on change and right-aligns numeric inputs", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    renderGrid({ onChange });

    const qty = qtyInput(1, "Áo thun") as HTMLInputElement;
    await user.clear(qty);
    await user.type(qty, "1,5");

    expect(onChange).toHaveBeenLastCalledWith("line-1", "qty", "1,5");
    expect(qty.classList.contains("ui-editable-grid__input--numeric")).toBe(
      true
    );
  });

  it("moves Enter down the same column and adds a row on the last line", async () => {
    const user = userEvent.setup();
    const onAddRow = vi.fn();
    renderGrid({ onAddRow });

    qtyInput(1, "Áo thun").focus();
    await user.keyboard("{Enter}");
    expect(document.activeElement).toBe(qtyInput(2, "Quần jean"));

    qtyInput(3, "Giày").focus();
    await user.keyboard("{Enter}");
    expect(onAddRow).toHaveBeenCalledTimes(1);
  });

  it("moves ArrowUp/ArrowDown by row in the same column", async () => {
    const user = userEvent.setup();
    renderGrid();

    qtyInput(2, "Quần jean").focus();
    await user.keyboard("{ArrowDown}");
    expect(document.activeElement).toBe(qtyInput(3, "Giày"));
    await user.keyboard("{ArrowUp}");
    expect(document.activeElement).toBe(qtyInput(2, "Quần jean"));
  });

  it("tabs through cells in DOM order", async () => {
    const user = userEvent.setup();
    renderGrid();
    qtyInput(1, "Áo thun").focus();
    await user.tab();
    expect(document.activeElement).toBe(
      screen.getByRole("textbox", { name: "Đơn giá, dòng 1 — Áo thun" })
    );
  });

  it("restores the cell value on Escape", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    renderGrid({ onChange });
    const qty = qtyInput(1, "Áo thun") as HTMLInputElement;

    await user.type(qty, "9");
    await user.keyboard("{Escape}");

    expect(onChange).toHaveBeenLastCalledWith("line-1", "qty", "2");
    expect(qty.value).toBe("2");
  });

  it("marks an invalid cell with aria-invalid and an error message", () => {
    const invalidColumns = columns.map((column) =>
      column.key === "qty"
        ? { ...column, invalid: (value: string) => value === "0" }
        : column
    );
    renderGrid({
      columns: invalidColumns,
      rows: [{ ...ROWS[0], qty: "0" }, ROWS[1]],
    });

    const qty = qtyInput(1, "Áo thun");
    expect(qty.getAttribute("aria-invalid")).toBe("true");
    expect(screen.getByText("Giá trị không hợp lệ")).not.toBeNull();
  });

  it("renders display text and no inputs in read-only mode", () => {
    renderGrid({ readOnly: true });
    expect(screen.queryAllByRole("textbox")).toHaveLength(0);
    expect(screen.queryByRole("button", { name: "Thêm dòng" })).toBeNull();
    expect(screen.getByText("399000")).not.toBeNull();
  });

  it("renders caller totals in tfoot and never an empty footer", () => {
    const { rerender } = renderGrid({
      totals: { price: "1.188.000" },
    });
    const footer = screen.getByText("Tổng").closest("tfoot");
    expect(footer).not.toBeNull();
    expect(
      within(footer as HTMLElement).getByText("1.188.000")
    ).not.toBeNull();

    rerender(
      <EditableGrid<Line>
        rows={ROWS}
        columns={columns}
        labels={labels}
        lineKey={(row) => row.id}
      />
    );
    expect(screen.queryByText("Tổng")).toBeNull();
  });

  it("adds and deletes rows through the caller with stable line keys", async () => {
    const user = userEvent.setup();
    const onAddRow = vi.fn();
    const onDeleteRow = vi.fn();
    renderGrid({ onAddRow, onDeleteRow });

    await user.click(screen.getByRole("button", { name: "Thêm dòng" }));
    expect(onAddRow).toHaveBeenCalledTimes(1);

    await user.click(screen.getByRole("button", { name: "Xoá dòng 1" }));
    expect(onDeleteRow).toHaveBeenCalledWith("line-1");
  });

  it("disables delete at minRows with a hint", () => {
    renderGrid({ rows: [ROWS[0]], minRows: 1, onDeleteRow: vi.fn() });
    const remove = screen.getByRole("button", { name: "Xoá dòng 1" });
    expect((remove as HTMLButtonElement).disabled).toBe(true);
    expect(remove.getAttribute("title")).toBe("Phải còn ít nhất 1 dòng");
  });

  it("renders loading and error states distinctly", async () => {
    const user = userEvent.setup();
    const onRetry = vi.fn();
    const { container, rerender } = renderGrid({ rows: [], loading: true });

    expect(screen.getByRole("status").textContent).toContain("Đang tải…");
    expect(
      container
        .querySelector(".ui-editable-grid__scroll")
        ?.getAttribute("aria-busy")
    ).toBe("true");

    rerender(
      <EditableGrid<Line>
        rows={[]}
        columns={columns}
        labels={labels}
        lineKey={(row) => row.id}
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

  it("renders the row-number column by default with no caller row attributes", () => {
    const { container } = renderGrid();

    expect(
      screen.getByRole("columnheader", { name: "STT" })
    ).not.toBeNull();
    expect(container.querySelectorAll("tbody tr")).toHaveLength(3);
    expect(container.querySelector("[data-pos-dong]")).toBeNull();
  });

  it("drops the row-number column but still passes 1-based numbers to rowProps", () => {
    const rowProps = vi.fn((row: Line, rowNumber: number) => ({
      "data-row": `${row.id}:${rowNumber}`,
    }));
    const { container } = renderGrid({ showRowNumber: false, rowProps });

    expect(screen.queryByRole("columnheader", { name: "STT" })).toBeNull();
    const rows = Array.from(container.querySelectorAll("tbody tr"));
    expect(rows).toHaveLength(3);
    rows.forEach((row) => {
      expect(row.querySelectorAll("td")).toHaveLength(columns.length);
    });
    expect(rowProps.mock.calls.map(([, rowNumber]) => rowNumber)).toEqual([
      1, 2, 3,
    ]);
  });

  it("spreads rowProps on every data row (class merged) and never on tfoot", () => {
    const { container } = renderGrid({
      totals: { price: "1.188.000" },
      onDeleteRow: vi.fn(),
      rowProps: (row) => ({
        "data-pos-dong": row.id,
        className: "pos-line",
      }),
    });

    const rows = Array.from(container.querySelectorAll("tbody tr"));
    expect(rows.map((row) => row.getAttribute("data-pos-dong"))).toEqual([
      "line-1",
      "line-2",
      "line-3",
    ]);
    rows.forEach((row) => {
      expect(row.classList.contains("ui-editable-grid__row")).toBe(true);
      expect(row.classList.contains("pos-line")).toBe(true);
    });

    const footer = container.querySelector("tfoot tr");
    expect(footer).not.toBeNull();
    expect(footer?.hasAttribute("data-pos-dong")).toBe(false);
    expect(footer?.classList.contains("pos-line")).toBe(false);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <EditableGrid<Line>
            rows={ROWS}
            columns={columns}
            labels={labels}
            lineKey={(row) => row.id}
            rowLabel={(row) => row.name}
            totals={{ price: "1.188.000" }}
            onDeleteRow={vi.fn()}
          />
        </div>
        <div data-theme="dark">
          <EditableGrid<Line>
            rows={ROWS}
            columns={columns}
            labels={labels}
            lineKey={(row) => row.id}
            rowLabel={(row) => row.name}
            totals={{ price: "1.188.000" }}
            onDeleteRow={vi.fn()}
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
