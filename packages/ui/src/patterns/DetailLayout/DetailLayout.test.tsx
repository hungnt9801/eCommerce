import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { DetailLayout } from "./DetailLayout";

describe("DetailLayout", () => {
  it("keeps main before rail in DOM order and marks the sticky rail", () => {
    render(
      <DetailLayout
        main={<div>Main content</div>}
        rail={<div>Rail content</div>}
      />
    );
    const main = screen.getByText("Main content");
    const rail = screen.getByText("Rail content");
    expect(
      main.compareDocumentPosition(rail) & Node.DOCUMENT_POSITION_FOLLOWING
    ).toBeTruthy();
    expect(rail.closest("aside")?.getAttribute("data-sticky")).toBe("true");
  });

  it("exposes the rail width as a CSS custom property", () => {
    const { container } = render(
      <DetailLayout
        railWidth={360}
        main={<div>Main</div>}
        rail={<div>Rail</div>}
      />
    );
    const root = container.firstElementChild as HTMLElement;
    expect(root.style.getPropertyValue("--ui-detail-rail-w")).toBe("360px");
  });

  it("drops the sticky attribute when railSticky is false", () => {
    render(
      <DetailLayout
        railSticky={false}
        main={<div>Main</div>}
        rail={<div>Rail</div>}
      />
    );
    expect(screen.getByText("Rail").closest("aside")?.hasAttribute("data-sticky")).toBe(
      false
    );
  });

  it("has no axe violations in the light and dark themes", async () => {
    // One layout per document so the single <aside> landmark stays unique.
    const light = render(
      <div data-theme="light">
        <DetailLayout
          main={<div>Nội dung chính</div>}
          rail={<div>Hành động</div>}
        />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <DetailLayout
          main={<div>Nội dung chính</div>}
          rail={<div>Hành động</div>}
        />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
