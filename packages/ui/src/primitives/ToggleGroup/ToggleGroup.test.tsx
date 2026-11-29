import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { ToggleGroup, ToggleGroupItem } from "./ToggleGroup";

const LABELS = ["Nhập", "Xuất", "Kiểm"] as const;

function SingleGroup() {
  return (
    <ToggleGroup type="single" defaultValue="Nhập" aria-label="Chế độ nhập kho">
      {LABELS.map((label) => (
        <ToggleGroupItem key={label} value={label}>
          {label}
        </ToggleGroupItem>
      ))}
    </ToggleGroup>
  );
}

describe("ToggleGroup", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <SingleGroup />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <SingleGroup />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("click đổi mục chọn + aria-checked/data-state (BR-36)", async () => {
    const user = userEvent.setup();
    render(<SingleGroup />);

    // Kiểu `single` của Radix dùng ngữ nghĩa radio (role=radio, aria-checked).
    const nhap = screen.getByRole("radio", { name: "Nhập" });
    const xuat = screen.getByRole("radio", { name: "Xuất" });

    expect(nhap.getAttribute("aria-checked")).toBe("true");
    expect(nhap.getAttribute("data-state")).toBe("on");
    expect(xuat.getAttribute("aria-checked")).toBe("false");

    await user.click(xuat);

    expect(xuat.getAttribute("aria-checked")).toBe("true");
    expect(xuat.getAttribute("data-state")).toBe("on");
    expect(nhap.getAttribute("aria-checked")).toBe("false");
  });

  it("Enter chọn mục khi focus (BR-36/§4)", async () => {
    const user = userEvent.setup();
    render(<SingleGroup />);

    const xuat = screen.getByRole("radio", { name: "Xuất" });
    xuat.focus();
    await user.keyboard("{Enter}");

    expect(xuat.getAttribute("data-state")).toBe("on");
  });

  it("type=multiple giữ nhiều mục bật + aria-pressed", () => {
    render(
      <ToggleGroup
        type="multiple"
        defaultValue={["7", "30"]}
        aria-label="Khoảng thời gian"
      >
        <ToggleGroupItem value="7">7 ngày</ToggleGroupItem>
        <ToggleGroupItem value="30">30 ngày</ToggleGroupItem>
        <ToggleGroupItem value="90">90 ngày</ToggleGroupItem>
      </ToggleGroup>
    );

    const seven = screen.getByRole("button", { name: "7 ngày" });
    const thirty = screen.getByRole("button", { name: "30 ngày" });
    const ninety = screen.getByRole("button", { name: "90 ngày" });

    expect(seven.dataset.state).toBe("on");
    expect(seven.getAttribute("aria-pressed")).toBe("true");
    expect(thirty.dataset.state).toBe("on");
    expect(ninety.dataset.state).toBe("off");
    expect(ninety.getAttribute("aria-pressed")).toBe("false");
  });

  it("size sm áp lớp kích thước", () => {
    const { container } = render(
      <ToggleGroup type="single" size="sm" aria-label="Kiểu hiển thị">
        <ToggleGroupItem value="grid">Lưới</ToggleGroupItem>
      </ToggleGroup>
    );

    expect(
      container.querySelector(".ui-toggle-group--sm")
    ).not.toBeNull();
  });

  it("aria-label bắt buộc ở kiểu TS (BR-36)", () => {
    const element = (
      // @ts-expect-error — thiếu `aria-label` phải là lỗi biên dịch (BR-36/§5)
      <ToggleGroup type="single">
        <ToggleGroupItem value="a">A</ToggleGroupItem>
      </ToggleGroup>
    );

    expect(element).not.toBeNull();
  });
});
