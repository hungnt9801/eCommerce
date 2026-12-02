import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { StatCard, type StatCardLabels } from "./StatCard";

const labels: StatCardLabels = {
  comparePeriod: "so với kỳ trước",
  up: "tăng",
  down: "giảm",
  flat: "không đổi",
  sparklineAlt: (days) => `Xu hướng ${days} ngày`,
  error: "Không tải được số liệu",
};

describe("StatCard", () => {
  it("stays a plain card without href", () => {
    render(<StatCard label="Doanh thu" value="1.470.000" labels={labels} />);
    expect(screen.queryByRole("link")).toBeNull();
    expect(
      screen.getByText("Doanh thu").closest(".ui-stat-card")?.tagName
    ).toBe("DIV");
  });

  it("makes the whole card one link when href is set", () => {
    render(
      <StatCard
        label="Doanh thu"
        value="1.470.000"
        href="/reports/revenue"
        labels={labels}
      />
    );
    const link = screen.getByRole("link", { name: "Doanh thu 1.470.000" });
    expect(link.getAttribute("href")).toBe("/reports/revenue");
    expect(link.classList.contains("ui-stat-card--link")).toBe(true);
  });

  it("takes the link name from the visible text and never synthesises aria-label", () => {
    render(
      <StatCard
        label="Doanh thu"
        value="1.470.000"
        unit="₫"
        delta={{ value: 12.5, direction: "up" }}
        href="/reports/revenue"
        labels={labels}
      />
    );
    const link = screen.getByRole("link", {
      name: (name) =>
        name.includes("Doanh thu") &&
        name.includes("1.470.000") &&
        name.includes("₫") &&
        name.includes("+12,5%") &&
        name.includes("tăng"),
    });
    // WCAG 2.5.3: no aria-label that could omit visible unit/delta text.
    expect(link.getAttribute("aria-label")).toBeNull();
  });

  it("keeps an explicit ariaLabel override for the link form", () => {
    render(
      <StatCard
        label="Doanh thu"
        value="1.470.000"
        href="/reports/revenue"
        ariaLabel="Doanh thu 1.470.000 đồng"
        labels={labels}
      />
    );
    expect(
      screen
        .getByRole("link", { name: "Doanh thu 1.470.000 đồng" })
        .getAttribute("aria-label")
    ).toBe("Doanh thu 1.470.000 đồng");
  });

  it("renders the delta with an arrow, a sign and a word", () => {
    const { rerender } = render(
      <StatCard
        label="Doanh thu"
        value="100"
        delta={{ value: 12.5, direction: "up" }}
        labels={labels}
      />
    );
    const upChip = screen.getByText("tăng").closest(".ui-stat-card__delta");
    expect(upChip?.textContent).toContain("+12,5%");
    expect(upChip?.classList.contains("ui-stat-card__delta--success")).toBe(
      true
    );
    expect(screen.getByText("so với kỳ trước")).not.toBeNull();

    rerender(
      <StatCard
        label="Doanh thu"
        value="100"
        delta={{ value: 3.1, direction: "down" }}
        labels={labels}
      />
    );
    const downChip = screen.getByText("giảm").closest(".ui-stat-card__delta");
    expect(downChip?.textContent).toContain("−3,1%");
    expect(downChip?.classList.contains("ui-stat-card__delta--danger")).toBe(
      true
    );

    rerender(
      <StatCard
        label="Doanh thu"
        value="100"
        delta={{ value: 0, direction: "flat" }}
        labels={labels}
      />
    );
    const flatChip = screen.getByText("không đổi").closest(
      ".ui-stat-card__delta"
    );
    expect(flatChip?.textContent).toContain("0%");
    expect(flatChip?.classList.contains("ui-stat-card__delta--flat")).toBe(
      true
    );
  });

  it("hides the sparkline from assistive tech and duplicates the numbers", () => {
    const { container } = render(
      <StatCard
        label="Doanh thu"
        value="100"
        sparkline={{ points: [1, 2, 3, 4, 5] }}
        labels={labels}
      />
    );
    const svg = container.querySelector("svg.ui-stat-card__sparkline");
    expect(svg?.getAttribute("aria-hidden")).toBe("true");
    expect(screen.getByText("Xu hướng 5 ngày")).not.toBeNull();
    expect(
      container.querySelectorAll(".ui-stat-card__sr table tbody tr")
    ).toHaveLength(5);
  });

  it("keeps a fixed-size skeleton while loading", () => {
    const { container } = render(
      <StatCard label="Doanh thu" value="100" loading labels={labels} />
    );
    const root = container.querySelector(".ui-stat-card");
    expect(root?.getAttribute("aria-busy")).toBe("true");
    expect(container.querySelector(".ui-skeleton")).not.toBeNull();
  });

  it("shows a dash and the error text in the error state", () => {
    render(
      <StatCard label="Doanh thu" value="100" error labels={labels} />
    );
    expect(screen.getByText("—")).not.toBeNull();
    expect(screen.getByText("Không tải được số liệu")).not.toBeNull();
  });

  it("uses a custom compare label when provided", () => {
    render(
      <StatCard
        label="Doanh thu"
        value="100"
        delta={{
          value: 1,
          direction: "up",
          label: "so với tháng trước",
        }}
        labels={labels}
      />
    );
    expect(screen.getByText("so với tháng trước")).not.toBeNull();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <StatCard
            label="Doanh thu"
            value="1.470.000"
            unit="₫"
            delta={{ value: 12.5, direction: "up" }}
            sparkline={{ points: [1, 2, 3, 4, 5] }}
            labels={labels}
          />
        </div>
        <div data-theme="dark">
          <StatCard
            label="Doanh thu"
            value="1.470.000"
            unit="₫"
            delta={{ value: 3.1, direction: "down" }}
            sparkline={{ points: [5, 4, 3, 2, 1] }}
            labels={labels}
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
