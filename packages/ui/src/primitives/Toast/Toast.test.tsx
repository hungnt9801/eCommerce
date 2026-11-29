import { useState } from "react";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Toast, ToastProvider, type ToastTone } from "./Toast";

function Harness({
  tone = "success",
  initialOpen = false,
}: {
  tone?: ToastTone;
  initialOpen?: boolean;
}) {
  const [open, setOpen] = useState(initialOpen);
  return (
    <ToastProvider labels={{ close: "Đóng" }}>
      <button type="button" onClick={() => setOpen(true)}>
        Hiện thông báo
      </button>
      <Toast open={open} tone={tone} message="Đã lưu phiếu" />
    </ToastProvider>
  );
}

function region(): HTMLElement {
  const element = document.querySelector<HTMLElement>(
    "section[data-react-aria-top-layer]"
  );
  if (element == null) {
    throw new Error("Toast region not found");
  }
  return element;
}

describe("Toast", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    render(<Harness initialOpen />);
    await screen.findByText("Đã lưu phiếu");

    const results = await axe(region());
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    render(<Harness initialOpen />);
    await screen.findByText("Đã lưu phiếu");

    const results = await axe(region());
    expect(results).toHaveNoViolations();
  });

  it("aria-live polite mặc định, error chuyển assertive (A-10)", async () => {
    const { unmount } = render(<Harness initialOpen tone="success" />);
    await screen.findByText("Đã lưu phiếu");
    await waitFor(() => expect(region().getAttribute("aria-live")).toBe("polite"));
    unmount();

    render(<Harness initialOpen tone="error" />);
    await screen.findByText("Đã lưu phiếu");
    await waitFor(() =>
      expect(region().getAttribute("aria-live")).toBe("assertive")
    );
  });

  it("không cướp focus khi xuất hiện (BR-09)", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    const trigger = screen.getByRole("button", { name: "Hiện thông báo" });

    await user.click(trigger);
    await screen.findByText("Đã lưu phiếu");

    expect(document.activeElement).toBe(trigger);
  });

  it("Tab tới được nút đóng; nút đóng dùng labels.close", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    await user.click(screen.getByRole("button", { name: "Hiện thông báo" }));
    await screen.findByText("Đã lưu phiếu");

    for (let index = 0; index < 4; index += 1) {
      await user.tab();
      if (document.activeElement === screen.getByRole("button", { name: "Đóng" })) {
        break;
      }
    }
    const close = screen.getByRole("button", { name: "Đóng" });
    expect(document.activeElement).toBe(close);

    await user.click(close);
    await waitFor(() => expect(screen.queryByText("Đã lưu phiếu")).toBeNull());
  });

  it("Esc đóng khi focus trong vùng toast (BR-08)", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    await user.click(screen.getByRole("button", { name: "Hiện thông báo" }));
    await screen.findByText("Đã lưu phiếu");

    const toastItem = document.querySelector<HTMLElement>("[data-sonner-toast]");
    expect(toastItem).not.toBeNull();
    toastItem?.focus();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByText("Đã lưu phiếu")).toBeNull());
  });

  it("message bắt buộc ở kiểu TS", () => {
    // @ts-expect-error — `message` bắt buộc
    const missingMessage = <Toast tone="info" />;
    expect(missingMessage).toBeTruthy();
  });
});
