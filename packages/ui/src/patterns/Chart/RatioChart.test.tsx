import { render, screen, within } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { RatioChart } from "./RatioChart";
import type { ChartLabels } from "./chart-types";

const labels: ChartLabels = {
  imgAlt: "Tỉ lệ doanh thu theo kênh",
  showTable: "Xem bảng dữ liệu",
  tableCaption: "Dữ liệu tỉ lệ",
  columnLabel: "Kênh",
  columnTotal: "Tổng",
  empty: "Chưa có dữ liệu",
  loading: "Đang tải dữ liệu",
};

const items = [
  { label: "Bán lẻ", value: 10, tone: "primary" as const },
  { label: "Sàn TMĐT", value: 30, tone: "secondary" as const },
];

const summary = "Sàn TMĐT chiếm 75% doanh thu.";

describe("RatioChart", () => {
  it("derives the total from items and wires the summary", () => {
    render(
      <RatioChart
        variant="donut"
        items={items}
        summary={summary}
        labels={labels}
        formatValue={(value) => `${value} đ`}
      />
    );
    const svg = screen.getByRole("img", { name: labels.imgAlt });
    expect(svg.getAttribute("aria-describedby")).toBe("chart-summary");
    expect(screen.getByText(summary)).not.toBeNull();
    expect(screen.getByText("40 đ")).not.toBeNull();
  });

  it("shows a legend with text labels for the donut", () => {
    render(
      <RatioChart
        variant="donut"
        items={items}
        summary={summary}
        labels={labels}
      />
    );
    const legend = document.querySelector(".ui-chart__legend");
    expect(legend).not.toBeNull();
    expect(within(legend as HTMLElement).getByText("Bán lẻ")).not.toBeNull();
    expect(
      within(legend as HTMLElement).getByText("Sàn TMĐT")
    ).not.toBeNull();
    expect(document.querySelectorAll(".ui-chart__swatch")).toHaveLength(2);
  });

  it("falls back to bars when there are more than five items", () => {
    const many = Array.from({ length: 6 }, (_, index) => ({
      label: `Kênh ${index + 1}`,
      value: index + 1,
      tone: "primary" as const,
    }));
    const { container } = render(
      <RatioChart
        variant="donut"
        items={many}
        summary="Sáu kênh doanh thu."
        labels={labels}
      />
    );
    expect(container.querySelector(".ui-chart__donut-segment")).toBeNull();
    expect(container.querySelectorAll(".ui-chart__track")).toHaveLength(6);
  });

  it("renders the item table when details is opened", () => {
    const { container } = render(
      <RatioChart items={items} summary={summary} labels={labels} />
    );
    const details = container.querySelector("details");
    details?.setAttribute("open", "");
    const table = screen.getByRole("table");
    expect(within(table).getAllByRole("row")).toHaveLength(3);
    expect(within(table).getByText("Bán lẻ")).not.toBeNull();
  });

  it("shows the empty label without an alert", () => {
    render(
      <RatioChart
        items={[]}
        summary="Chưa có tỉ lệ"
        labels={labels}
      />
    );
    expect(screen.getByText(labels.empty)).not.toBeNull();
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <RatioChart
            variant="bar"
            items={items}
            summary={summary}
            labels={labels}
            id="light-ratio"
          />
        </div>
        <div data-theme="dark">
          <RatioChart
            variant="donut"
            items={items}
            summary={summary}
            labels={labels}
            id="dark-ratio"
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
