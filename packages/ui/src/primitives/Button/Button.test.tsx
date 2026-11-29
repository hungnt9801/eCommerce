import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Button, buttonVariants } from "./Button";

describe("Button", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Button variant="primary">Thêm mới</Button>
        <Button variant="secondary">Sửa</Button>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Button variant="primary">Thêm mới</Button>
        <Button variant="danger">Xoá</Button>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("kích hoạt bằng Enter và Space", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(<Button onClick={onClick}>Lưu</Button>);
    const button = screen.getByRole("button", { name: "Lưu" });
    button.focus();

    await user.keyboard("{Enter}");
    await user.keyboard(" ");

    expect(onClick).toHaveBeenCalledTimes(2);
  });

  it("disabled không kích hoạt", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(
      <Button disabled onClick={onClick}>
        Lưu
      </Button>
    );
    const button = screen.getByRole("button", { name: "Lưu" }) as HTMLButtonElement;

    await user.click(button);
    await user.keyboard("{Enter}");

    expect(button.disabled).toBe(true);
    expect(onClick).not.toHaveBeenCalled();
  });

  it("loading chặn bấm lặp, đặt aria-busy và thay nhãn", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    const { rerender } = render(<Button onClick={onClick}>Lưu</Button>);
    const getButton = () => screen.getByRole("button") as HTMLButtonElement;

    await user.click(getButton());
    expect(onClick).toHaveBeenCalledTimes(1);

    rerender(
      <Button onClick={onClick} loading labels={{ loading: "Đang lưu…" }}>
        Lưu
      </Button>
    );

    const loadingButton = getButton();
    expect(loadingButton.disabled).toBe(true);
    expect(loadingButton.getAttribute("aria-busy")).toBe("true");
    expect(loadingButton.textContent).toContain("Đang lưu…");

    await user.click(loadingButton);
    await user.click(loadingButton);

    expect(onClick).toHaveBeenCalledTimes(1);
  });

  it("asChild chuyển props xuống phần tử con và chặn khi loading", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(
      <Button asChild loading onClick={onClick}>
        <a href="/san-pham">Sản phẩm</a>
      </Button>
    );

    const link = screen.getByRole("link", { name: "Sản phẩm" });
    expect(link.getAttribute("aria-disabled")).toBe("true");

    await user.click(link);

    expect(onClick).not.toHaveBeenCalled();
  });

  it("render cả iconStart và iconEnd trong khung 16px aria-hidden (BR-26 i)", async () => {
    const { container } = render(
      <Button
        iconStart={<svg data-testid="icon-start" width="16" height="16" />}
        iconEnd={<svg data-testid="icon-end" width="16" height="16" />}
      >
        Lưu
      </Button>
    );

    const slots = container.querySelectorAll(".ui-btn__icon");
    expect(slots).toHaveLength(2);
    slots.forEach((slot) => expect(slot.getAttribute("aria-hidden")).toBe("true"));
    expect(screen.getByTestId("icon-start")).toBeTruthy();
    expect(screen.getByTestId("icon-end")).toBeTruthy();

    const results = await axe(container);
    expect(results).toHaveNoViolations();
  });

  it("BR-13 (i) — density bọc ngoài, size md từ buttonVariants, không height inline, aria sạch", () => {
    const { container } = render(
      <div data-density="compact">
        <Button variant="primary" size="md">
          Lưu
        </Button>
      </div>
    );

    const wrapper = container.firstElementChild as HTMLElement;
    const button = screen.getByRole("button", { name: "Lưu" });

    // (a) phần tử bao mang data-density và nút nằm trong đúng cây đó
    expect(wrapper.getAttribute("data-density")).toBe("compact");
    expect(button.closest('[data-density="compact"]')).toBe(wrapper);

    // (b) class size md lấy từ buttonVariants; không tự đặt height inline
    const mdClasses = buttonVariants({ variant: "primary", size: "md" }).split(" ");
    expect(mdClasses.every((cls) => button.classList.contains(cls))).toBe(true);
    expect(button.style.height).toBe("");

    // (c) aria-* không bị đổi: aria-busy vắng mặt khi không loading
    expect(button.hasAttribute("aria-busy")).toBe(false);
  });
});
