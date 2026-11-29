import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Input } from "./Input";

describe("Input", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Input aria-label="Tên sản phẩm" defaultValue="Áo sơ mi" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Input aria-label="Tên sản phẩm" defaultValue="Áo sơ mi" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("nhận chuỗi thô qua bàn phím", async () => {
    const user = userEvent.setup();
    render(<Input aria-label="Mã SKU" />);
    const input = screen.getByRole("textbox", { name: "Mã SKU" }) as HTMLInputElement;
    input.focus();

    await user.keyboard("SP-001");

    expect(input.value).toBe("SP-001");
  });

  it("invalid đặt aria-invalid và data-size md", () => {
    render(<Input aria-label="Email" invalid />);
    const input = screen.getByRole("textbox", { name: "Email" });

    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("data-size")).toBe("md");
  });

  it("disabled khoá nhập", async () => {
    const user = userEvent.setup();
    render(<Input aria-label="Mã khoá" disabled />);
    const input = screen.getByRole("textbox", { name: "Mã khoá" }) as HTMLInputElement;

    await user.type(input, "abc");

    expect(input.disabled).toBe(true);
    expect(input.value).toBe("");
  });
});
