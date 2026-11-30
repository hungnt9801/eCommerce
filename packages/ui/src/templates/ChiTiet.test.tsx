import { render } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as ChiTiet from "../../stories/Templates/ChiTiet.stories";

/**
 * Mẫu trang chi tiết (`Templates/ChiTiet`, BR-24/BR-28): render story + axe
 * sáng/tối (0 vi phạm). Tab là **động theo trạng thái** — DonHang 5 tab,
 * PhieuKho 2 tab — nên đổi `tabs` prop ⇒ số tab đổi.
 */
interface TemplateStory {
  name: string;
  story: unknown;
  tabs: number;
}

const STORIES: TemplateStory[] = [
  { name: "DonHang", story: ChiTiet.DonHang, tabs: 5 },
  { name: "PhieuKho", story: ChiTiet.PhieuKho, tabs: 2 },
  { name: "Loading", story: ChiTiet.Loading, tabs: 5 },
  { name: "Error", story: ChiTiet.Error, tabs: 5 },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)(
  "Templates/ChiTiet — $name",
  ({ story, tabs }) => {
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

    it(`tab động theo trạng thái — ${tabs} tab`, () => {
      const { container } = render(renderStory(story));

      expect(
        container.querySelectorAll(".ui-page-tabs__link")
      ).toHaveLength(tabs);
    });
  }
);

describe("Templates/ChiTiet — cấu trúc BR-24", () => {
  it("có Breadcrumb, DetailLayout (main + rail) và Timeline ở rail", () => {
    const { container } = render(renderStory(ChiTiet.DonHang));

    expect(
      container.querySelector("nav.ui-breadcrumb, .ui-breadcrumb")
    ).not.toBeNull();
    expect(
      container.querySelector(".ui-detail-layout")
    ).not.toBeNull();
    expect(
      container.querySelector(".ui-detail-layout .ui-timeline")
    ).not.toBeNull();
  });
});
