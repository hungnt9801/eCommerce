import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Checkbox } from "./Checkbox";

describe("Checkbox", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Checkbox aria-label="Chọn dòng" />
        <Checkbox aria-label="Đã chọn" defaultChecked />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Checkbox aria-label="Chọn dòng" />
        <Checkbox aria-label="Đã chọn" defaultChecked />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("Space bật/tắt và gọi onCheckedChange", async () => {
    const user = userEvent.setup();
    const onCheckedChange = vi.fn();
    render(<Checkbox aria-label="Chọn dòng" onCheckedChange={onCheckedChange} />);
    const checkbox = screen.getByRole("checkbox", { name: "Chọn dòng" });
    checkbox.focus();

    await user.keyboard(" ");
    expect(checkbox.getAttribute("aria-checked")).toBe("true");

    await user.keyboard(" ");
    expect(checkbox.getAttribute("aria-checked")).toBe("false");
    expect(onCheckedChange).toHaveBeenCalledTimes(2);
  });

  it("invalid đặt aria-invalid", () => {
    render(<Checkbox aria-label="Không hợp lệ" invalid />);
    const checkbox = screen.getByRole("checkbox", { name: "Không hợp lệ" });

    expect(checkbox.getAttribute("aria-invalid")).toBe("true");
  });

  it("disabled không đổi trạng thái", async () => {
    const user = userEvent.setup();
    render(<Checkbox aria-label="Đang khoá" disabled />);
    const checkbox = screen.getByRole("checkbox", { name: "Đang khoá" });

    await user.click(checkbox);

    expect(checkbox.getAttribute("aria-checked")).toBe("false");
    expect(checkbox.hasAttribute("disabled")).toBe(true);
  });
});
