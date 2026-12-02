import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Sparkline } from "./Sparkline";

describe("Sparkline", () => {
  it("is one labelled image with no keyboard focus", () => {
    const { container } = render(
      <Sparkline
        points={[1, 4, 2, 6]}
        labels={{ alt: "Xu hướng bốn ngày" }}
      />
    );
    const svg = screen.getByRole("img", { name: "Xu hướng bốn ngày" });
    expect(svg.hasAttribute("tabindex")).toBe(false);
    expect(container.querySelectorAll("text")).toHaveLength(0);
    expect(container.querySelectorAll("circle")).toHaveLength(0);
  });

  it("draws one polyline through every point", () => {
    const { container } = render(
      <Sparkline
        points={[0, 10, 5, 20]}
        labels={{ alt: "Xu hướng" }}
        tone="success"
      />
    );
    const polyline = container.querySelector(".ui-chart__sparkline-line");
    expect(polyline?.getAttribute("points")?.split(" ")).toHaveLength(4);
    expect(
      container
        .querySelector(".ui-chart__sparkline")
        ?.classList.contains("ui-chart__tone--success")
    ).toBe(true);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <Sparkline points={[1, 2, 3]} labels={{ alt: "Sáng" }} />
        </div>
        <div data-theme="dark">
          <Sparkline
            points={[3, 2, 1]}
            labels={{ alt: "Tối" }}
            tone="secondary"
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
