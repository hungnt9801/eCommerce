import { render, screen, waitFor } from "@testing-library/react";
import { axe } from "jest-axe";
import { afterEach, describe, expect, it, vi } from "vitest";

import { Spinner } from "./Spinner";

const originalMatchMedia = window.matchMedia;

afterEach(() => {
  Object.defineProperty(window, "matchMedia", {
    configurable: true,
    writable: true,
    value: originalMatchMedia,
  });
});

function stubReducedMotion(reduced: boolean) {
  const listeners = new Set<(event: MediaQueryListEvent) => void>();
  const query = {
    matches: reduced,
    media: "(prefers-reduced-motion: reduce)",
    onchange: null,
    addListener: vi.fn(),
    removeListener: vi.fn(),
    addEventListener: (_type: string, listener: (event: MediaQueryListEvent) => void) => {
      listeners.add(listener);
    },
    removeEventListener: (_type: string, listener: (event: MediaQueryListEvent) => void) => {
      listeners.delete(listener);
    },
    dispatchEvent: vi.fn(() => true),
  } as unknown as MediaQueryList;

  Object.defineProperty(window, "matchMedia", {
    configurable: true,
    writable: true,
    value: vi.fn(() => query),
  });
}

describe("Spinner", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Spinner label="Đang tải" />
        <Spinner decorative />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Spinner label="Đang tải" size="sm" />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("role=status với tên truy cập từ label", () => {
    render(<Spinner label="Đang tải dữ liệu" />);

    const status = screen.getByRole("status", { name: "Đang tải dữ liệu" });
    expect(status.getAttribute("aria-label")).toBe("Đang tải dữ liệu");
  });

  it("decorative ẩn khỏi screen reader và không có role status", () => {
    const { container } = render(<Spinner decorative />);
    const spinner = container.querySelector(".ui-spinner");

    expect(spinner?.getAttribute("aria-hidden")).toBe("true");
    expect(screen.queryByRole("status")).toBeNull();
  });

  it("reduce-motion: matchMedia reduce => không xoay", async () => {
    stubReducedMotion(true);

    render(<Spinner label="Đang tải" />);
    const status = screen.getByRole("status", { name: "Đang tải" });

    await waitFor(() =>
      expect(status.getAttribute("data-motion")).toBe("static")
    );
  });

  it("không reduce => giữ chuyển động", async () => {
    stubReducedMotion(false);

    render(<Spinner label="Đang tải" />);
    const status = screen.getByRole("status", { name: "Đang tải" });

    await waitFor(() => expect(status.getAttribute("data-motion")).toBeNull());
  });

  it("kiểu — label bắt buộc ở type (trừ decorative)", () => {
    // @ts-expect-error label bắt buộc trừ khi decorative
    const element = <Spinner />;
    expect(element).toBeTruthy();
  });
});
