import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { ChartTable } from "./ChartTable";
import type { ChartRow, ChartSeries } from "./chart-types";

const labels = {
  caption: "Dữ liệu doanh thu",
  columnLabel: "Ngày",
  columnTotal: "Tổng",
};

const series: ChartSeries[] = [
  { key: "retail", name: "Bán lẻ", tone: "primary" },
  { key: "online", name: "Sàn TMĐT", tone: "secondary" },
];

const data: ChartRow[] = [
  { label: "01/12", values: { retail: 10, online: 5 } },
  { label: "02/12", values: { retail: 20, online: 15 } },
];

describe("ChartTable", () => {
  it("formats values once on the server and renders row and column totals", () => {
    const { container } = render(
      <ChartTable
        data={data}
        series={series}
        labels={labels}
        formatValue={(value) => `#${value}`}
      />
    );
    expect(screen.getByText(labels.caption)).not.toBeNull();
    expect(screen.getByText("#10")).not.toBeNull();
    expect(screen.getAllByText("#15")).toHaveLength(2);
    // column totals: 30 / 20; grand total 50
    expect(screen.getAllByText("#30")).toHaveLength(1);
    expect(screen.getAllByText("#50")).toHaveLength(1);
    expect(container.querySelector("tfoot")).not.toBeNull();
  });

  it("keeps header, data rows and the totals footer", () => {
    render(<ChartTable data={data} series={series} labels={labels} />);
    expect(screen.getAllByRole("row")).toHaveLength(4);
    expect(screen.getAllByRole("rowheader")).toHaveLength(3);
  });

  it("omits the totals when showTotal is false", () => {
    const { container } = render(
      <ChartTable
        data={data}
        series={series}
        labels={labels}
        showTotal={false}
      />
    );
    expect(container.querySelector("tfoot")).toBeNull();
    expect(screen.getAllByRole("row")).toHaveLength(3);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <ChartTable data={data} series={series} labels={labels} />
        </div>
        <div data-theme="dark">
          <ChartTable data={data} series={series} labels={labels} />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
