import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Progress, ProgressCircle } from "./Progress";

describe("Progress", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Progress value={40} label="Đang tải" showValue />
        <Progress value={100} label="Xong" tone="success" />
        <Progress value={null} label="Không xác định" />
        <ProgressCircle value={25} label="Vòng" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Progress value={60} label="Đang đồng bộ" tone="danger" showValue />
        <ProgressCircle value={75} label="Vòng đồng bộ" size={20} tone="success" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("aria-valuenow/aria-valuemax theo value/max (BR-34)", () => {
    render(<Progress value={40} max={200} label="Tiến độ" />);

    const bar = screen.getByRole("progressbar", { name: "Tiến độ" });
    expect(bar.getAttribute("aria-valuenow")).toBe("40");
    expect(bar.getAttribute("aria-valuemax")).toBe("200");
    expect(bar.getAttribute("aria-valuemin")).toBe("0");
  });

  it("showValue hiển thị n% tabular", () => {
    render(<Progress value={37} label="Tiến độ" showValue />);

    expect(screen.getByText("37%")).not.toBeNull();
  });

  it("value=null là không xác định, không có aria-valuenow", () => {
    render(<Progress value={null} label="Đang tải" />);

    const bar = screen.getByRole("progressbar", { name: "Đang tải" });
    expect(bar.getAttribute("data-state")).toBe("indeterminate");
    expect(bar.getAttribute("aria-valuenow")).toBeNull();
  });

  it("ProgressCircle có vai trò progressbar và aria-valuenow", () => {
    render(<ProgressCircle value={25} label="Vòng" size={16} />);

    const ring = screen.getByRole("progressbar", { name: "Vòng" });
    expect(ring.getAttribute("aria-valuenow")).toBe("25");
    expect(ring.getAttribute("aria-valuemax")).toBe("100");
  });

  it("tsc bắt buộc label (BR-34)", () => {
    // @ts-expect-error — thiếu `label` bắt buộc.
    const invalid = <Progress value={10} />;
    void invalid;
    expect(true).toBe(true);
  });
});
