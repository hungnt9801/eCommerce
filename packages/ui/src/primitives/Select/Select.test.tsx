import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import type { ReactNode } from "react";
import { afterEach, beforeAll, describe, expect, it, vi } from "vitest";

import {
  Select,
  SelectContent,
  SelectItem,
  SelectScrollDownButton,
  SelectScrollUpButton,
  SelectTrigger,
  SelectValue,
  SelectViewport,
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

/** Radix only positions the list when a Viewport exists (WP-30 W30-4). */
describe("Select — viewport và portal", () => {
  afterEach(() => vi.restoreAllMocks());

  async function moDanhSach() {
    const user = userEvent.setup();
    screen.getByRole("combobox", { name: "Lý do trả" }).focus();
    await user.keyboard("{Enter}");
    return screen.findByRole("listbox");
  }

  const viewports = (root: Element) =>
    root.querySelectorAll("[data-radix-select-viewport]");

  function Sample({ children }: { children: ReactNode }) {
    return (
      <Select defaultValue="loi">
        <SelectTrigger aria-label="Lý do trả">
          <SelectValue />
        </SelectTrigger>
        <SelectContent>{children}</SelectContent>
      </Select>
    );
  }

  const item = <SelectItem value="loi">Hàng lỗi</SelectItem>;

  it("tự bọc đúng một viewport quanh các lựa chọn", async () => {
    render(<Sample>{item}</Sample>);

    const listbox = await moDanhSach();

    expect(viewports(listbox)).toHaveLength(1);
    expect(viewports(listbox)[0].contains(screen.getByRole("option"))).toBe(true);
    expect(viewports(listbox)[0].classList).toContain("ui-select__viewport");
  });

  it("không bọc lần hai khi nơi gọi đã có SelectViewport", async () => {
    render(
      <Sample>
        <SelectViewport>{item}</SelectViewport>
      </Sample>
    );

    const listbox = await moDanhSach();

    expect(viewports(listbox)).toHaveLength(1);
  });

  it("để nút cuộn ngoài viewport", async () => {
    // jsdom không dàn trang: giả danh sách cao hơn khung để Radix vẽ nút cuộn.
    vi.spyOn(Element.prototype, "scrollHeight", "get").mockReturnValue(500);
    vi.spyOn(Element.prototype, "clientHeight", "get").mockReturnValue(100);
    vi.spyOn(Element.prototype, "scrollTop", "get").mockReturnValue(50);
    render(
      <Sample>
        <SelectScrollUpButton aria-label="Cuộn lên" data-testid="cuon-len" />
        {item}
        <SelectScrollDownButton aria-label="Cuộn xuống" data-testid="cuon-xuong" />
      </Sample>
    );

    const listbox = await moDanhSach();
    const up = await screen.findByTestId("cuon-len");
    const down = await screen.findByTestId("cuon-xuong");

    const viewport = viewports(listbox)[0];
    expect(up.parentElement).toBe(listbox);
    expect(down.parentElement).toBe(listbox);
    expect(viewport.contains(up)).toBe(false);
    expect(viewport.contains(down)).toBe(false);
  });

  it("đưa danh sách ra ngoài cây của trigger (portal)", async () => {
    const { container } = render(<Sample>{item}</Sample>);

    const listbox = await moDanhSach();

    expect(container.contains(listbox)).toBe(false);
  });
});
