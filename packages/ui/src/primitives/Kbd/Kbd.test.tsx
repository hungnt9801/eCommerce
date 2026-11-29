import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Kbd } from "./Kbd";

describe("Kbd", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Kbd keys={["Ctrl", "K"]} />
        <Kbd>F2</Kbd>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Kbd keys={["Ctrl", "S"]} />
        <Kbd keys={["F9"]} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("keys nối bằng + đọc được ở AT — văn bản là `Ctrl + K` (BR-37)", () => {
    const { container } = render(<Kbd keys={["Ctrl", "K"]} />);

    const combo = container.querySelector(".ui-kbd-combo");

    expect(combo?.textContent).toBe("Ctrl + K");
    const separator = container.querySelector(".ui-kbd-combo__sep");
    expect(separator?.getAttribute("aria-hidden")).not.toBe("true");
  });

  it("children hiển thị một phím đơn", () => {
    render(<Kbd>F2</Kbd>);

    expect(screen.getByText("F2").tagName).toBe("KBD");
  });

  it("keys một phần tử chỉ render một chip, không có dấu +", () => {
    const { container } = render(<Kbd keys={["Esc"]} />);

    expect(container.querySelector(".ui-kbd-combo")?.textContent).toBe("Esc");
    expect(container.querySelector(".ui-kbd-combo__sep")).toBeNull();
  });
});
