import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { ErrorState } from "./ErrorState";

describe("ErrorState", () => {
  it("announces as an alert with the required title", () => {
    render(<ErrorState title="Không tải được dữ liệu" />);

    const alert = screen.getByRole("alert");
    expect(alert).toBeTruthy();
    expect(alert.textContent).toContain("Không tải được dữ liệu");
  });

  it("shows the message, code and detail points", () => {
    render(
      <ErrorState
        title="Có lỗi xảy ra"
        description="Thử lại sau ít phút."
        code="eCommerce:Order:1001"
        details={["Đơn hàng đã bị khoá.", "Kiểm tra quyền của bạn."]}
      />
    );

    expect(screen.getByText("Thử lại sau ít phút.")).toBeTruthy();
    const code = screen.getByText("eCommerce:Order:1001");
    expect(code.className).toContain("ui-error-state__code");
    expect(screen.getAllByRole("listitem")).toHaveLength(2);
  });

  it("calls onRetry once per click and blocks repeats while retrying", async () => {
    const user = userEvent.setup();
    const onRetry = vi.fn();

    const { rerender } = render(
      <ErrorState title="Lỗi" onRetry={onRetry} retryLabel="Thử lại" />
    );

    await user.click(screen.getByRole("button", { name: "Thử lại" }));
    expect(onRetry).toHaveBeenCalledTimes(1);

    rerender(
      <ErrorState
        title="Lỗi"
        onRetry={onRetry}
        retryLabel="Thử lại"
        retrying
        retryingLabel="Đang thử lại…"
      />
    );

    const button = screen.getByRole("button", { name: "Đang thử lại…" });
    expect(button).toHaveProperty("disabled", true);
    expect(button.getAttribute("aria-busy")).toBe("true");

    await user.click(button);
    expect(onRetry).toHaveBeenCalledTimes(1);
  });

  it("does not render a retry button without onRetry", () => {
    render(<ErrorState title="Lỗi" />);

    expect(screen.queryByRole("button")).toBeNull();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <ErrorState
          title="Không tải được dữ liệu"
          description="Vui lòng thử lại."
          code="eCommerce:Load:500"
          onRetry={() => undefined}
          retryLabel="Thử lại"
        />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <ErrorState title="Không tải được dữ liệu" code="eCommerce:Load:500" />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
