import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Badge, CountBadge } from "./Badge";

describe("Badge / CountBadge", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Badge tone="neutral">Nháp</Badge>
        <Badge tone="success">Đã ghi sổ</Badge>
        <Badge tone="danger">Đã huỷ</Badge>
        <Badge tone="success" dot>
          Đang bán
        </Badge>
        <CountBadge count={0} />
        <CountBadge count={12} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Badge tone="warning">Chờ duyệt</Badge>
        <Badge tone="info">Đang giao</Badge>
        <Badge tone="primary">Mới</Badge>
        <CountBadge count={3} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("áp đúng class tông màu và hiển thị nội dung", () => {
    render(<Badge tone="danger">Đã huỷ</Badge>);
    const badge = screen.getByText("Đã huỷ");

    expect(badge.className).toContain("ui-badge--danger");
    expect(badge.textContent).toBe("Đã huỷ");
  });

  it("size sm/md áp đúng lớp kích thước (BR-26 ii)", () => {
    const { container } = render(
      <div>
        <Badge tone="success" size="sm">
          Nhỏ
        </Badge>
        <Badge tone="success" size="md">
          Vừa
        </Badge>
        <Badge tone="success">Mặc định</Badge>
      </div>
    );

    const [sm, md, byDefault] = Array.from(
      container.querySelectorAll(".ui-badge")
    );

    expect(sm.className).toContain("ui-badge--sm");
    expect(sm.className).not.toContain("ui-badge--md");
    expect(md.className).toContain("ui-badge--md");
    expect(byDefault.className).toContain("ui-badge--md");
  });

  it("dot thêm chấm trang trí", () => {
    const { container } = render(
      <Badge dot tone="success">
        Đang bán
      </Badge>
    );

    const dot = container.querySelector(".ui-badge__dot");
    expect(dot?.getAttribute("aria-hidden")).toBe("true");
  });

  it("CountBadge count=0 vẫn hiện dạng neutral", () => {
    render(<CountBadge count={0} />);
    const badge = screen.getByText("0");

    expect(badge.className).toContain("ui-count-badge--zero");
    expect(badge.textContent).toBe("0");
  });

  it("CountBadge count>0 dùng nền AA", () => {
    render(<CountBadge count={7} />);
    const badge = screen.getByText("7");

    expect(badge.className).not.toContain("ui-count-badge--zero");
  });
});
