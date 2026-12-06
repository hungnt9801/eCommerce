import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Timeline, type TimelineLabels } from "./Timeline";

const labels: TimelineLabels = {
  empty: "Chưa có hoạt động",
  loadMore: "Xem thêm",
  retry: "Thử lại",
  error: "Có lỗi xảy ra",
  loading: "Đang tải…",
  tone: (tone) =>
    ({
      info: "Thông tin",
      success: "Hoàn tất",
      warning: "Cảnh báo",
      danger: "Lỗi",
    })[tone],
};

const items = [
  {
    id: "1",
    time: "2026-11-04T10:30:00+07:00",
    title: "Tạo đơn hàng",
    actor: "Nguyễn An",
    tone: "success" as const,
  },
  {
    id: "2",
    time: "2026-11-04T14:20:00+07:00",
    title: "Giao vận bị hoãn",
    actor: "GHN",
    tone: "warning" as const,
  },
];

describe("Timeline", () => {
  it("renders a semantic ordered list with machine-readable times", () => {
    const { container } = render(<Timeline items={items} labels={labels} />);
    expect(container.querySelector("ol.ui-timeline__list")).not.toBeNull();
    expect(container.querySelectorAll("li.ui-timeline__item")).toHaveLength(2);

    const time = screen.getByText("04/11/2026 10:30");
    expect(time.tagName).toBe("TIME");
    expect(time.getAttribute("dateTime")).toBe("2026-11-04T10:30:00+07:00");
  });

  it("shows the tone as an icon plus a word, not colour alone", () => {
    render(<Timeline items={items} labels={labels} />);
    expect(screen.getByText("Hoàn tất")).toBeTruthy();
    expect(screen.getByText("Cảnh báo")).toBeTruthy();
    expect(
      document.querySelector(".ui-timeline__dot--success")
    ).not.toBeNull();
  });

  it("shows three skeleton entries and a status while loading", () => {
    const { container } = render(
      <Timeline items={[]} loading labels={labels} />
    );
    const root = container.querySelector(".ui-timeline");
    expect(root?.getAttribute("aria-busy")).toBe("true");
    expect(screen.getByRole("status").textContent).toBe("Đang tải…");
    expect(container.querySelectorAll("li.ui-timeline__item")).toHaveLength(3);
    expect(container.querySelector("ol")?.getAttribute("aria-hidden")).toBe(
      "true"
    );
  });

  it("shows the empty message when there is no activity", () => {
    render(<Timeline items={[]} labels={labels} />);
    expect(screen.getByText("Chưa có hoạt động")).toBeTruthy();
  });

  it("announces an error and retries", async () => {
    const user = userEvent.setup();
    const onRetry = vi.fn();
    render(
      <Timeline items={[]} error onRetry={onRetry} labels={labels} />
    );
    expect(screen.getByRole("alert").textContent).toContain("Có lỗi xảy ra");
    await user.click(screen.getByRole("button", { name: "Thử lại" }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });

  it("calls onLoadMore from the ghost button when more pages exist", async () => {
    const user = userEvent.setup();
    const onLoadMore = vi.fn();
    render(
      <Timeline
        items={items}
        hasMore
        onLoadMore={onLoadMore}
        labels={labels}
      />
    );
    await user.click(screen.getByRole("button", { name: "Xem thêm" }));
    expect(onLoadMore).toHaveBeenCalledTimes(1);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <Timeline items={items} labels={labels} />
        </div>
        <div data-theme="dark">
          <Timeline items={items} hasMore onLoadMore={() => {}} labels={labels} />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
