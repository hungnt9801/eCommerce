import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Textarea } from "./Textarea";

describe("Textarea", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Textarea aria-label="Ghi chú" defaultValue="Giao buổi sáng." />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Textarea aria-label="Ghi chú" defaultValue="Giao buổi sáng." />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("mặc định 3 dòng, nhận rows tuỳ chỉnh", () => {
    const { rerender } = render(<Textarea aria-label="Ghi chú" />);
    const textarea = screen.getByRole("textbox", { name: "Ghi chú" });

    expect(textarea.getAttribute("rows")).toBe("3");

    rerender(<Textarea aria-label="Ghi chú" rows={5} />);

    expect(textarea.getAttribute("rows")).toBe("5");
  });

  it("Enter xuống dòng, không submit", async () => {
    const user = userEvent.setup();
    render(<Textarea aria-label="Địa chỉ" />);
    const textarea = screen.getByRole("textbox", { name: "Địa chỉ" }) as HTMLTextAreaElement;
    textarea.focus();

    await user.keyboard("Số 1{Enter}Phường 2");

    expect(textarea.value).toBe("Số 1\nPhường 2");
  });

  it("invalid đặt aria-invalid", () => {
    render(<Textarea aria-label="Địa chỉ" invalid />);
    const textarea = screen.getByRole("textbox", { name: "Địa chỉ" });

    expect(textarea.getAttribute("aria-invalid")).toBe("true");
  });
});
