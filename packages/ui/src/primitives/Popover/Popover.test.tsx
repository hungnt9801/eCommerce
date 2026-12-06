import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Button } from "../Button/Button";
import { Popover } from "./Popover";

function Sample({ modal = false }: { modal?: boolean }) {
  return (
    <Popover
      aria-label="Bộ lọc nhanh"
      modal={modal}
      trigger={<Button variant="secondary">Mở bộ lọc</Button>}
    >
      <div style={{ display: "flex", flexDirection: "column", gap: "8px" }}>
        <input aria-label="Từ khoá" />
        <Button variant="primary">Áp dụng</Button>
      </div>
    </Popover>
  );
}

describe("Popover", () => {
  it("axe — theme sáng không vi phạm (non-modal)", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở bộ lọc" }));
    const dialog = await screen.findByRole("dialog");
    expect(dialog).toBeTruthy();

    const results = await axe(document.body);
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm (modal)", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const user = userEvent.setup();
    render(<Sample modal />);

    await user.click(screen.getByRole("button", { name: "Mở bộ lọc" }));
    const dialog = await screen.findByRole("dialog");
    expect(dialog).toBeTruthy();

    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("mở: aria-expanded trên trigger được bật", async () => {
    const user = userEvent.setup();
    render(<Sample />);
    const trigger = screen.getByRole("button", { name: "Mở bộ lọc" });

    expect(trigger.getAttribute("aria-expanded")).toBe("false");
    await user.click(trigger);
    expect(await screen.findByRole("dialog")).toBeTruthy();
    expect(trigger.getAttribute("aria-expanded")).toBe("true");
  });

  it("Esc đóng và trả focus về trigger", async () => {
    const user = userEvent.setup();
    render(<Sample />);
    const trigger = screen.getByRole("button", { name: "Mở bộ lọc" });

    await user.click(trigger);
    expect(await screen.findByRole("dialog")).toBeTruthy();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("modal: focus trap giữ focus trong nội dung", async () => {
    const user = userEvent.setup();
    render(<Sample modal />);
    const trigger = screen.getByRole("button", { name: "Mở bộ lọc" });

    await user.click(trigger);
    const dialog = await screen.findByRole("dialog");
    await waitFor(() => expect(dialog.contains(document.activeElement)).toBe(true));

    for (let index = 0; index < 4; index += 1) {
      await user.tab();
      expect(dialog.contains(document.activeElement)).toBe(true);
    }
  });

  it("chỉ modal mới ẩn nền (aria-hidden) — non-modal không khoá", async () => {
    const user = userEvent.setup();
    const { container } = render(<Sample />);
    await user.click(screen.getByRole("button", { name: "Mở bộ lọc" }));
    await screen.findByRole("dialog");

    expect(container.getAttribute("aria-hidden")).not.toBe("true");
  });

  it("modal ẩn nền để trap focus", async () => {
    const user = userEvent.setup();
    const { container } = render(<Sample modal />);
    await user.click(screen.getByRole("button", { name: "Mở bộ lọc" }));
    await screen.findByRole("dialog");

    expect(container.getAttribute("aria-hidden")).toBe("true");
  });
});
