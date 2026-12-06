import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Tabs, TabsContent, TabsList, TabsTrigger } from "./Tabs";

function TabsSample() {
  return (
    <Tabs defaultValue="all">
      <TabsList aria-label="Lọc đơn hàng">
        <TabsTrigger value="all" count={12}>
          Tất cả
        </TabsTrigger>
        <TabsTrigger value="pending" count={3}>
          Chờ duyệt
        </TabsTrigger>
        <TabsTrigger value="done">Hoàn tất</TabsTrigger>
      </TabsList>
      <TabsContent value="all">Nội dung tất cả</TabsContent>
      <TabsContent value="pending">Nội dung chờ duyệt</TabsContent>
      <TabsContent value="done">Nội dung hoàn tất</TabsContent>
    </Tabs>
  );
}

describe("Tabs", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <TabsSample />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <TabsSample />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("ArrowRight/ArrowLeft di chuyển và kích hoạt tab", async () => {
    const user = userEvent.setup();
    render(<TabsSample />);
    const tabs = screen.getAllByRole("tab");

    tabs[0].focus();
    expect(tabs[0].getAttribute("aria-selected")).toBe("true");

    await user.keyboard("{ArrowRight}");
    expect(document.activeElement).toBe(tabs[1]);
    expect(tabs[1].getAttribute("aria-selected")).toBe("true");

    await user.keyboard("{ArrowLeft}");
    expect(document.activeElement).toBe(tabs[0]);
    expect(tabs[0].getAttribute("aria-selected")).toBe("true");
  });

  it("Home/End nhảy về tab đầu/cuối", async () => {
    const user = userEvent.setup();
    render(<TabsSample />);
    const tabs = screen.getAllByRole("tab");
    tabs[0].focus();

    await user.keyboard("{End}");
    expect(document.activeElement).toBe(tabs[2]);
    expect(tabs[2].getAttribute("aria-selected")).toBe("true");

    await user.keyboard("{Home}");
    expect(document.activeElement).toBe(tabs[0]);
    expect(tabs[0].getAttribute("aria-selected")).toBe("true");
  });

  it("count render CountBadge trong trigger", () => {
    render(<TabsSample />);

    const badge = screen.getByText("12");
    expect(badge.className).toContain("ui-count-badge");
  });

  it("chỉ hiển thị nội dung tab đang chọn", () => {
    render(<TabsSample />);

    expect(screen.getByText("Nội dung tất cả")).toBeTruthy();
    expect(screen.queryByText("Nội dung chờ duyệt")).toBeNull();
  });
});
