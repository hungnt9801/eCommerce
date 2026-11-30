import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { TreeSelect, type TreeSelectLabels } from "./TreeSelect";
import type { TreeNode } from "./TreeView";

const labels: TreeSelectLabels = {
  expand: (name) => `Mở rộng ${name}`,
  collapse: (name) => `Thu gọn ${name}`,
  loading: "Đang tải…",
  empty: "Chưa có danh mục",
  error: "Có lỗi xảy ra",
  retry: "Thử lại",
  placeholder: "Chọn danh mục",
  summary: (count) => `${count} mục đã chọn`,
  clear: "Xoá",
  confirm: "Xong",
  search: "Tìm danh mục",
};

const nodes: TreeNode[] = [
  {
    id: "drink",
    label: "Đồ uống",
    children: [
      { id: "coffee", label: "Cà phê" },
      { id: "tea", label: "Trà" },
    ],
  },
  {
    id: "cake",
    label: "Bánh ngọt",
    children: [
      { id: "bread", label: "Bánh mì" },
      { id: "cream", label: "Bánh kem" },
    ],
  },
  { id: "dry", label: "Thực phẩm khô" },
];

function treeitem(name: string): HTMLElement {
  const element = screen.getByText(name).closest('[role="treeitem"]');
  if (!element) throw new Error(`treeitem not found: ${name}`);
  return element as HTMLElement;
}

function renderSelect(
  props: Partial<Parameters<typeof TreeSelect>[0]> = {}
) {
  const onChange = props.onChange ?? vi.fn();
  const view = render(
    <TreeSelect
      nodes={nodes}
      value={[]}
      onChange={onChange}
      ariaLabel="Danh mục sản phẩm"
      labels={labels}
      {...props}
    />
  );
  return { ...view, onChange };
}

describe("TreeSelect", () => {
  it("shows the placeholder, selects in the popover and applies on Xong", async () => {
    const user = userEvent.setup();
    const { onChange } = renderSelect();

    const trigger = screen.getByRole("button", { name: "Chọn danh mục" });
    await user.click(trigger);
    expect(
      await screen.findByRole("tree", { name: "Danh mục sản phẩm" })
    ).toBeTruthy();

    await user.click(treeitem("Cà phê"));
    await user.click(screen.getByRole("button", { name: "Xong" }));

    expect(onChange).toHaveBeenCalledTimes(1);
    expect(onChange).toHaveBeenLastCalledWith(["coffee"]);
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  });

  it("summarises joined labels or a count past summaryLimit", () => {
    const { rerender } = render(
      <TreeSelect
        nodes={nodes}
        value={["coffee", "tea"]}
        onChange={() => {}}
        labels={labels}
      />
    );
    expect(screen.getByRole("button", { name: "Cà phê, Trà" })).toBeTruthy();

    rerender(
      <TreeSelect
        nodes={nodes}
        value={["coffee", "tea", "bread"]}
        onChange={() => {}}
        summaryLimit={2}
        labels={labels}
      />
    );
    expect(
      screen.getByRole("button", { name: "3 mục đã chọn" })
    ).toBeTruthy();
  });

  it("clears the value from the footer", async () => {
    const user = userEvent.setup();
    const { onChange } = renderSelect({ value: ["coffee"] });

    await user.click(screen.getByRole("button", { name: "Cà phê" }));
    await user.click(await screen.findByRole("button", { name: "Xoá" }));

    expect(onChange).toHaveBeenCalledWith([]);
  });

  it("filters the tree when searchable", async () => {
    const user = userEvent.setup();
    renderSelect({ searchable: true });

    await user.click(screen.getByRole("button", { name: "Chọn danh mục" }));
    const search = await screen.findByRole("searchbox", {
      name: "Tìm danh mục",
    });
    await user.type(search, "kem");

    await waitFor(() => expect(screen.getByText("Bánh kem")).toBeTruthy());
    expect(screen.queryByText("Cà phê")).toBeNull();
  });

  it("closes on Escape and returns focus to the trigger", async () => {
    const user = userEvent.setup();
    renderSelect();

    const trigger = screen.getByRole("button", { name: "Chọn danh mục" });
    await user.click(trigger);
    await screen.findByRole("dialog");

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("keeps loading, empty and error distinctly inside the popover", async () => {
    const user = userEvent.setup();
    const first = renderSelect({ loading: true });
    await user.click(screen.getByRole("button", { name: "Chọn danh mục" }));
    expect((await screen.findByRole("status")).textContent).toBe("Đang tải…");
    first.unmount();

    const second = renderSelect({ nodes: [] });
    await user.click(screen.getByRole("button", { name: "Chọn danh mục" }));
    expect(await screen.findByText("Chưa có danh mục")).toBeTruthy();
    second.unmount();

    renderSelect({ nodes: [], error: true, onRetry: () => {} });
    await user.click(screen.getByRole("button", { name: "Chọn danh mục" }));
    expect((await screen.findByRole("alert")).textContent).toContain(
      "Có lỗi xảy ra"
    );
  });

  it("has no axe violations in the light and dark themes", async () => {
    const user = userEvent.setup();
    const light = render(
      <div data-theme="light">
        <TreeSelect
          nodes={nodes}
          value={["coffee"]}
          onChange={() => {}}
          searchable
          labels={labels}
        />
      </div>
    );
    await user.click(screen.getByRole("button", { name: "Cà phê" }));
    await screen.findByRole("dialog");
    expect(await axe(document.body)).toHaveNoViolations();
    light.unmount();

    render(
      <div data-theme="dark">
        <TreeSelect
          nodes={nodes}
          value={["coffee"]}
          onChange={() => {}}
          searchable
          labels={labels}
        />
      </div>
    );
    await user.click(screen.getByRole("button", { name: "Cà phê" }));
    await screen.findByRole("dialog");
    expect(await axe(document.body)).toHaveNoViolations();
  });
});
