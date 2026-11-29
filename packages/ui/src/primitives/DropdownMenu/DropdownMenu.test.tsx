import { render, screen, waitFor } from "@testing-library/react";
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
});
