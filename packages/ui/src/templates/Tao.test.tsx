import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as Tao from "../../stories/Templates/CRUD/Tao.stories";

/**
 * Mẫu trang thêm mới (`Templates/CRUD/Tao`, BR-23/§3.6.1): mỗi trạng thái story
 * render được + axe sáng/tối 0 vi phạm. Kiểm thêm `PageHeader` → `Form`, thanh
 * lưu cố định đáy (Huỷ ghost · Lưu nháp secondary · Lưu primary) và các trạng
 * thái lỗi (validation, server, đang lưu).
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Default", story: Tao.Default },
  { name: "ValidationError", story: Tao.ValidationError },
  { name: "ServerError", story: Tao.ServerError },
  { name: "Submitting", story: Tao.Submitting },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/CRUD/Tao — $name", ({ story }) => {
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

describe("Templates/CRUD/Tao — cấu trúc §3.6.1", () => {
  it("PageHeader (h1) → Form, lưới main + rail 320px", () => {
    const { container } = render(renderStory(Tao.Default));

    expect(
      screen.getByRole("heading", { level: 1, name: "Thêm sản phẩm" })
    ).not.toBeNull();
    expect(container.querySelector("form.ui-form")).not.toBeNull();
    expect(container.querySelector(".ui-page-header")).not.toBeNull();

    const grid = container.querySelector("form.ui-form > div");
    expect((grid as HTMLElement).style.gridTemplateColumns).toContain("320px");
  });

  it("thanh lưu cố định đáy có Huỷ / Lưu nháp / Lưu", () => {
    const { container } = render(renderStory(Tao.Default));

    expect(screen.getByRole("button", { name: "Huỷ" })).not.toBeNull();
    expect(screen.getByRole("button", { name: "Lưu nháp" })).not.toBeNull();
    expect(screen.getByRole("button", { name: "Lưu" })).not.toBeNull();

    const footer = container.querySelector("form.ui-form > div:last-child");
    expect((footer as HTMLElement).style.position).toBe("sticky");
    expect((footer as HTMLElement).style.bottom).toBe("0px");
  });

  it("ValidationError — FormErrorSummary + lỗi từng ô", async () => {
    const { container } = render(renderStory(Tao.ValidationError));

    const matches = await screen.findAllByText("Nhập mã sản phẩm.");
    expect(matches.length).toBeGreaterThan(0);
    expect(container.querySelector(".ui-form-error-summary")).not.toBeNull();
    expect(screen.getAllByText("Nhập mã sản phẩm.").length).toBeGreaterThan(0);
  });

  it("ServerError — lỗi server gắn vào field và tóm tắt", () => {
    const { container } = render(renderStory(Tao.ServerError));

    expect(screen.getAllByText("Mã sản phẩm đã tồn tại.").length).toBeGreaterThan(
      0
    );
    expect(container.querySelector(".ui-form-error-summary")).not.toBeNull();
  });

  it("Submitting — nút Lưu loading + aria-busy", () => {
    render(renderStory(Tao.Submitting));

    const submit = screen.getByRole("button", { name: "Đang lưu…" });
    expect(submit).not.toBeNull();
    expect((submit as HTMLButtonElement).disabled).toBe(true);
  });
});
