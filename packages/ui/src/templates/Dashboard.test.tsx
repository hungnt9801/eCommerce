import { render } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as Dashboard from "../../stories/Templates/Dashboard.stories";

/**
 * Mẫu trang Trang chủ (`Templates/Dashboard`, BR-21/BR-24): render từng story
 * rồi quét axe ở theme sáng + tối (0 vi phạm) và kiểm cấu trúc — đủ 4
 * `StatCard` (`size="lg"`, link tới báo cáo/POS/đơn/tồn), `Chart` 7 ngày và
 * `Card` khối luồng. `Empty` là `—` + "chưa tổng hợp" (**không** `ErrorState`);
 * `Error` là `ErrorState` + "Thử lại" và ẩn 4 thẻ + chart.
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Default", story: Dashboard.Default },
  { name: "Loading", story: Dashboard.Loading },
  { name: "Empty", story: Dashboard.Empty },
  { name: "Error", story: Dashboard.Error },
];

const EXPECTED_HREFS = [
  "/demo/report/revenue",
  "/demo/pos/bill/list",
  "/demo/order/manage",
  "/demo/report/inventory",
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/Dashboard — $name", ({ story }) => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const { container } = render(renderStory(story));

    expect(await axe(container)).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const { container } = render(renderStory(story));

    expect(await axe(container)).toHaveNoViolations();
  });
});

describe("Templates/Dashboard — cấu trúc BR-21", () => {
  it("4 StatCard size lg + Chart 7 ngày + Card luồng", () => {
    const { container } = render(renderStory(Dashboard.Default));

    const cards = container.querySelectorAll(".ui-stat-card");
    expect(cards).toHaveLength(4);
    cards.forEach((card) => expect(card.getAttribute("data-size")).toBe("lg"));

    expect(container.querySelectorAll(".ui-chart__svg")).toHaveLength(1);
    expect(container.querySelector(".ui-chart__legend")?.textContent).toContain(
      "Bán lẻ"
    );
    expect(container.textContent).toContain("Luồng đang chạy");
  });

  it("mỗi KPI link tới đúng 4 màn", () => {
    const { container } = render(renderStory(Dashboard.Default));

    const hrefs = Array.from(
      container.querySelectorAll("a.ui-stat-card")
    ).map((anchor) => anchor.getAttribute("href"));

    expect(hrefs).toEqual(EXPECTED_HREFS);
  });

  it("Loading dùng skeleton của pattern; Empty là — + chưa tổng hợp", () => {
    const loading = render(renderStory(Dashboard.Loading));
    expect(loading.container.querySelector(".ui-chart--loading")).not.toBeNull();
    expect(
      loading.container.querySelectorAll('.ui-stat-card[aria-busy="true"]')
    ).toHaveLength(4);
    loading.unmount();

    const empty = render(renderStory(Dashboard.Empty));
    const values = Array.from(
      empty.container.querySelectorAll(".ui-stat-card__value")
    ).map((node) => node.textContent);
    expect(values).toEqual(["—", "—", "—", "—"]);
    expect(empty.container.textContent?.toLowerCase()).toContain(
      "chưa tổng hợp"
    );
    expect(empty.container.querySelector(".ui-chart__svg")).toBeNull();
    expect(empty.container.querySelector(".ui-error-state")).toBeNull();
    expect(empty.container.querySelector('[role="alert"]')).toBeNull();
  });

  it("Error dùng ErrorState + Thử lại và ẩn 4 thẻ + chart", () => {
    const { container } = render(renderStory(Dashboard.Error));

    expect(container.querySelector(".ui-error-state")).not.toBeNull();
    expect(container.querySelector('[role="alert"]')).not.toBeNull();
    expect(container.textContent).toContain("Thử lại");
    expect(container.querySelectorAll(".ui-stat-card")).toHaveLength(0);
    expect(container.querySelector(".ui-chart")).toBeNull();
  });

  it("axe — compact (toolbar Storybook) không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    document.documentElement.setAttribute("data-density", "compact");
    try {
      const { container } = render(renderStory(Dashboard.Default));
      expect(await axe(container)).toHaveNoViolations();
    } finally {
      document.documentElement.removeAttribute("data-density");
    }
  });
});
