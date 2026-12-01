import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Button } from "../Button/Button";
import { DropdownMenu, type MenuItem } from "./DropdownMenu";

function FullSample({ onSelect }: { onSelect?: () => void }) {
  const items: MenuItem[] = [
    { type: "label", label: "Thao tác" },
    { type: "item", label: "Xem chi tiết", onSelect },
    { type: "separator" },
    { type: "checkbox", label: "Đánh dấu", checked: false },
    { type: "item", label: "Huỷ đơn", destructive: true },
  ];
  return (
    <DropdownMenu
      aria-label="Thao tác"
      items={items}
      trigger={<Button variant="secondary">Thao tác ▾</Button>}
    />
  );
}

function SingleSample({
  closeOnSelect = true,
  onSelect,
}: {
  closeOnSelect?: boolean;
  onSelect?: () => void;
}) {
  return (
    <DropdownMenu
      aria-label="Thao tác"
      closeOnSelect={closeOnSelect}
      items={[{ type: "item", label: "Xem chi tiết", onSelect }]}
      trigger={<Button variant="secondary">Thao tác ▾</Button>}
    />
  );
}

function RadioSample({
  value = "comfortable",
  onValueChange,
}: {
  value?: string;
  onValueChange?: (value: string) => void;
}) {
  const items: MenuItem[] = [
    {
      type: "radio-group",
      label: "Mật độ",
      value,
      onValueChange: onValueChange ?? (() => {}),
      items: [
        { value: "comfortable", label: "Comfortable" },
        { value: "compact", label: "Compact" },
      ],
    },
  ];
  return (
    <DropdownMenu
      aria-label="Tuỳ chọn"
      items={items}
      trigger={<Button variant="secondary">Tuỳ chọn ▾</Button>}
    />
  );
}

describe("DropdownMenu", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const user = userEvent.setup();
    render(<FullSample />);

    await user.click(screen.getByRole("button", { name: "Thao tác ▾" }));
    const menu = await screen.findByRole("menu");
    expect(menu).toBeTruthy();

    const results = await axe(menu);
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const user = userEvent.setup();
    render(<FullSample />);

    await user.click(screen.getByRole("button", { name: "Thao tác ▾" }));
    const menu = await screen.findByRole("menu");
    expect(menu).toBeTruthy();

    const results = await axe(menu);
    expect(results).toHaveNoViolations();
  });

  it("bàn phím: mở rồi Enter chọn item, đóng và trả focus về trigger", async () => {
    const user = userEvent.setup();
    const onSelect = vi.fn();
    render(<SingleSample onSelect={onSelect} />);
    const trigger = screen.getByRole("button", { name: "Thao tác ▾" });

    trigger.focus();
    await user.keyboard("{Enter}");
    expect(await screen.findByRole("menu")).toBeTruthy();

    await user.keyboard("{ArrowDown}");
    await user.keyboard("{Enter}");

    await waitFor(() => expect(onSelect).toHaveBeenCalledTimes(1));
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("Esc đóng và trả focus về trigger", async () => {
    const user = userEvent.setup();
    render(<SingleSample />);
    const trigger = screen.getByRole("button", { name: "Thao tác ▾" });

    await user.click(trigger);
    expect(await screen.findByRole("menu")).toBeTruthy();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("closeOnSelect=false giữ menu mở sau khi chọn", async () => {
    const user = userEvent.setup();
    const onSelect = vi.fn();
    render(<SingleSample closeOnSelect={false} onSelect={onSelect} />);

    await user.click(screen.getByRole("button", { name: "Thao tác ▾" }));
    await screen.findByRole("menu");

    await user.click(screen.getByRole("menuitem", { name: "Xem chi tiết" }));

    await waitFor(() => expect(onSelect).toHaveBeenCalledTimes(1));
    expect(screen.getByRole("menu")).toBeTruthy();
  });

  it("render nhãn nhóm và dấu phân cách", async () => {
    const user = userEvent.setup();
    render(<FullSample />);

    await user.click(screen.getByRole("button", { name: "Thao tác ▾" }));
    await screen.findByRole("menu");

    expect(screen.getByText("Thao tác")).toBeTruthy();
    expect(document.querySelector(".ui-dropdown__separator")).not.toBeNull();
  });

  it("nhóm radio render menuitemradio với aria-checked đúng mục đang chọn", async () => {
    const user = userEvent.setup();
    render(<RadioSample value="comfortable" />);

    await user.click(screen.getByRole("button", { name: "Tuỳ chọn ▾" }));
    await screen.findByRole("menu");

    const radios = screen.getAllByRole("menuitemradio");
    expect(radios).toHaveLength(2);

    expect(
      screen.getByRole("menuitemradio", { name: "Comfortable" }).getAttribute(
        "aria-checked"
      )
    ).toBe("true");
    expect(
      screen.getByRole("menuitemradio", { name: "Compact" }).getAttribute(
        "aria-checked"
      )
    ).toBe("false");
  });

  it("chọn mục radio gọi onValueChange với đúng value", async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    render(<RadioSample value="comfortable" onValueChange={onValueChange} />);

    await user.click(screen.getByRole("button", { name: "Tuỳ chọn ▾" }));
    await screen.findByRole("menu");

    await user.click(screen.getByRole("menuitemradio", { name: "Compact" }));

    await waitFor(() => expect(onValueChange).toHaveBeenCalledWith("compact"));
  });

  it("axe — nhóm radio không vi phạm ở cả hai theme", async () => {
    for (const theme of ["light", "dark"] as const) {
      document.documentElement.setAttribute("data-theme", theme);
      const user = userEvent.setup();
      const view = render(<RadioSample />);

      await user.click(screen.getByRole("button", { name: "Tuỳ chọn ▾" }));
      const menu = await screen.findByRole("menu");
      expect(await axe(menu)).toHaveNoViolations();

      view.unmount();
    }
  });

  it("render node thô qua variant custom và axe không vi phạm", async () => {
    function CustomSample() {
      const items: MenuItem[] = [
        { type: "item", label: "Xem chi tiết" },
        { type: "separator" },
        {
          type: "custom",
          key: "logout",
          node: (
            <form action={() => {}}>
              <button type="submit" role="menuitem">
                Đăng xuất
              </button>
            </form>
          ),
        },
      ];
      return (
        <DropdownMenu
          aria-label="Tài khoản"
          items={items}
          trigger={<Button variant="secondary">Tài khoản ▾</Button>}
        />
      );
    }

    for (const theme of ["light", "dark"] as const) {
      document.documentElement.setAttribute("data-theme", theme);
      const user = userEvent.setup();
      const view = render(<CustomSample />);

      await user.click(screen.getByRole("button", { name: "Tài khoản ▾" }));
      const menu = await screen.findByRole("menu");
      expect(
        within(menu).getByRole("menuitem", { name: "Đăng xuất" })
      ).toBeTruthy();
      expect(await axe(menu)).toHaveNoViolations();

      view.unmount();
    }
  });
});
