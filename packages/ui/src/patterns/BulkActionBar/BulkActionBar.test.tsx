import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import {
  BulkActionBar,
  type BulkAction,
  type BulkActionBarLabels,
} from "./BulkActionBar";

const labels: BulkActionBarLabels = {
  selected: (count) => `Đã chọn ${count}`,
  selectedRegion: "Thao tác hàng loạt",
  clear: "Bỏ chọn",
  running: "Đang xử lý…",
  success: (count) => `${count} thành công`,
  skipped: (count) => `${count} bỏ qua`,
  failed: (count) => `${count} lỗi`,
  actionsMenu: "Thao tác",
};

const confirmDelete = {
  title: "Xoá hàng loạt?",
  description: "Các dòng đã chọn sẽ bị xoá.",
  confirm: "Xoá",
  cancel: "Huỷ",
};

function makeActions(onSelect: () => void, onDelete: () => void): BulkAction[] {
  return [
    { key: "approve", label: "Duyệt", onSelect },
    { key: "email", label: "Gửi email", onSelect: () => {} },
    {
      key: "delete",
      label: "Xoá",
      tone: "danger",
      confirm: confirmDelete,
      onSelect: onDelete,
    },
  ];
}

function renderBar(props: Partial<Parameters<typeof BulkActionBar>[0]> = {}) {
  return render(
    <BulkActionBar
      selectedCount={24}
      onClear={() => {}}
      actions={makeActions(() => {}, () => {})}
      labels={labels}
      {...props}
    />
  );
}

describe("BulkActionBar", () => {
  it("renders nothing when selectedCount is zero (BR-14)", () => {
    const { container } = render(
      <BulkActionBar selectedCount={0} onClear={() => {}} labels={labels} />
    );

    expect(container.firstChild).toBeNull();
  });

  it("shows the count, clear button and actions when a selection exists", () => {
    renderBar();

    const region = screen.getByRole("region", { name: "Thao tác hàng loạt" });
    expect(region).toBeTruthy();
    expect(screen.getByText("Đã chọn 24")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Bỏ chọn" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Duyệt" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Thao tác" })).toBeTruthy();
  });

  it("calls onClear from the clear button", async () => {
    const user = userEvent.setup();
    const onClear = vi.fn();
    renderBar({ onClear });

    await user.click(screen.getByRole("button", { name: "Bỏ chọn" }));
    expect(onClear).toHaveBeenCalledTimes(1);
  });

  it("clears the selection on Escape while the bar has focus", async () => {
    const user = userEvent.setup();
    const onClear = vi.fn();
    renderBar({ onClear });

    screen.getByRole("button", { name: "Duyệt" }).focus();
    await user.keyboard("{Escape}");

    expect(onClear).toHaveBeenCalledTimes(1);
  });

  it("fires a synchronous action only once on a double click (F7)", async () => {
    const user = userEvent.setup();
    const onSelect = vi.fn();
    renderBar({ actions: makeActions(onSelect, () => {}) });

    await user.dblClick(screen.getByRole("button", { name: "Duyệt" }));

    expect(onSelect).toHaveBeenCalledTimes(1);
  });

  it("guards a destructive action behind AlertDialog and runs it once", async () => {
    const user = userEvent.setup();
    const onDelete = vi.fn();
    renderBar({ actions: makeActions(() => {}, onDelete) });

    await user.click(screen.getByRole("button", { name: "Thao tác" }));
    await user.click(screen.getByRole("menuitem", { name: "Xoá" }));

    const dialog = await screen.findByRole("alertdialog");
    expect(within(dialog).getByText("Xoá hàng loạt?")).toBeTruthy();
    expect(onDelete).not.toHaveBeenCalled();

    await user.click(within(dialog).getByRole("button", { name: "Xoá" }));
    expect(onDelete).toHaveBeenCalledTimes(1);
  });

  it("disables every control and marks aria-busy while running", () => {
    renderBar({ running: true });

    const region = screen.getByRole("region", { name: "Thao tác hàng loạt" });
    expect(region.getAttribute("aria-busy")).toBe("true");
    expect(
      (screen.getByRole("button", { name: "Bỏ chọn" }) as HTMLButtonElement)
        .disabled
    ).toBe(true);
    expect(
      (screen.getByRole("button", { name: "Đang xử lý…" }) as HTMLButtonElement)
        .disabled
    ).toBe(true);
    expect(
      (screen.getByRole("button", { name: "Thao tác" }) as HTMLButtonElement)
        .disabled
    ).toBe(true);
  });

  it("renders the three result groups as separate items", () => {
    renderBar({ result: { success: 18, skipped: 4, failed: 2 } });

    expect(screen.getByText("18 thành công")).toBeTruthy();
    expect(screen.getByText("4 bỏ qua")).toBeTruthy();
    expect(screen.getByText("2 lỗi")).toBeTruthy();
    expect(screen.getAllByRole("listitem")).toHaveLength(3);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <BulkActionBar
            selectedCount={12}
            onClear={() => {}}
            actions={makeActions(() => {}, () => {})}
            result={{ success: 8, skipped: 3, failed: 1 }}
            labels={labels}
          />
        </div>
        <div data-theme="dark">
          <BulkActionBar
            selectedCount={12}
            onClear={() => {}}
            actions={makeActions(() => {}, () => {})}
            result={{ success: 8, skipped: 3, failed: 1 }}
            labels={{ ...labels, selectedRegion: "Thao tác hàng loạt (tối)" }}
          />
        </div>
      </div>
    );

    expect(await axe(container)).toHaveNoViolations();
  });
});
