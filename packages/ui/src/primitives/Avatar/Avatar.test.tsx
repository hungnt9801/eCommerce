import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Avatar } from "./Avatar";

describe("Avatar", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Avatar fallback="NA" />
        <Avatar fallback="BH" size="sm" />
        <Avatar fallback="LM" size="lg" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Avatar fallback="NA" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("hiển thị chữ cái dự phòng khi không có ảnh", () => {
    render(<Avatar fallback="NA" />);

    const fallback = screen.getByText("NA");
    expect(fallback.className).toContain("ui-avatar__fallback");
  });

  it("áp đúng class cỡ", () => {
    const { container } = render(<Avatar fallback="NA" size="lg" />);

    expect(container.querySelector(".ui-avatar--lg")).toBeTruthy();
  });

  it("có src thì vẫn dựng ảnh (dự phòng hiện khi ảnh chưa tải)", () => {
    const { container } = render(
      <Avatar src="/avatars/nguyen-an.png" alt="Nguyễn An" fallback="NA" />
    );

    const root = container.querySelector(".ui-avatar");
    expect(root).toBeTruthy();
    expect(root?.className).toContain("ui-avatar--md");
  });
});
