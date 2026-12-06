import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Steps, type StepItem, type StepsLabels } from "./Steps";

const LABELS: StepsLabels = {
  statusComplete: "Hoàn thành",
  statusCurrent: "Đang thực hiện",
  statusUpcoming: "Chưa tới",
  statusError: "Có lỗi",
};

const ITEMS: StepItem[] = [
  { title: "Kết nối", status: "complete" },
  { title: "Xác thực", description: "Đăng nhập sàn", status: "current" },
  { title: "Đồng bộ", status: "upcoming" },
];

function BasicSteps() {
  return (
    <Steps aria-label="Tiến trình kết nối sàn" items={ITEMS} labels={LABELS} />
  );
}

describe("Steps", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <BasicSteps />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <BasicSteps />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("bước current có aria-current=step (BR-38)", () => {
    render(<BasicSteps />);

    const current = screen.getByText("Xác thực").closest("li");
    expect(current?.getAttribute("aria-current")).toBe("step");

    const complete = screen.getByText("Kết nối").closest("li");
    expect(complete?.getAttribute("aria-current")).toBeNull();
  });

  it("trạng thái không chỉ bằng màu — chữ cho screen reader + icon ẩn (BR-38)", () => {
    const { container } = render(
      <Steps
        aria-label="Tiến trình phát hành"
        items={[
          { title: "Tạo lô", status: "complete" },
          { title: "Ký số", status: "error" },
          { title: "Phát hành", status: "upcoming" },
        ]}
        labels={LABELS}
      />
    );

    expect(screen.getByText("Hoàn thành")).not.toBeNull();
    expect(screen.getByText("Có lỗi")).not.toBeNull();
    expect(screen.getByText("Chưa tới")).not.toBeNull();

    const markers = container.querySelectorAll(".ui-steps__marker");
    markers.forEach((marker) => {
      expect(marker.getAttribute("aria-hidden")).toBe("true");
    });
  });

  it("orientation dọc áp lớp bố cục", () => {
    const { container } = render(
      <Steps
        aria-label="Tiến trình dọc"
        items={ITEMS}
        labels={LABELS}
        orientation="vertical"
      />
    );

    expect(container.querySelector(".ui-steps--vertical")).not.toBeNull();
  });

  it("onStepClick gọi khi bấm bước không phải upcoming (BR-38/§4)", async () => {
    const user = userEvent.setup();
    const onStepClick = vi.fn();
    render(
      <Steps
        aria-label="Tiến trình kết nối sàn"
        items={ITEMS}
        labels={LABELS}
        onStepClick={onStepClick}
      />
    );

    await user.click(screen.getByRole("button", { name: "Kết nối" }));

    expect(onStepClick).toHaveBeenCalledTimes(1);
    expect(onStepClick.mock.calls[0]?.[0]).toBe(0);
  });

  it("bước upcoming bị vô hiệu khi có onStepClick", () => {
    render(
      <Steps
        aria-label="Tiến trình kết nối sàn"
        items={ITEMS}
        labels={LABELS}
        onStepClick={() => {}}
      />
    );

    const upcoming = screen.getByRole("button", { name: "Đồng bộ" });
    expect((upcoming as HTMLButtonElement).disabled).toBe(true);
  });
});
