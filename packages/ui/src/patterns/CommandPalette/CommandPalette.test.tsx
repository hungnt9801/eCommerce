import { useState } from "react";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import {
  CommandPalette,
  type CommandPaletteGroup,
  type CommandPaletteLabels,
} from "./CommandPalette";

const labels: CommandPaletteLabels = {
  title: "Tìm kiếm lệnh",
  placeholder: "Tìm lệnh hoặc màn hình…",
  empty: "Không có kết quả",
  close: "Đóng",
  hint: "Di chuyển và chọn",
  groupIds: { "Điều hướng": "Nhóm điều hướng" },
};

const GROUPS: CommandPaletteGroup[] = [
  {
    id: "nav",
    heading: "Điều hướng",
    items: [
      { id: "orders", label: "Đơn hàng" },
      { id: "products", label: "Sản phẩm", keywords: "hang hoa san pham" },
      { id: "inventory", label: "Tồn kho" },
    ],
  },
  {
    id: "utility",
    heading: "Tiện ích",
    items: [
      { id: "density", label: "Đổi mật độ" },
      { id: "theme", label: "Đổi giao diện", disabled: true },
    ],
  },
];

type HarnessProps = {
  initialOpen?: boolean;
  groups?: CommandPaletteGroup[];
  onSelect?: (id: string) => void;
  onOpenChange?: (open: boolean) => void;
};

function Harness({
  initialOpen = true,
  groups = GROUPS,
  onSelect = vi.fn(),
  onOpenChange,
}: HarnessProps) {
  const [open, setOpen] = useState(initialOpen);

  return (
    <CommandPalette
      open={open}
      onOpenChange={(next) => {
        onOpenChange?.(next);
        setOpen(next);
      }}
      groups={groups}
      onSelect={onSelect}
      labels={labels}
    />
  );
}

describe("CommandPalette", () => {
  // First: React caches a resolved `lazy` payload, so this must run before any
  // other test has mounted the body.
  it("nạp thân kết quả theo Suspense (lazy) chứ không ở chunk đầu", async () => {
    render(<Harness />);

    expect(screen.queryByRole("listbox")).toBeNull();
    expect(await screen.findByRole("listbox")).toBeTruthy();
  });

  it("mở hiện đúng nhóm, mục và nhãn truy cập của nhóm", async () => {
    render(<Harness />);

    expect(
      await screen.findByRole("dialog", { name: labels.title })
    ).toBeTruthy();
    expect(screen.getByRole("group", { name: "Nhóm điều hướng" })).toBeTruthy();
    expect(screen.getByRole("group", { name: "Tiện ích" })).toBeTruthy();
    expect(await screen.findByRole("option", { name: "Đơn hàng" })).toBeTruthy();
    expect(screen.getAllByRole("option")).toHaveLength(GROUPS.flatMap((g) => g.items).length);
    expect(screen.getByText("Tiện ích")).toBeTruthy();
  });

  it("gõ lọc còn đúng mục khớp", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    const input = await screen.findByRole("combobox");
    await user.type(input, "tồn");

    await waitFor(() =>
      expect(
        screen.queryByRole("option", { name: "Đơn hàng" })
      ).toBeNull()
    );
    expect(screen.getByRole("option", { name: "Tồn kho" })).toBeTruthy();
    expect(screen.queryByRole("option", { name: "Đổi mật độ" })).toBeNull();
  });

  it("Enter gọi onSelect với id rồi tự đóng", async () => {
    const user = userEvent.setup();
    const onSelect = vi.fn();
    const onOpenChange = vi.fn();
    render(
      <Harness onSelect={onSelect} onOpenChange={onOpenChange} />
    );

    const input = await screen.findByRole("combobox");
    await user.type(input, "tồn");
    await screen.findByRole("option", { name: "Tồn kho" });
    await user.keyboard("{Enter}");

    expect(onSelect).toHaveBeenCalledWith("inventory");
    expect(onOpenChange).toHaveBeenCalledWith(false);
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  });

  it("Esc đóng palette (Radix)", async () => {
    const user = userEvent.setup();
    const onOpenChange = vi.fn();
    render(<Harness onOpenChange={onOpenChange} />);

    await screen.findByRole("combobox");
    await user.keyboard("{Escape}");

    expect(onOpenChange).toHaveBeenCalledWith(false);
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  });

  it("mục disabled không chọn được", async () => {
    const user = userEvent.setup();
    const onSelect = vi.fn();
    render(<Harness onSelect={onSelect} />);

    const disabled = await screen.findByRole("option", {
      name: "Đổi giao diện",
    });
    await user.click(disabled);

    expect(onSelect).not.toHaveBeenCalled();
  });

  it("hotkey Ctrl+K mở/đóng palette", async () => {
    const user = userEvent.setup();
    render(<Harness initialOpen={false} />);

    await user.keyboard("{Control>}k{/Control}");
    expect(await screen.findByRole("dialog")).toBeTruthy();

    await user.keyboard("{Control>}k{/Control}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  });

  it("hotkey Meta+K (macOS) mở palette", async () => {
    const user = userEvent.setup();
    render(<Harness initialOpen={false} />);

    await user.keyboard("{Meta>}k{/Meta}");
    expect(await screen.findByRole("dialog")).toBeTruthy();
  });

  it("không có kết quả hiện empty state, không phải lỗi", async () => {
    render(<Harness groups={[]} />);

    expect(await screen.findByText(labels.empty)).toBeTruthy();
    expect(screen.queryByRole("option")).toBeNull();
  });

  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    render(<Harness />);

    const dialog = await screen.findByRole("dialog", { name: labels.title });
    await screen.findByRole("option", { name: "Đơn hàng" });
    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    render(<Harness />);

    const dialog = await screen.findByRole("dialog", { name: labels.title });
    await screen.findByRole("option", { name: "Đơn hàng" });
    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });
});
