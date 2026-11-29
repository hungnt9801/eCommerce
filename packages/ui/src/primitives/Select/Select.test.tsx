import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { beforeAll, describe, expect, it, vi } from "vitest";

import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "./Select";

// jsdom lacks the pointer-capture + scroll APIs Radix Select calls.
beforeAll(() => {
  Element.prototype.scrollIntoView = vi.fn();
  Element.prototype.hasPointerCapture = vi.fn(() => false);
  Element.prototype.releasePointerCapture = vi.fn();
});

function SelectSample({
  onValueChange,
}: {
  onValueChange?: (value: string) => void;
}) {
  return (
    <Select defaultValue="draft" onValueChange={onValueChange}>
      <SelectTrigger aria-label="Trạng thái đơn">
        <SelectValue placeholder="Chọn trạng thái" />
      </SelectTrigger>
      <SelectContent>
        <SelectItem value="draft">Nháp</SelectItem>
        <SelectItem value="confirmed">Đã xác nhận</SelectItem>
        <SelectItem value="cancelled">Đã huỷ</SelectItem>
      </SelectContent>
    </Select>
  );
}

describe("Select", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <SelectSample />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <SelectSample />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("mở bằng Enter", async () => {
    const user = userEvent.setup();
    render(<SelectSample />);
    const trigger = screen.getByRole("combobox", { name: "Trạng thái đơn" });
    trigger.focus();

    await user.keyboard("{Enter}");

    expect(await screen.findByRole("listbox")).toBeTruthy();
    expect(trigger.getAttribute("aria-expanded")).toBe("true");
  });

  it("mở bằng ArrowDown rồi chọn bằng Enter", async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    render(<SelectSample onValueChange={onValueChange} />);
    const trigger = screen.getByRole("combobox", { name: "Trạng thái đơn" });
    trigger.focus();

    await user.keyboard("{ArrowDown}");
    expect(await screen.findByRole("listbox")).toBeTruthy();

    const options = screen.getAllByRole("option");
    options[1].focus();
    await user.keyboard("{Enter}");

    await waitFor(() =>
      expect(onValueChange).toHaveBeenCalledWith("confirmed")
    );
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("Esc đóng danh sách", async () => {
    const user = userEvent.setup();
    render(<SelectSample />);
    const trigger = screen.getByRole("combobox", { name: "Trạng thái đơn" });
    trigger.focus();

    await user.keyboard("{ArrowDown}");
    expect(await screen.findByRole("listbox")).toBeTruthy();

    await user.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("listbox")).toBeNull());
  });
});
