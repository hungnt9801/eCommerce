import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as BaoCao from "../../stories/Templates/BaoCao.stories";

/**
 * Mẫu trang Báo cáo doanh thu (`Templates/BaoCao`, BR-21/BR-24): render từng
 * story rồi quét axe ở theme sáng + tối (0 vi phạm) và kiểm cấu trúc — đủ
 * `PageHeader`, form lọc (`DateRange` + nguồn + `theoThang`), 4 `StatCard`
 * (`size="md"`), `Chart`, `DataTable`, `ExportButton`.
 *
 * `Empty` **không** dùng `ErrorState` (báo "chưa tổng hợp" bằng `Alert info`
 * + bảng rỗng); `Error` mới dùng `ErrorState` + "Thử lại".
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Default", story: BaoCao.Default },
  { name: "Loading", story: BaoCao.Loading },
  { name: "Empty", story: BaoCao.Empty },
  { name: "Error", story: BaoCao.Error },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/BaoCao — $name", ({ story }) => {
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

describe("Templates/BaoCao — cấu trúc BR-21", () => {
  it("PageHeader + DateRange + 4 StatCard md + Chart + DataTable + ExportButton", () => {
    const { container } = render(renderStory(BaoCao.Default));

    expect(container.querySelector(".ui-page-header")).not.toBeNull();

    const cards = container.querySelectorAll(".ui-stat-card");
    expect(cards).toHaveLength(4);
    cards.forEach((card) => expect(card.getAttribute("data-size")).toBe("md"));

    expect(container.querySelectorAll(".ui-chart__svg")).toHaveLength(1);
    expect(container.querySelector(".ui-datatable")).not.toBeNull();
    expect(container.querySelector(".ui-export")).not.toBeNull();

    const rangeTrigger = screen.getByRole("button", { name: /Khoảng ngày/ });
    expect(rangeTrigger.textContent).toContain("01/12/2026");
    expect(rangeTrigger.textContent).toContain("30/12/2026");
  });

  it("form lọc giữ tên tham số tu/den/nguon/theoThang, không submit API", () => {
    const { container } = render(renderStory(BaoCao.Default));

    expect(
      container.querySelector('input[name="tu"]')?.getAttribute("value")
    ).toBe("2026-12-01");
    expect(
      container.querySelector('input[name="den"]')?.getAttribute("value")
    ).toBe("2026-12-30");
    expect(container.querySelector('select[name="nguon"]')).not.toBeNull();
    expect(
      container.querySelector('input[name="theoThang"]')
    ).not.toBeNull();
  });

  it("Default hiện số và bảng; Empty báo chưa tổng hợp, không phải lỗi", () => {
    const full = render(renderStory(BaoCao.Default));
    expect(
      full.container.querySelector(".ui-stat-card__value")?.textContent
    ).toBe("486.200.000");
    expect(full.container.querySelector(".ui-datatable")?.textContent).toContain(
      "02/12/2026"
    );
    full.unmount();

    const empty = render(renderStory(BaoCao.Empty));
    expect(empty.container.querySelector(".ui-error-state")).toBeNull();
    expect(empty.container.querySelector('[role="alert"]')).toBeNull();
    expect(empty.container.querySelector(".ui-alert--info")).not.toBeNull();
    expect(empty.container.textContent?.toLowerCase()).toContain(
      "chưa tổng hợp"
    );
    const values = Array.from(
      empty.container.querySelectorAll(".ui-stat-card__value")
    ).map((node) => node.textContent);
    expect(values).toEqual(["—", "—", "—", "—"]);
  });

  it("Loading dùng skeleton; Error dùng ErrorState + Thử lại", () => {
    const loading = render(renderStory(BaoCao.Loading));
    expect(
      loading.container.querySelectorAll(".ui-stat-card__value-skeleton")
    ).toHaveLength(4);
    expect(loading.container.querySelector(".ui-chart--loading")).not.toBeNull();
    expect(
      loading.container.querySelector('.ui-datatable [role="status"]')
    ).not.toBeNull();
    loading.unmount();

    const error = render(renderStory(BaoCao.Error));
    expect(error.container.querySelector(".ui-error-state")).not.toBeNull();
    expect(error.container.querySelector('[role="alert"]')).not.toBeNull();
    expect(error.container.textContent).toContain("Thử lại");
    expect(error.container.querySelector(".ui-datatable")).toBeNull();
    expect(error.container.querySelector(".ui-chart")).toBeNull();
  });

  it("axe — compact (toolbar Storybook) không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    document.documentElement.setAttribute("data-density", "compact");
    try {
      const { container } = render(renderStory(BaoCao.Default));
      expect(await axe(container)).toHaveNoViolations();
    } finally {
      document.documentElement.removeAttribute("data-density");
    }
  });
});
