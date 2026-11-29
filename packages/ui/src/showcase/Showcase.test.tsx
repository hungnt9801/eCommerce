import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as DanhSachDonHang from "./DanhSachDonHang.stories";
import * as FormPhieu from "./FormPhieu.stories";
import * as HopThoai from "./HopThoai.stories";

/**
 * Kiểm story "Mẫu màn" (S6 — BR-27): render **cả 3** story, axe 0 vi phạm ở
 * theme sáng và tối. Theme tối đặt trên `<html>` như Storybook (addon-themes);
 * `setup.ts` dọn `data-theme` sau mỗi ca.
 */
interface ShowcaseStory {
  name: string;
  story: unknown;
  /** `HopThoai` mở sẵn hộp thoại trong portal ⇒ chờ trước khi quét axe. */
  waitsForDialog?: boolean;
}

const SHOWCASE_STORIES: ShowcaseStory[] = [
  { name: "DanhSachDonHang", story: DanhSachDonHang.Default },
  { name: "FormPhieu", story: FormPhieu.Default },
  { name: "HopThoai", story: HopThoai.Default, waitsForDialog: true },
];

function renderShowcase(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Showcase story thiếu render()");
  return renderFn();
}

describe.each(SHOWCASE_STORIES)("Showcase — $name", ({ story, waitsForDialog }) => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const { container } = render(renderShowcase(story));

    expect(await axe(container)).toHaveNoViolations();

    if (waitsForDialog) {
      const dialog = await screen.findByRole("dialog");
      expect(await axe(dialog)).toHaveNoViolations();
    }
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const { container } = render(renderShowcase(story));

    expect(await axe(container)).toHaveNoViolations();

    if (waitsForDialog) {
      const dialog = await screen.findByRole("dialog");
      expect(await axe(dialog)).toHaveNoViolations();
    }
  });
});

describe("Showcase/DanhSachDonHang — nội dung", () => {
  it("cột tiền dùng lớp showcase-money (căn phải + chữ số đều)", () => {
    const { container } = render(renderShowcase(DanhSachDonHang.Default));

    expect(container.querySelectorAll("td.showcase-money").length).toBe(6);
  });

  it("khai báo S5 đúng chuỗi token --font-variant-numeric", () => {
    const { container } = render(renderShowcase(DanhSachDonHang.Default));
    const style = container.querySelector("style");

    expect(style?.textContent).toContain(
      "font-variant-numeric: var(--font-variant-numeric)"
    );
  });

  it("tab hiển thị CountBadge do story truyền", () => {
    const { container } = render(renderShowcase(DanhSachDonHang.Default));

    expect(container.querySelectorAll(".ui-count-badge").length).toBe(3);
  });
});
