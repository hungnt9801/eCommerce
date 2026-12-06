import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import {
  Breadcrumb,
  BreadcrumbCurrent,
  BreadcrumbItem,
  BreadcrumbLink,
} from "./Breadcrumb";

const ITEMS = [
  { label: "Trang chủ", href: "/" },
  { label: "Hàng hoá", href: "/hang-hoa" },
  { label: "Chi tiết" },
];

describe("Breadcrumb", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Breadcrumb aria-label="Đường dẫn" items={ITEMS} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Breadcrumb aria-label="Đường dẫn" items={ITEMS} maxItems={2} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("nav có aria-label và body là <ol> (BR-33)", () => {
    const { container } = render(
      <Breadcrumb aria-label="Đường dẫn" items={ITEMS} />
    );

    const nav = screen.getByRole("navigation", { name: "Đường dẫn" });
    expect(nav).not.toBeNull();
    expect(container.querySelector("nav > ol")).not.toBeNull();
  });

  it("mục cuối có aria-current=page và không phải link", () => {
    render(<Breadcrumb aria-label="Đường dẫn" items={ITEMS} />);

    const current = screen.getByText("Chi tiết");
    expect(current.getAttribute("aria-current")).toBe("page");
    expect(current.tagName).not.toBe("A");
  });

  it("dấu phân cách là aria-hidden", () => {
    const { container } = render(
      <Breadcrumb aria-label="Đường dẫn" items={ITEMS} />
    );

    const separators = container.querySelectorAll(".ui-breadcrumb__sep");
    expect(separators.length).toBeGreaterThan(0);
    for (const separator of separators) {
      expect(separator.getAttribute("aria-hidden")).toBe("true");
    }
  });

  it("maxItems gộp giữa thành … nhưng giữ mục đầu và cuối", () => {
    render(
      <Breadcrumb aria-label="Đường dẫn" items={ITEMS} maxItems={2} />
    );

    expect(screen.getByText("Trang chủ")).not.toBeNull();
    expect(screen.getByText("Chi tiết").getAttribute("aria-current")).toBe("page");
    expect(screen.queryByText("Hàng hoá")).toBeNull();
    expect(screen.getByText("…")).not.toBeNull();
  });

  it("hỗ trợ ghép children", () => {
    render(
      <Breadcrumb aria-label="Đường dẫn">
        <BreadcrumbItem>
          <BreadcrumbLink href="/">Trang chủ</BreadcrumbLink>
        </BreadcrumbItem>
        <BreadcrumbItem>
          <BreadcrumbCurrent>Chi tiết</BreadcrumbCurrent>
        </BreadcrumbItem>
      </Breadcrumb>
    );

    expect(screen.getByRole("link", { name: "Trang chủ" }).getAttribute("href")).toBe("/");
    expect(screen.getByText("Chi tiết").getAttribute("aria-current")).toBe("page");
  });
});
