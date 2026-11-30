import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as DanhSach from "../../stories/Templates/CRUD/DanhSach.stories";

/**
 * Mẫu trang danh sách (`Templates/CRUD/DanhSach`, BR-23/BR-28): render **mỗi**
 * trạng thái story rồi quét axe ở theme sáng + tối (0 vi phạm). `1000Rows` bật
 * ảo hoá nạp muộn nên chờ một nhịp cho chunk `DataTableVirtual` gắn xong.
 */
interface TemplateStory {
  name: string;
  story: unknown;
  settle?: boolean;
}

const STORIES: TemplateStory[] = [
  { name: "20Rows", story: DanhSach.Rows20 },
  { name: "1000Rows", story: DanhSach.Rows1000, settle: true },
  { name: "Loading", story: DanhSach.Loading },
  { name: "Empty", story: DanhSach.Empty },
  { name: "EmptyFiltered", story: DanhSach.EmptyFiltered },
  { name: "Error", story: DanhSach.Error },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)(
  "Templates/CRUD/DanhSach — $name",
  ({ story, settle }) => {
    it("axe — theme sáng không vi phạm", async () => {
      document.documentElement.setAttribute("data-theme", "light");
      const { container } = render(renderStory(story));
      if (settle) await new Promise((resolve) => setTimeout(resolve, 0));

      expect(await axe(container)).toHaveNoViolations();
    });

    it("axe — theme tối không vi phạm", async () => {
      document.documentElement.setAttribute("data-theme", "dark");
      const { container } = render(renderStory(story));
      if (settle) await new Promise((resolve) => setTimeout(resolve, 0));

      expect(await axe(container)).toHaveNoViolations();
    });
  }
);

describe("Templates/CRUD/DanhSach — thứ tự BR-23", () => {
  it("PageHeader → PageTabs → FilterBar → toolbar (Pagination) → BulkActionBar → DataTable → Pagination đáy", () => {
    const { container } = render(renderStory(DanhSach.Rows20));
    const html = container.innerHTML;

    const header = html.indexOf("ui-page-header");
    const tabs = html.indexOf("ui-page-tabs");
    const filter = html.indexOf("ui-filterbar");
    const toolbarPagination = html.indexOf("ui-pagination");
    const bulk = html.indexOf("ui-bulk-actions");
    const table = html.indexOf("ui-datatable");
    const bottomPagination = html.lastIndexOf("ui-pagination");

    expect(header).toBeGreaterThanOrEqual(0);
    expect(tabs).toBeGreaterThan(header);
    expect(filter).toBeGreaterThan(tabs);
    expect(toolbarPagination).toBeGreaterThan(filter);
    expect(bulk).toBeGreaterThan(toolbarPagination);
    expect(table).toBeGreaterThan(bulk);
    expect(bottomPagination).toBeGreaterThan(table);
  });

  it("có ExportButton + nút chính Thêm mới và dòng tổng", () => {
    const { container } = render(renderStory(DanhSach.Rows20));

    expect(
      screen.getByRole("button", { name: /Xuất dữ liệu/ })
    ).not.toBeNull();
    expect(
      screen.getByRole("button", { name: "Thêm mới" })
    ).not.toBeNull();
    // Dòng tổng của DataTable (`<tfoot>`) có nhãn "Tổng".
    expect(
      container.querySelector(".ui-datatable tfoot")?.textContent
    ).toContain("Tổng");
  });

  it("chọn dòng ⇒ BulkActionBar hiện; 20Rows chọn sẵn 2 dòng", () => {
    render(renderStory(DanhSach.Rows20));

    expect(screen.getByText("Đã chọn 2")).not.toBeNull();
  });
});
