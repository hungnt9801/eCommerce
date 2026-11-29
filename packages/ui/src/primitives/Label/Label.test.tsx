import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Input } from "../Input/Input";
import { FormField, Label } from "./Label";

describe("Label", () => {
  it("hiện dấu * aria-hidden khi required", () => {
    const { container } = render(
      <>
        <Label htmlFor="ma-sp" required>
          Mã sản phẩm
        </Label>
        <Input id="ma-sp" />
      </>
    );

    const star = container.querySelector(".ui-label__required");

    expect(star).toBeTruthy();
    expect(star?.getAttribute("aria-hidden")).toBe("true");
    expect(star?.textContent).toBe("*");
  });

  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Label htmlFor="ten-light">Tên sản phẩm</Label>
        <Input id="ten-light" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Label htmlFor="ten-dark">Tên sản phẩm</Label>
        <Input id="ten-dark" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });
});

describe("FormField", () => {
  it("nối htmlFor/aria-describedby với gợi ý", () => {
    render(
      <FormField label="Tên sản phẩm" hint="Tối đa 120 ký tự.">
        <Input defaultValue="Áo sơ mi" />
      </FormField>
    );

    const input = screen.getByRole("textbox", { name: "Tên sản phẩm" });
    const describedBy = input.getAttribute("aria-describedby");

    expect(describedBy).toBeTruthy();
    expect(document.getElementById(describedBy as string)?.textContent).toBe(
      "Tối đa 120 ký tự."
    );
    expect(input.getAttribute("aria-invalid")).not.toBe("true");
  });

  it("lỗi: role=alert, aria-invalid + aria-describedby trên control", () => {
    render(
      <FormField label="Mã SKU" required error="Bắt buộc nhập mã SKU.">
        <Input />
      </FormField>
    );

    const input = screen.getByRole("textbox", { name: "Mã SKU" });
    const alert = screen.getByRole("alert");

    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-required")).toBe("true");
    expect(input.hasAttribute("required")).toBe(true);
    expect(alert.textContent).toBe("Bắt buộc nhập mã SKU.");
    expect(input.getAttribute("aria-describedby")).toBe(alert.getAttribute("id"));
  });

  it("Tab đưa focus tới control", async () => {
    const user = userEvent.setup();
    render(
      <FormField label="Tên sản phẩm">
        <Input />
      </FormField>
    );

    await user.tab();

    expect(document.activeElement).toBe(
      screen.getByRole("textbox", { name: "Tên sản phẩm" })
    );
  });

  it("axe — theme sáng và tối không vi phạm", async () => {
    const light = render(
      <div data-theme="light">
        <FormField label="Tên sản phẩm" error="Bắt buộc nhập.">
          <Input />
        </FormField>
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <FormField label="Tên sản phẩm" error="Bắt buộc nhập.">
          <Input />
        </FormField>
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
