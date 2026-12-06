import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { afterEach, describe, expect, it, vi } from "vitest";

import { PageSkeleton, type PageSkeletonVariant } from "./PageSkeleton";

const originalMatchMedia = window.matchMedia;

afterEach(() => {
  Object.defineProperty(window, "matchMedia", {
    configurable: true,
    writable: true,
    value: originalMatchMedia,
  });
});

function stubReducedMotion(reduced: boolean) {
  const query = {
    matches: reduced,
    media: "(prefers-reduced-motion: reduce)",
    onchange: null,
    addListener: vi.fn(),
    removeListener: vi.fn(),
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    dispatchEvent: vi.fn(() => true),
  } as unknown as MediaQueryList;

  Object.defineProperty(window, "matchMedia", {
    configurable: true,
    writable: true,
    value: vi.fn(() => query),
  });
}

describe("PageSkeleton", () => {
  it("is a labelled status region marked busy", () => {
    render(<PageSkeleton variant="list" label="Đang tải danh sách…" />);

    const status = screen.getByRole("status", { name: "Đang tải danh sách…" });
    expect(status.getAttribute("aria-busy")).toBe("true");
  });

  it("renders at most 12 blocks and every block is aria-hidden", () => {
    render(<PageSkeleton variant="list" label="Đang tải…" />);

    const blocks = Array.from(document.querySelectorAll(".ui-skeleton"));
    expect(blocks).toHaveLength(12);
    for (const block of blocks) {
      expect(block.getAttribute("aria-hidden")).toBe("true");
    }
  });

  it("uses eight rows by default and clamps the row count", () => {
    const def = render(<PageSkeleton variant="list" label="Đang tải…" />);
    expect(document.querySelectorAll(".ui-page-skeleton__rows .ui-skeleton")).toHaveLength(8);
    def.unmount();

    const three = render(<PageSkeleton variant="list" label="Đang tải…" rows={3} />);
    expect(document.querySelectorAll(".ui-page-skeleton__rows .ui-skeleton")).toHaveLength(3);
    three.unmount();

    render(<PageSkeleton variant="list" label="Đang tải…" rows={50} />);
    expect(document.querySelectorAll(".ui-skeleton")).toHaveLength(12);
  });

  it.each<PageSkeletonVariant>(["detail", "form", "dashboard"])(
    "renders the %s variant within the 12-block budget",
    (variant) => {
      render(<PageSkeleton variant={variant} label="Đang tải…" />);

      const blocks = document.querySelectorAll(".ui-skeleton");
      expect(blocks.length).toBeGreaterThan(0);
      expect(blocks.length).toBeLessThanOrEqual(12);
    }
  );

  it("freezes under prefers-reduced-motion: reduce", () => {
    stubReducedMotion(true);
    render(<PageSkeleton variant="form" label="Đang tải…" />);

    expect(
      screen.getByRole("status").getAttribute("data-motion")
    ).toBe("static");
  });

  it("is skipped by keyboard navigation", async () => {
    const user = userEvent.setup();
    render(
      <>
        <PageSkeleton variant="detail" label="Đang tải…" />
        <button type="button">Sau khối tải</button>
      </>
    );

    await user.tab();
    expect(document.activeElement).toBe(
      screen.getByRole("button", { name: "Sau khối tải" })
    );
  });

  it("spreads rest attributes onto the root", () => {
    render(
      <PageSkeleton variant="dashboard" label="Đang tải…" data-testid="skeleton" />
    );

    expect(screen.getByTestId("skeleton").getAttribute("aria-busy")).toBe("true");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <PageSkeleton variant="list" label="Đang tải danh sách…" />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <PageSkeleton variant="detail" label="Đang tải chi tiết…" />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
