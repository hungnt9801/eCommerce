import { render, screen, within } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Chart } from "./Chart";
import type { ChartLabels, ChartRow, ChartSeries } from "./chart-types";

const labels: ChartLabels = {
  imgAlt: "Biểu đồ doanh thu",
  showTable: "Xem bảng dữ liệu",
  tableCaption: "Dữ liệu biểu đồ",
  columnLabel: "Ngày",
  columnTotal: "Tổng",
  empty: "Chưa có dữ liệu",
  loading: "Đang tải dữ liệu",
};

const series: ChartSeries[] = [
  { key: "retail", name: "Bán lẻ", tone: "primary" },
  { key: "online", name: "Sàn TMĐT", tone: "secondary" },
];

const data: ChartRow[] = [
  { label: "01/12", values: { retail: 10, online: 5 } },
  { label: "02/12", values: { retail: 20, online: 15 } },
];

const summary = "Tổng doanh thu hai ngày là 50 triệu đồng.";

describe("Chart", () => {
  it("falls back to the constant chart id for summary", () => {
    const { container } = render(
      <Chart
        kind="bar"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
      />
    );
    const svg = screen.getByRole("img", { name: labels.imgAlt });
    expect(svg.getAttribute("aria-describedby")).toBe("chart-summary");
    expect(container.querySelector("#chart-summary")?.textContent).toBe(summary);
  });

  it("uses data-testid as the summary id base", () => {
    render(
      <Chart
        kind="bar"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
        data-testid="x"
      />
    );
    const svg = screen.getByRole("img", { name: labels.imgAlt });
    expect(svg.getAttribute("aria-describedby")).toBe("x-summary");
    expect(screen.getByTestId("x")).not.toBeNull();
    expect(document.querySelector("#x-summary")?.textContent).toBe(summary);
  });

  it("prefers an explicit id over data-testid", () => {
    render(
      <Chart
        kind="bar"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
        id="doanhThu"
        data-testid="x"
      />
    );
    const svg = screen.getByRole("img", { name: labels.imgAlt });
    expect(svg.getAttribute("aria-describedby")).toBe("doanhThu-summary");
    expect(document.querySelector("#doanhThu-summary")?.textContent).toBe(
      summary
    );
  });

  it("exposes the numbers through the details table, without tabIndex on the SVG", () => {
    const { container } = render(
      <Chart
        kind="bar"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
      />
    );
    const svg = screen.getByRole("img", { name: labels.imgAlt });
    expect(svg.hasAttribute("tabindex")).toBe(false);

    const details = container.querySelector("details");
    expect(details).not.toBeNull();
    details?.setAttribute("open", "");
    const table = screen.getByRole("table");
    const rows = within(table).getAllByRole("row");
    // header + 2 data rows + totals footer
    expect(rows).toHaveLength(4);
    expect(within(table).getByText("01/12")).not.toBeNull();
    expect(within(table).getAllByText("Tổng")).toHaveLength(2);
  });

  it("renders stacked bars with all columns kept", () => {
    const { container } = render(
      <Chart
        kind="bar"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
      />
    );
    expect(container.querySelectorAll(".ui-chart__bar")).toHaveLength(4);
    expect(container.querySelectorAll(".ui-chart__axis-text")).toHaveLength(2);
  });

  it("renders one polyline per series for line charts", () => {
    const { container } = render(
      <Chart
        kind="line"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
      />
    );
    expect(container.querySelectorAll(".ui-chart__line")).toHaveLength(2);
  });

  it("shows the empty label without an alert", () => {
    render(
      <Chart
        kind="bar"
        data={[]}
        series={series}
        summary="Chưa có doanh thu"
        labels={labels}
      />
    );
    expect(screen.getByText(labels.empty)).not.toBeNull();
    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.queryByRole("img")).toBeNull();
  });

  it("shows a busy skeleton while loading", () => {
    const { container } = render(
      <Chart
        kind="bar"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
        loading
      />
    );
    expect(screen.getByRole("status").getAttribute("aria-busy")).toBe("true");
    expect(screen.getByText(labels.loading)).not.toBeNull();
    expect(container.querySelector(".ui-skeleton")).not.toBeNull();
  });

  it("honours alternativeTableId instead of duplicating the table", () => {
    render(
      <Chart
        kind="bar"
        data={data}
        series={series}
        summary={summary}
        labels={labels}
        alternativeTableId="revenue-table"
      />
    );
    expect(screen.queryByRole("table")).toBeNull();
    const link = screen.getByRole("link", { name: labels.tableCaption });
    expect(link.getAttribute("href")).toBe("#revenue-table");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <Chart
            kind="bar"
            data={data}
            series={series}
            summary={summary}
            labels={labels}
            id="light-chart"
          />
        </div>
        <div data-theme="dark">
          <Chart
            kind="line"
            data={data}
            series={series}
            summary={summary}
            labels={labels}
            id="dark-chart"
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
