import { render, screen, within } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as Xoa from "../../stories/Templates/CRUD/Xoa.stories";

/**
 * Mẫu trang xoá (`Templates/CRUD/Xoa`, BR-23/§3.6.3): render + axe sáng/tối.
 * Kiểm thêm `ConfirmDialog` `requireTypedText` (nút xác nhận bị khoá tới khi gõ
 * đúng tên), trạng thái `pending` (chống bấm đúp) và lỗi còn mở hộp + mã lỗi.
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Default", story: Xoa.Default },
  { name: "RequireTyped", story: Xoa.RequireTyped },
  { name: "Pending", story: Xoa.Pending },
  { name: "Error", story: Xoa.Error },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/CRUD/Xoa — $name", ({ story }) => {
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

describe("Templates/CRUD/Xoa — cấu trúc §3.6.3", () => {
  it("trang chi tiết ngắn + hộp xác nhận mở", () => {
    const { container } = render(renderStory(Xoa.Default));

    // Hộp mở ⇒ Radix đặt `aria-hidden` lên nội dung trang; đọc tiêu đề qua DOM.
    expect(container.querySelector("h1")?.textContent).toBe("Xoá sản phẩm");
    expect(container.textContent).toContain("Áo thun cotton");
    expect(screen.getByRole("alertdialog")).not.toBeNull();
    expect(screen.getAllByRole("alertdialog")).toHaveLength(1);
  });

  it("RequireTyped — gõ đúng tên mới bật nút xoá", () => {
    render(renderStory(Xoa.RequireTyped));

    const dialog = screen.getByRole("alertdialog");
    expect(
      within(dialog).getByText("Gõ “Áo thun cotton” để xác nhận")
    ).not.toBeNull();

    const confirm = within(dialog).getByRole("button", { name: "Xoá" });
    expect((confirm as HTMLButtonElement).disabled).toBe(true);
  });

  it("Pending — nút xác nhận bận (chống bấm đúp)", () => {
    render(renderStory(Xoa.Pending));

    const dialog = screen.getByRole("alertdialog");
    const confirm = within(dialog).getByRole("button", { name: "Xoá" });
    expect((confirm as HTMLButtonElement).disabled).toBe(true);
    expect(confirm.getAttribute("aria-busy")).toBe("true");
  });

  it("Error — hộp còn mở kèm Alert danger + mã lỗi", () => {
    render(renderStory(Xoa.Error));

    const dialog = screen.getByRole("alertdialog");
    expect(
      within(dialog).getByText(
        "eCommerce:Catalog:0007 — Không xoá được vì sản phẩm còn tồn kho."
      )
    ).not.toBeNull();
  });
});
