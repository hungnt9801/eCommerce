import { render, screen, within } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as Sua from "../../stories/Templates/CRUD/Sua.stories";

/**
 * Mẫu trang sửa (`Templates/CRUD/Sua`, BR-23/§3.6.2): render + axe sáng/tối.
 * Kiểm thêm `defaultValues` hiện ở ô, rail `updatedAt`, `Conflict` (Alert danger
 * + Tải lại), `Dirty` và `DeleteAction` mở `ConfirmDialog`.
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Default", story: Sua.Default },
  { name: "Dirty", story: Sua.Dirty },
  { name: "Conflict", story: Sua.Conflict },
  { name: "DeleteAction", story: Sua.DeleteAction },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/CRUD/Sua — $name", ({ story }) => {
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

describe("Templates/CRUD/Sua — cấu trúc §3.6.2", () => {
  it("hiện defaultValues và rail updatedAt; có nút Xoá ở rail", () => {
    const { container } = render(renderStory(Sua.Default));

    expect(
      screen.getByRole("heading", { level: 1, name: "Áo thun cotton" })
    ).not.toBeNull();
    expect(
      (screen.getByRole("textbox", { name: /Tên sản phẩm/ }) as HTMLInputElement)
        .value
    ).toBe("Áo thun cotton");
    expect(container.textContent).toContain("Cập nhật lần cuối");
    expect(container.textContent).toContain("Nguyễn Thu Hà");
    expect(
      screen.getByRole("button", { name: "Xoá sản phẩm" })
    ).not.toBeNull();
  });

  it("Dirty — ConfirmDialog rời trang", () => {
    render(renderStory(Sua.Dirty));

    const dialog = screen.getByRole("alertdialog");
    expect(dialog).not.toBeNull();
    expect(within(dialog).getByText("Rời trang?")).not.toBeNull();
    expect(screen.getByText("Chưa lưu")).not.toBeNull();
  });

  it("Conflict — Alert danger + nút Tải lại", () => {
    render(renderStory(Sua.Conflict));

    expect(
      screen.getByText("Dữ liệu đã thay đổi ở nơi khác")
    ).not.toBeNull();
    expect(screen.getByRole("button", { name: "Tải lại" })).not.toBeNull();
  });

  it("DeleteAction — ConfirmDialog xoá mở", () => {
    render(renderStory(Sua.DeleteAction));

    const dialog = screen.getByRole("alertdialog");
    expect(within(dialog).getByText("Xoá sản phẩm?")).not.toBeNull();
  });
});
