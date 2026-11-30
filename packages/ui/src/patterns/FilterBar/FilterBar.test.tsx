import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import {
  FilterBar,
  type FilterBarLabels,
  type SavedFilter,
} from "./FilterBar";
import { Input } from "../../primitives/Input/Input";
import type { UiStorage } from "../../lib/storage";

const labels: FilterBarLabels = {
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
  overwriteDescription: (name) =>
    `Đã có bộ lọc «${name}». Ghi đè bằng bộ lọc hiện tại?`,
  deleteTitle: "Xoá bộ lọc?",
  deleteDescription: (name) => `Bộ lọc «${name}» sẽ bị xoá khỏi máy này.`,
};

function memoryStorage(initial: Record<string, string> = {}): UiStorage & {
  data: Map<string, string>;
} {
  const data = new Map<string, string>(Object.entries(initial));
  return {
    data,
    getItem: (key) => data.get(key) ?? null,
    setItem: (key, value) => {
      data.set(key, value);
    },
  };
}

function renderBar(
  props: Partial<Parameters<typeof FilterBar>[0]> = {}
) {
  return render(
    <FilterBar labels={labels} {...props}>
      <Input name="q" aria-label="Tìm kiếm" />
    </FilterBar>
  );
}

const SAVED: SavedFilter[] = [
  { id: "f1", name: "Hàng sắp hết", filters: { q: "sap-het" } },
];

describe("FilterBar", () => {
  it("submits once on Enter with the pending value and never on typing", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    renderBar({ onSubmit });

    const input = screen.getByRole("textbox", { name: "Tìm kiếm" });
    await user.type(input, "ao thun");
    expect(onSubmit).not.toHaveBeenCalled();

    await user.keyboard("{Enter}");
    expect(onSubmit).toHaveBeenCalledTimes(1);
    expect(onSubmit).toHaveBeenCalledWith({ q: "ao thun" });
  });

  it("submits the pending value from the Lọc button", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    renderBar({ onSubmit });

    await user.type(screen.getByRole("textbox", { name: "Tìm kiếm" }), "abc");
    await user.click(screen.getByRole("button", { name: "Lọc" }));

    expect(onSubmit).toHaveBeenCalledTimes(1);
    expect(onSubmit).toHaveBeenCalledWith({ q: "abc" });
  });

  it("shows the applied count and only offers reset while filters are applied", async () => {
    const user = userEvent.setup();
    const onReset = vi.fn();
    const { rerender } = renderBar({ appliedCount: 0, onReset });

    expect(screen.queryByText("0 điều kiện")).toBeNull();
    expect(screen.queryByRole("button", { name: "Xoá lọc" })).toBeNull();

    rerender(
      <FilterBar labels={labels} appliedCount={3} onReset={onReset}>
        <Input name="q" aria-label="Tìm kiếm" />
      </FilterBar>
    );
    expect(screen.getByText("3 điều kiện")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Xoá lọc" }));
    expect(onReset).toHaveBeenCalledTimes(1);
  });

  it("saves the current pending filters via the naming Dialog", async () => {
    const user = userEvent.setup();
    const onSaveFilter = vi.fn();
    const storage = memoryStorage();
    renderBar({
      onSubmit: vi.fn(),
      onSaveFilter,
      storageKey: "nh:filters:v2:demo:products",
      storage,
    });

    await user.type(screen.getByRole("textbox", { name: "Tìm kiếm" }), "abc");
    await user.click(screen.getByRole("button", { name: "Lưu bộ lọc" }));
    await user.click(
      screen.getByRole("menuitem", { name: "Lưu bộ lọc hiện tại" })
    );

    const dialog = await screen.findByRole("dialog");
    await user.type(
      within(dialog).getByRole("textbox", { name: "Tên bộ lọc" }),
      "Bộ lọc A"
    );
    await user.click(within(dialog).getByRole("button", { name: "Lưu" }));

    await waitFor(() =>
      expect(onSaveFilter).toHaveBeenCalledWith("Bộ lọc A", { q: "abc" })
    );
    const stored = JSON.parse(
      storage.data.get("nh:filters:v2:demo:products") ?? "[]"
    );
    expect(stored).toHaveLength(1);
    expect(stored[0]).toMatchObject({ name: "Bộ lọc A", filters: { q: "abc" } });
  });

  it("applies and deletes caller-provided saved filters", async () => {
    const user = userEvent.setup();
    const onApplySaved = vi.fn();
    const onDeleteSaved = vi.fn();
    renderBar({ savedFilters: SAVED, onApplySaved, onDeleteSaved });

    await user.click(screen.getByRole("button", { name: "Lưu bộ lọc" }));
    await user.click(
      screen.getByRole("menuitem", { name: "Áp dụng «Hàng sắp hết»" })
    );
    expect(onApplySaved).toHaveBeenCalledWith({ q: "sap-het" });

    await user.click(screen.getByRole("button", { name: "Lưu bộ lọc" }));
    await user.click(
      screen.getByRole("menuitem", { name: "Xoá «Hàng sắp hết»" })
    );

    const alert = await screen.findByRole("alertdialog");
    expect(within(alert).getByText("Xoá bộ lọc?")).toBeTruthy();
    await user.click(within(alert).getByRole("button", { name: "Lưu" }));
    expect(onDeleteSaved).toHaveBeenCalledWith("f1");
  });

  it("asks for confirmation before overwriting a same-named filter", async () => {
    const user = userEvent.setup();
    const onSaveFilter = vi.fn();
    renderBar({ savedFilters: SAVED, onSaveFilter });

    await user.click(screen.getByRole("button", { name: "Lưu bộ lọc" }));
    await user.click(
      screen.getByRole("menuitem", { name: "Lưu bộ lọc hiện tại" })
    );
    const dialog = await screen.findByRole("dialog");
    await user.type(
      within(dialog).getByRole("textbox", { name: "Tên bộ lọc" }),
      "Hàng sắp hết"
    );
    await user.click(within(dialog).getByRole("button", { name: "Lưu" }));

    const alert = await screen.findByRole("alertdialog");
    expect(within(alert).getByText("Ghi đè bộ lọc?")).toBeTruthy();
    expect(onSaveFilter).not.toHaveBeenCalled();

    await user.click(within(alert).getByRole("button", { name: "Lưu" }));
    expect(onSaveFilter).toHaveBeenCalledWith("Hàng sắp hết", { q: "" });
  });

  it("closes the naming Dialog with Escape and keeps the form inert", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    renderBar({ onSubmit });

    await user.click(screen.getByRole("button", { name: "Lưu bộ lọc" }));
    await user.click(
      screen.getByRole("menuitem", { name: "Lưu bộ lọc hiện tại" })
    );
    expect(await screen.findByRole("dialog")).toBeTruthy();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("renders the no-JS form fallback with method and action", () => {
    const { container } = renderBar({
      asForm: true,
      action: "/products",
      method: "get",
    });
    const form = container.querySelector("form");
    expect(form?.getAttribute("method")).toBe("get");
    expect(form?.getAttribute("action")).toBe("/products");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <FilterBar labels={labels} appliedCount={2} savedFilters={SAVED}>
            <Input name="q" aria-label="Tìm kiếm" />
          </FilterBar>
        </div>
        <div data-theme="dark">
          <FilterBar labels={labels}>
            <Input name="q" aria-label="Tìm kiếm" />
          </FilterBar>
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
