import type { AnchorHTMLAttributes } from "react";
import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Link } from "./Link";

function NextLinkStub({
  children,
  ...props
}: AnchorHTMLAttributes<HTMLAnchorElement>) {
  return (
    <a {...props} data-testid="next-link">
      {children}
    </a>
  );
}

describe("Link", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Link href="/don-hang/DH-1042">DH-1042</Link>
        <Link href="https://example.com" external labels={{ external: "mở tab mới" }}>
          Trang tham khảo
        </Link>
      </div>
    );

    expect(await axe(container)).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Link href="/don-hang">Danh sách đơn</Link>
      </div>
    );

    expect(await axe(container)).toHaveNoViolations();
  });

  it("external đặt target=_blank + rel=noopener noreferrer (BR-40)", () => {
    render(
      <Link href="https://example.com" external labels={{ external: "mở tab mới" }}>
        Trang tham khảo
      </Link>
    );

    const link = screen.getByRole("link", { name: /Trang tham khảo/ });
    expect(link.getAttribute("target")).toBe("_blank");
    expect(link.getAttribute("rel")).toBe("noopener noreferrer");
  });

  it("external có nhãn screen reader labels.external", () => {
    render(
      <Link href="https://example.com" external labels={{ external: "mở trong tab mới" }}>
        Trang tham khảo
      </Link>
    );

    const link = screen.getByRole("link", { name: /mở trong tab mới/ });
    expect(link).not.toBeNull();
  });

  it("asChild chỉ render phần tử con (Slot) và merge class", () => {
    render(
      <Link href="/don-hang" asChild>
        <NextLinkStub>Danh sách đơn</NextLinkStub>
      </Link>
    );

    const child = screen.getByTestId("next-link");
    expect(child.tagName).toBe("A");
    expect(child.getAttribute("href")).toBe("/don-hang");
    expect(child.className).toContain("ui-link");
    expect(screen.getByRole("link", { name: "Danh sách đơn" })).toBe(child);
  });

  it("không tự đặt cỡ chữ: chỉ kế thừa font-size của ngữ cảnh", () => {
    const { container } = render(<Link href="/x">Xem</Link>);
    const link = container.querySelector<HTMLElement>(".ui-link")!;

    expect(link.style.fontSize).toBe("");
    expect(link.getAttribute("href")).toBe("/x");
    expect(link.textContent).toBe("Xem");
  });

  it("labels.external bắt buộc ở kiểu TS khi external (BR-40/§5)", () => {
    // @ts-expect-error — `external` thiếu `labels.external` phải là lỗi biên dịch.
    const invalid = <Link href="https://example.com" external>Trang</Link>;
    void invalid;
    expect(true).toBe(true);
  });
});
