import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Alert } from "./Alert";

describe("Alert", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Alert tone="info" title="Thông tin">
          Đang đồng bộ.
        </Alert>
        <Alert tone="success" title="Thành công">
          Đã lưu.
        </Alert>
        <Alert
          tone="warning"
          title="Cảnh báo"
          onDismiss={() => undefined}
          labels={{ dismiss: "Đóng" }}
        >
          Tồn kho thấp.
        </Alert>
        <Alert tone="danger" title="Lỗi">
          Mất kết nối.
        </Alert>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Alert tone="warning" title="Cảnh báo">
          Tồn kho thấp.
        </Alert>
        <Alert tone="danger" title="Lỗi">
          Mất kết nối.
        </Alert>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("tone danger/warning dùng role=alert, info/success dùng role=status (BR-32)", () => {
    render(
      <>
        <Alert tone="danger" title="Lỗi">
          A
        </Alert>
        <Alert tone="warning" title="Cảnh báo">
          B
        </Alert>
        <Alert tone="info" title="Thông tin">
          C
        </Alert>
        <Alert tone="success" title="Xong">
          D
        </Alert>
      </>
    );

    expect(screen.getAllByRole("alert")).toHaveLength(2);
    expect(screen.getAllByRole("status")).toHaveLength(2);
  });

  it("nút đóng dùng nhãn labels.dismiss và gọi onDismiss", async () => {
    const user = userEvent.setup();
    const onDismiss = vi.fn();

    render(
      <Alert
        tone="info"
        title="Thông tin"
        onDismiss={onDismiss}
        labels={{ dismiss: "Đóng thông báo" }}
      >
        Nội dung
      </Alert>
    );

    await user.click(screen.getByRole("button", { name: "Đóng thông báo" }));
    expect(onDismiss).toHaveBeenCalledTimes(1);
  });

  it("tsc bắt buộc labels.dismiss khi có onDismiss (BR-32)", () => {
    // @ts-expect-error — thiếu `labels.dismiss` khi đã có `onDismiss`.
    const invalid = <Alert onDismiss={() => undefined}>Nội dung</Alert>;
    void invalid;
    expect(true).toBe(true);
  });
});
