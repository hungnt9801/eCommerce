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
    expect(
      container.querySelectorAll("td.ui-table__cell--numeric.showcase-money")
        .length
    ).toBe(6);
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

  it("bảng dùng Table ngữ nghĩa: <table> thật, header scope=col (BR-30)", () => {
    const { container } = render(renderShowcase(DanhSachDonHang.Default));

    expect(container.querySelectorAll("table.ui-table")).toHaveLength(1);

    const headers = container.querySelectorAll("th.ui-table__th");
    expect(headers).toHaveLength(5);
    headers.forEach((header) => {
      expect(header.getAttribute("scope")).toBe("col");
    });
  });

  it("cột mã đơn dùng Link (BR-40) và giữ 6 dòng dữ liệu", () => {
    render(renderShowcase(DanhSachDonHang.Default));

    expect(screen.getAllByRole("link", { name: /^DH-/ })).toHaveLength(6);
    expect(screen.getByRole("link", { name: "DH-1042" }).getAttribute("href")).toBe(
      "/don-hang/DH-1042"
    );
  });

  it("đầu trang dùng Breadcrumb: nav có nhãn + aria-current ở mục cuối", () => {
    render(renderShowcase(DanhSachDonHang.Default));

    const nav = screen.getByRole("navigation", { name: "Đường dẫn trang" });
    expect(nav).not.toBeNull();
    expect(screen.getByText("Danh sách").getAttribute("aria-current")).toBe("page");
  });

  it("khung danh sách bọc trong Card (BR-31)", () => {
    const { container } = render(renderShowcase(DanhSachDonHang.Default));

    expect(
      container.querySelectorAll(".ui-card.showcase-order-card")
    ).toHaveLength(1);
  });
});
