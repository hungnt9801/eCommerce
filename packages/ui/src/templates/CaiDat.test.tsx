import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as CaiDat from "../../stories/Templates/CaiDat.stories";

/**
 * Mẫu trang cài đặt (`Templates/CaiDat`, BR-23/§3.6.5): render + axe sáng/tối.
 * Kiểm thêm menu trái (mục chọn `aria-current`), **mỗi Card một nút lưu**,
 * `dirty` chỉ báo trong Card, `Saved` phát `Toast`, `Loading` dùng
 * `PageSkeleton variant="form"`.
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Default", story: CaiDat.Default },
  { name: "Dirty", story: CaiDat.Dirty },
  { name: "Saved", story: CaiDat.Saved },
  { name: "Loading", story: CaiDat.Loading },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/CaiDat — $name", ({ story }) => {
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

describe("Templates/CaiDat — cấu trúc §3.6.5", () => {
  it("menu trái 4 mục, mục chọn có aria-current", () => {
    render(renderStory(CaiDat.Default));

    const nav = screen.getByRole("navigation", { name: "Mục cài đặt" });
    expect(nav).not.toBeNull();
    expect(nav.querySelectorAll("button")).toHaveLength(4);

    const active = screen.getByRole("button", { name: "Cửa hàng" });
    expect(active.getAttribute("aria-current")).toBe("page");
  });

  it("mỗi Card có nút lưu riêng; Default chưa dirty nên khoá", () => {
    const { container } = render(renderStory(CaiDat.Default));

    expect(container.querySelectorAll(".ui-card")).toHaveLength(2);
    const saves = screen.getAllByRole("button", { name: "Lưu" });
    expect(saves).toHaveLength(2);
    for (const save of saves) {
      expect((save as HTMLButtonElement).disabled).toBe(true);
    }
  });

  it("Dirty — chỉ báo nằm trong Card, nút lưu bật", () => {
    render(renderStory(CaiDat.Dirty));

    expect(screen.getAllByText("Chưa lưu")).toHaveLength(2);
    const saves = screen.getAllByRole("button", { name: "Lưu" });
    for (const save of saves) {
      expect((save as HTMLButtonElement).disabled).toBe(false);
    }
  });

  it("Saved — phát Toast thành công", async () => {
    render(renderStory(CaiDat.Saved));

    expect(
      await screen.findByText("Đã lưu cài đặt cửa hàng.")
    ).not.toBeNull();
  });

  it("Loading — PageSkeleton form, không dựng menu", () => {
    const { container } = render(renderStory(CaiDat.Loading));

    expect(container.querySelector(".ui-page-skeleton--form")).not.toBeNull();
    expect(screen.queryByRole("navigation", { name: "Mục cài đặt" })).toBeNull();
  });
});
