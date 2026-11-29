import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Switch } from "./Switch";

describe("Switch", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Switch aria-label="Thông báo đơn mới" />
        <Switch aria-label="Âm thanh" defaultChecked />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Switch aria-label="Thông báo đơn mới" />
        <Switch aria-label="Âm thanh" defaultChecked />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("Space bật/tắt và gọi onCheckedChange", async () => {
    const user = userEvent.setup();
    const onCheckedChange = vi.fn();
    render(<Switch aria-label="Thông báo đơn mới" onCheckedChange={onCheckedChange} />);
    const control = screen.getByRole("switch", { name: "Thông báo đơn mới" });
    control.focus();

    await user.keyboard(" ");
    expect(control.getAttribute("aria-checked")).toBe("true");

    await user.keyboard(" ");
    expect(control.getAttribute("aria-checked")).toBe("false");
    expect(onCheckedChange).toHaveBeenCalledTimes(2);
  });

  it("disabled không đổi trạng thái", async () => {
    const user = userEvent.setup();
    render(<Switch aria-label="Đang khoá" disabled />);
    const control = screen.getByRole("switch", { name: "Đang khoá" });

    await user.click(control);

    expect(control.getAttribute("aria-checked")).toBe("false");
    expect(control.hasAttribute("disabled")).toBe(true);
  });
});
