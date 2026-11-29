import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Separator } from "./Separator";

describe("Separator", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Separator />
        <Separator decorative={false} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Separator decorative={false} orientation="vertical" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("decorative mặc định là role none", () => {
    const { container } = render(<Separator />);
    const separator = container.querySelector(".ui-separator");

    expect(separator?.getAttribute("role")).toBe("none");
  });

  it("decorative=false có role separator và aria-orientation", () => {
    render(<Separator decorative={false} orientation="vertical" />);
    const separator = screen.getByRole("separator");

    expect(separator.getAttribute("aria-orientation")).toBe("vertical");
    expect(separator.className).toContain("ui-separator--vertical");
  });

  it("orientation ngang mặc định", () => {
    const { container } = render(<Separator />);
    const separator = container.querySelector(".ui-separator");

    expect(separator?.className).toContain("ui-separator--horizontal");
  });
});
