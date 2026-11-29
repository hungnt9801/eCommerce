import { useState } from "react";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Combobox, type ComboboxItem } from "./Combobox";

const items: ComboboxItem[] = [
  { value: "tao", label: "Táo" },
  { value: "cam", label: "Cam" },
  { value: "xoai", label: "Xoài" },
];

const labels = { empty: "Không tìm thấy sản phẩm", clear: "Xoá" };

function Single({ onChange }: { onChange?: (value: string | null) => void }) {
  const [value, setValue] = useState<string | null>(null);
  return (
    <Combobox
      items={items}
      labels={labels}
      placeholder="Chọn sản phẩm"
      ariaLabel="Chọn sản phẩm"
      value={value}
      onValueChange={(next) => {
        const single = typeof next === "string" ? next : null;
        setValue(single);
        onChange?.(single);
      }}
    />
  );
}

function popup(input: HTMLElement): HTMLElement {
  return input.closest(".ui-popover") as HTMLElement;
}

describe("Combobox", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const user = userEvent.setup();
    render(<Single />);

    await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
    const input = await screen.findByRole("combobox");
    await screen.findByRole("listbox");

    const results = await axe(popup(input));
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const user = userEvent.setup();
    render(<Single />);

    await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
    const input = await screen.findByRole("combobox");
    await screen.findByRole("listbox");

    const results = await axe(popup(input));
    expect(results).toHaveNoViolations();
  });

  it("bàn phím: gõ lọc, ArrowDown + Enter chọn, đóng popup", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(<Single onChange={onChange} />);

    await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
    const input = await screen.findByRole("combobox");

    await user.type(input, "cam");
    await user.keyboard("{ArrowDown}{Enter}");

    expect(onChange).toHaveBeenCalledWith("cam");
    await waitFor(() => expect(screen.queryByRole("listbox")).toBeNull());
  });

  it("Esc đóng và trả focus về trigger (BR-09)", async () => {
    const user = userEvent.setup();
    render(<Single />);
    const trigger = screen.getByRole("button", { name: "Chọn sản phẩm" });

    await user.click(trigger);
    await screen.findByRole("combobox");

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("listbox")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("focus trap: Tab không thoát khỏi popup khi mở", async () => {
    const user = userEvent.setup();
    render(<Single />);

    await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
    const input = await screen.findByRole("combobox");
    const panel = popup(input);

    for (let index = 0; index < 4; index += 1) {
      await user.tab();
      expect(panel.contains(document.activeElement)).toBe(true);
    }
  });

  it("rỗng hiển thị labels.empty, loading hiển thị labels.loading (rỗng ≠ lỗi)", async () => {
    const user = userEvent.setup();
    const { unmount } = render(
      <Combobox
        items={[]}
        labels={labels}
        placeholder="Chọn sản phẩm"
        ariaLabel="Chọn sản phẩm"
        value={null}
      />
    );
    await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
    expect(await screen.findByText("Không tìm thấy sản phẩm")).toBeTruthy();
    unmount();

    render(
      <Combobox
        items={items}
        labels={{ ...labels, loading: "Đang tải…" }}
        placeholder="Chọn sản phẩm"
        ariaLabel="Chọn sản phẩm"
        loading
        value={null}
      />
    );
    await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
    expect(await screen.findByText("Đang tải…")).toBeTruthy();
    expect(screen.queryByText("Không tìm thấy sản phẩm")).toBeNull();
  });

  it("multiple: chip có nút xoá với aria-label, xoá gọi onValueChange", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(
      <Combobox
        items={items}
        labels={labels}
        multiple
        placeholder="Chọn sản phẩm"
        ariaLabel="Chọn sản phẩm"
        value={["tao", "cam"]}
        onValueChange={onChange}
        removeLabel={(item) => `Xoá ${item.value}`}
      />
    );

    await user.click(screen.getByRole("button", { name: "Xoá tao" }));
    expect(onChange).toHaveBeenCalledWith(["cam"]);

    await user.click(screen.getByRole("button", { name: "Xoá" }));
    expect(onChange).toHaveBeenCalledWith([]);
  });

  it("labels.empty và labels.clear bắt buộc ở kiểu TS (BR-24)", () => {
    // @ts-expect-error — thiếu `labels.empty`/`labels.clear`
    const missingLabels = <Combobox items={items} labels={{ loading: "…" }} />;
    expect(missingLabels).toBeTruthy();
  });
});
