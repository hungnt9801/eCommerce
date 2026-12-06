import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Button } from "../../primitives/Button/Button";
import { EmptyState } from "./EmptyState";

describe("EmptyState", () => {
  it("renders the required title as an h3 heading by default", () => {
    render(<EmptyState title="Chưa có dữ liệu" />);

    expect(
      screen.getByRole("heading", { level: 3, name: "Chưa có dữ liệu" })
    ).toBeTruthy();
  });

  it("is not announced as an alert", () => {
    const { container } = render(<EmptyState title="Chưa có dữ liệu" />);

    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.queryByRole("status")).toBeNull();
    expect(container.firstElementChild?.getAttribute("role")).toBeNull();
  });

  it("supports a custom heading level and compact size", () => {
    render(
      <EmptyState title="Không có kết quả" titleAs="h2" size="sm" />
    );

    expect(
      screen.getByRole("heading", { level: 2, name: "Không có kết quả" })
    ).toBeTruthy();
    expect(document.querySelector(".ui-empty-state--sm")).not.toBeNull();
  });

  it("renders description, optional icon (hidden) and action", async () => {
    const user = userEvent.setup();
    const onAction = vi.fn();

    render(
      <EmptyState
        title="Chưa có sản phẩm"
        description="Tạo sản phẩm đầu tiên để bắt đầu bán hàng."
        icon={<svg data-testid="empty-icon" />}
        action={
          <Button type="button" variant="primary" onClick={onAction}>
            Tạo sản phẩm
          </Button>
        }
      />
    );

    expect(
      screen.getByText("Tạo sản phẩm đầu tiên để bắt đầu bán hàng.")
    ).toBeTruthy();
    expect(screen.getByTestId("empty-icon").parentElement?.getAttribute("aria-hidden")).toBe(
      "true"
    );

    await user.click(screen.getByRole("button", { name: "Tạo sản phẩm" }));
    expect(onAction).toHaveBeenCalledTimes(1);
  });

  it("spreads rest attributes onto the root", () => {
    render(<EmptyState title="Trống" data-testid="empty-root" id="empty" />);

    const root = screen.getByTestId("empty-root");
    expect(root.id).toBe("empty");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <EmptyState
          title="Chưa có dữ liệu"
          description="Mô tả"
          action={
            <Button type="button" variant="primary">
              Tạo mới
            </Button>
          }
        />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <EmptyState title="Chưa có dữ liệu" description="Mô tả" />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
