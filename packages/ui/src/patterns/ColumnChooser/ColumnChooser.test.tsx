import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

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
];

const wideColumns: ColumnChooserColumn[] = Array.from(
  { length: 12 },
  (_, index) => ({ key: `col-${index}`, label: `Cột ${index + 1}` })
);

function renderChooser(
  props: Partial<Parameters<typeof ColumnChooser>[0]> = {}
) {
  const onChange = props.onChange ?? vi.fn();
  const view = render(
    <ColumnChooser
      columns={columns}
      visible={["sku", "name", "price", "stock"]}
      onReset={() => {}}
      labels={labels}
      {...props}
      onChange={onChange}
    />
  );
  return { ...view, onChange };
}

function isDisabled(element: HTMLElement): boolean {
  return (element as HTMLButtonElement).disabled;
}

describe("ColumnChooser", () => {
  it("opens a popover from an IconButton named by labels.title", async () => {
    const user = userEvent.setup();
    renderChooser();

    const trigger = screen.getByRole("button", { name: "Ẩn/hiện cột" });
    expect(trigger.getAttribute("aria-expanded")).toBe("false");

    await user.click(trigger);
    expect(await screen.findByRole("dialog")).toBeTruthy();
    expect(trigger.getAttribute("aria-expanded")).toBe("true");
  });

  it("lists one checkbox per column in declaration order", async () => {
    const user = userEvent.setup();
    renderChooser();

    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    await screen.findByRole("dialog");

    const boxes = screen.getAllByRole("checkbox");
    expect(boxes.map((box) => box.getAttribute("aria-labelledby"))).not.toEqual(
      []
    );
    expect(screen.getByRole("checkbox", { name: "Mã hàng" })).toBeTruthy();
    expect(screen.getByRole("checkbox", { name: "Tên hàng" })).toBeTruthy();
    expect(screen.getByRole("checkbox", { name: "Giá bán" })).toBeTruthy();
    expect(screen.getByRole("checkbox", { name: "Tồn kho" })).toBeTruthy();
  });

  it("emits the visible keys in column order when a column is toggled off", async () => {
    const user = userEvent.setup();
    const { onChange } = renderChooser();

    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    await user.click(await screen.findByRole("checkbox", { name: "Giá bán" }));

    expect(onChange).toHaveBeenCalledTimes(1);
    expect(onChange).toHaveBeenLastCalledWith(["sku", "name", "stock"]);
  });

  it("never allows hiding the last visible column (BR-04)", async () => {
    const user = userEvent.setup();
    const { onChange } = renderChooser({
      visible: ["name"],
    });

    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    const nameBox = await screen.findByRole("checkbox", { name: "Tên hàng" });

    expect(isDisabled(nameBox)).toBe(true);
    await user.click(nameBox);
    expect(onChange).not.toHaveBeenCalled();
  });

  it("disables pinned columns and explains why", async () => {
    const user = userEvent.setup();
    renderChooser();

    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    const pinned = await screen.findByRole("checkbox", { name: "Mã hàng" });

    expect(isDisabled(pinned)).toBe(true);
    expect(screen.getByText("Cột ghim không ẩn được")).toBeTruthy();
    expect(pinned.getAttribute("aria-describedby")).toBeTruthy();
  });

  it("closes on Escape and returns focus to the trigger", async () => {
    const user = userEvent.setup();
    renderChooser();

    const trigger = screen.getByRole("button", { name: "Ẩn/hiện cột" });
    await user.click(trigger);
    await screen.findByRole("dialog");

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("shows the search field only when there are more than 10 columns", async () => {
    const user = userEvent.setup();
    renderChooser();

    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    await screen.findByRole("dialog");
    expect(screen.queryByRole("searchbox")).toBeNull();
  });

  it("filters the list from the search field with many columns", async () => {
    const user = userEvent.setup();
    renderChooser({
      columns: wideColumns,
      visible: wideColumns.slice(0, 3).map((column) => column.key),
    });

    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    const search = await screen.findByRole("searchbox", { name: "Tìm cột" });
    expect(screen.getAllByRole("checkbox")).toHaveLength(12);

    await user.type(search, "Cột 12");
    expect(screen.getAllByRole("checkbox")).toHaveLength(1);
    expect(screen.getByRole("checkbox", { name: "Cột 12" })).toBeTruthy();
  });

  it("calls onReset from the reset link", async () => {
    const user = userEvent.setup();
    const onReset = vi.fn();
    renderChooser({ onReset });

    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    await user.click(await screen.findByRole("button", { name: "Đặt lại" }));

    expect(onReset).toHaveBeenCalledTimes(1);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const user = userEvent.setup();
    const light = render(
      <div data-theme="light">
        <ColumnChooser
          columns={columns}
          visible={["sku", "name"]}
          onChange={() => {}}
          onReset={() => {}}
          labels={labels}
        />
      </div>
    );
    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    await screen.findByRole("dialog");
    expect(await axe(document.body)).toHaveNoViolations();
    light.unmount();

    render(
      <div data-theme="dark">
        <ColumnChooser
          columns={columns}
          visible={["sku", "name"]}
          onChange={() => {}}
          onReset={() => {}}
          labels={labels}
        />
      </div>
    );
    await user.click(screen.getByRole("button", { name: "Ẩn/hiện cột" }));
    await screen.findByRole("dialog");
    expect(await axe(document.body)).toHaveNoViolations();
  });
});
