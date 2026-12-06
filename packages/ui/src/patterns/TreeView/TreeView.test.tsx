import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import {
  TreeView,
  type TreeNode,
  type TreeViewLabels,
} from "./TreeView";

const labels: TreeViewLabels = {
  expand: (name) => `Mở rộng ${name}`,
  collapse: (name) => `Thu gọn ${name}`,
  loading: "Đang tải…",
  empty: "Chưa có danh mục",
  error: "Có lỗi xảy ra",
  retry: "Thử lại",
};

const nodes: TreeNode[] = [
  {
    id: "a",
    label: "Alpha",
    children: [
      {
        id: "a1",
        label: "Alpine",
        children: [{ id: "a1x", label: "A1X" }],
      },
      { id: "a2", label: "Amber" },
    ],
  },
  { id: "b", label: "Beta" },
  {
    id: "c",
    label: "Charlie",
    children: [{ id: "c1", label: "C1" }],
  },
];

function item(name: string): HTMLElement {
  const element = screen.getByText(name).closest('[role="treeitem"]');
  if (!element) throw new Error(`treeitem not found: ${name}`);
  return element as HTMLElement;
}

function renderTree(
  props: Partial<Parameters<typeof TreeView>[0]> = {}
) {
  return render(
    <TreeView
      nodes={nodes}
      ariaLabel="Danh mục sản phẩm"
      labels={labels}
      {...props}
    />
  );
}

describe("TreeView", () => {
  it("renders an accessible tree with levels and expansion state", () => {
    renderTree();
    expect(
      screen.getByRole("tree", { name: "Danh mục sản phẩm" })
    ).toBeTruthy();

    expect(item("Alpha").getAttribute("aria-level")).toBe("1");
    expect(item("Alpha").getAttribute("aria-expanded")).toBe("true");
    expect(item("Alpine").getAttribute("aria-level")).toBe("2");
    expect(item("Alpine").getAttribute("aria-expanded")).toBe("false");
    expect(item("Beta").getAttribute("aria-expanded")).toBeNull();
    expect(item("Alpha").getAttribute("aria-selected")).toBe("false");
  });

  it("moves with ArrowUp/ArrowDown/Home/End", async () => {
    const user = userEvent.setup();
    renderTree();
    item("Alpha").focus();

    await user.keyboard("{ArrowDown}");
    await waitFor(() =>
      expect(document.activeElement).toBe(item("Alpine"))
    );

    await user.keyboard("{ArrowUp}");
    await waitFor(() => expect(document.activeElement).toBe(item("Alpha")));

    await user.keyboard("{End}");
    await waitFor(() => expect(document.activeElement).toBe(item("C1")));

    await user.keyboard("{Home}");
    await waitFor(() => expect(document.activeElement).toBe(item("Alpha")));
  });

  it("opens and enters with ArrowRight, closes and returns with ArrowLeft", async () => {
    const user = userEvent.setup();
    renderTree();
    item("Alpine").focus();

    await user.keyboard("{ArrowRight}");
    await waitFor(() =>
      expect(item("Alpine").getAttribute("aria-expanded")).toBe("true")
    );

    await user.keyboard("{ArrowRight}");
    await waitFor(() => expect(document.activeElement).toBe(item("A1X")));

    await user.keyboard("{ArrowLeft}");
    await waitFor(() => expect(document.activeElement).toBe(item("Alpine")));

    await user.keyboard("{ArrowLeft}");
    await waitFor(() =>
      expect(item("Alpine").getAttribute("aria-expanded")).toBe("false")
    );

    await user.keyboard("{ArrowLeft}");
    await waitFor(() => expect(document.activeElement).toBe(item("Alpha")));
  });

  it("opens every sibling with *", async () => {
    const user = userEvent.setup();
    renderTree();
    item("Alpine").focus();

    await user.keyboard("*");
    await waitFor(() =>
      expect(item("Alpine").getAttribute("aria-expanded")).toBe("true")
    );
    expect(screen.getByText("A1X")).toBeTruthy();
  });

  it("jumps by typed letters", async () => {
    const user = userEvent.setup();
    renderTree();
    item("Alpha").focus();

    await user.keyboard("b");
    await waitFor(() => expect(document.activeElement).toBe(item("Beta")));
  });

  it("selects with Enter in single mode", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    renderTree({ onSelectionChange });

    item("Alpha").focus();
    await user.keyboard("{Enter}");
    expect(onSelectionChange).toHaveBeenLastCalledWith(["a"]);

    item("Beta").focus();
    await user.keyboard("{Enter}");
    expect(onSelectionChange).toHaveBeenLastCalledWith(["b"]);
  });

  it("toggles multiple selection with Space and removes with Ctrl+Space", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    renderTree({ selectionMode: "multiple", onSelectionChange });

    item("Alpha").focus();
    await user.keyboard(" ");
    expect(onSelectionChange).toHaveBeenLastCalledWith(["a"]);

    item("Beta").focus();
    await user.keyboard(" ");
    expect(onSelectionChange).toHaveBeenLastCalledWith(["a", "b"]);

    await user.keyboard("{Control>} {/Control}");
    expect(onSelectionChange).toHaveBeenLastCalledWith(["a"]);
  });

  it("uses aria-checked instead of aria-selected when checkable", async () => {
    const user = userEvent.setup();
    renderTree({ selectionMode: "multiple", checkable: true });

    expect(item("Alpha").getAttribute("aria-selected")).toBeNull();
    expect(item("Alpha").getAttribute("aria-checked")).toBe("false");

    item("Alpha").focus();
    await user.keyboard(" ");
    await waitFor(() =>
      expect(item("Alpha").getAttribute("aria-checked")).toBe("true")
    );
  });

  it("never exposes selection attributes in selectionMode=none", () => {
    renderTree({ selectionMode: "none" });
    expect(item("Alpha").getAttribute("aria-selected")).toBeNull();
    expect(item("Alpha").getAttribute("aria-checked")).toBeNull();
  });

  it("loads async children with a spinner and aria-busy", async () => {
    const user = userEvent.setup();
    let resolveChildren: (children: TreeNode[]) => void = () => {};
    const loadChildren = vi.fn(
      () =>
        new Promise<TreeNode[]>((resolve) => {
          resolveChildren = resolve;
        })
    );

    const { container } = render(
      <TreeView
        nodes={[{ id: "root", label: "Root", hasChildren: true }]}
        defaultExpanded={[]}
        loadChildren={loadChildren}
        labels={labels}
        ariaLabel="Async tree"
      />
    );

    const root = item("Root");
    root.focus();
    await user.keyboard("{ArrowRight}");

    await waitFor(() => expect(loadChildren).toHaveBeenCalledWith("root"));
    expect(root.getAttribute("aria-busy")).toBe("true");
    expect(container.querySelector(".ui-spinner")).not.toBeNull();

    await act(async () => {
      resolveChildren([{ id: "root-1", label: "Loaded child" }]);
      await Promise.resolve();
    });

    await waitFor(() => expect(screen.getByText("Loaded child")).toBeTruthy());
    await waitFor(() => expect(item("Root").getAttribute("aria-busy")).toBeNull());
  });

  it("renders three distinct loading / empty / error states", () => {
    const { container, rerender } = render(
      <TreeView nodes={[]} loading labels={labels} />
    );
    expect(screen.getByRole("status").textContent).toBe("Đang tải…");
    expect(container.querySelectorAll(".ui-skeleton")).toHaveLength(3);
    expect(container.querySelector(".ui-tree-view")?.getAttribute("aria-busy")).toBe(
      "true"
    );

    rerender(<TreeView nodes={[]} labels={labels} />);
    expect(screen.getByText("Chưa có danh mục")).toBeTruthy();

    rerender(
      <TreeView nodes={[]} error onRetry={() => {}} labels={labels} />
    );
    expect(screen.getByRole("alert").textContent).toContain("Có lỗi xảy ra");
    expect(screen.getByRole("button", { name: "Thử lại" })).toBeTruthy();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <TreeView
            nodes={nodes}
            selected={["a1"]}
            ariaLabel="Danh mục sáng"
            labels={labels}
          />
        </div>
        <div data-theme="dark">
          <TreeView
            nodes={nodes}
            selectionMode="multiple"
            checkable
            selected={["a", "b"]}
            ariaLabel="Danh mục tối"
            labels={labels}
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
