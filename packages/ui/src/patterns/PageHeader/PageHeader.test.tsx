import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { PageHeader, type PageHeaderLabels } from "./PageHeader";

const labels: PageHeaderLabels = { breadcrumb: "Đường dẫn", back: "Quay lại" };

describe("PageHeader", () => {
  it("renders the breadcrumb with exactly one aria-current on the last entry", () => {
    render(
      <PageHeader
        labels={labels}
        breadcrumb={[
          { label: "Trang chủ", href: "/" },
          { label: "Hàng hoá", href: "/products" },
          { label: "Danh sách" },
        ]}
        title="Danh sách sản phẩm"
      />
    );

    const nav = screen.getByRole("navigation", { name: "Đường dẫn" });
    expect(nav).toBeTruthy();
    const current = nav.querySelectorAll("[aria-current='page']");
    expect(current).toHaveLength(1);
    expect(current[0].textContent).toBe("Danh sách");
  });

  it("renders the h1, description, back link and actions", () => {
    render(
      <PageHeader
        labels={labels}
        backHref="/products"
        title="Áo thun cotton"
        description="Mã hàng SP-0001"
        actions={<button type="button">Lưu</button>}
      />
    );

    expect(
      screen.getByRole("heading", { level: 1, name: "Áo thun cotton" })
    ).toBeTruthy();
    expect(screen.getByText("Mã hàng SP-0001")).toBeTruthy();
    expect(screen.getByRole("link", { name: "Quay lại" }).getAttribute("href")).toBe(
      "/products"
    );
    expect(screen.getByRole("button", { name: "Lưu" })).toBeTruthy();
  });

  it("skips the breadcrumb and actions when they are not supplied", () => {
    const { container } = render(
      <PageHeader labels={labels} title="Báo cáo doanh thu" />
    );
    expect(screen.queryByRole("navigation")).toBeNull();
    expect(container.querySelector(".ui-page-header__actions")).toBeNull();
  });

  it("has no axe violations in the light and dark themes", async () => {
    // One <header> per document: two banners would fail `landmark-no-duplicate-banner`.
    const light = render(
      <div data-theme="light">
        <PageHeader
          labels={labels}
          breadcrumb={[
            { label: "Trang chủ", href: "/" },
            { label: "Sản phẩm" },
          ]}
          title="Danh sách sản phẩm"
          description="Quản lý hàng hoá."
          actions={<button type="button">Thêm</button>}
        />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <PageHeader labels={labels} title="Danh sách sản phẩm" />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
