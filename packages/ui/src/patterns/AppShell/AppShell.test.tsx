import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { AppShell, type AppShellProps } from "./AppShell";

function renderShell(overrides: Partial<AppShellProps> = {}) {
  return render(
    <AppShell
      skipLink={{ label: "Bỏ qua tới nội dung" }}
      asideLabel="Điều hướng"
      topbar={
        <header>
          <span>ECOMMERCE</span>
        </header>
      }
      sidebar={
        <nav aria-label="Điều hướng chính">
          <a href="#main">Tổng quan</a>
        </nav>
      }
      {...overrides}
    >
      <p>Nội dung</p>
    </AppShell>
  );
}

describe("AppShell", () => {
  it("renders the skip link as the first tabbable element targeting #main", () => {
    const { container } = renderShell();

    const skipLink = screen.getByRole("link", { name: "Bỏ qua tới nội dung" });
    expect(skipLink.getAttribute("href")).toBe("#main");
    expect(skipLink.classList.contains("ui-app-shell__skip-link")).toBe(true);

    const focusables = container.querySelectorAll<HTMLElement>(
      'a[href], button, input, select, textarea, [tabindex]'
    );
    expect(focusables[0]).toBe(skipLink);
  });

  it("wires <main id={mainId} tabIndex={-1}> and the aside landmark", () => {
    renderShell({ mainId: "page-main" });

    const main = screen.getByRole("main");
    expect(main.getAttribute("id")).toBe("page-main");
    expect(main.getAttribute("tabindex")).toBe("-1");
    expect(main.textContent).toContain("Nội dung");

    expect(
      screen.getByRole("link", { name: "Bỏ qua tới nội dung" }).getAttribute(
        "href"
      )
    ).toBe("#page-main");

    const aside = screen.getByRole("complementary", { name: "Điều hướng" });
    expect(aside.querySelector("nav")).toBeTruthy();
  });

  it("honours an explicit skip-link href and keeps the topbar full width", () => {
    const { container } = renderShell({
      skipLink: { href: "#custom-main", label: "Bỏ qua" },
    });

    expect(
      screen.getByRole("link", { name: "Bỏ qua" }).getAttribute("href")
    ).toBe("#custom-main");

    const topbar = container.querySelector(".ui-app-shell__topbar");
    expect(topbar?.querySelector("header")).toBeTruthy();
  });

  it("does not add the fill class by default", () => {
    const { container } = renderShell();

    const root = container.querySelector(".ui-app-shell");
    expect(root).toBeTruthy();
    expect(root?.classList.contains("ui-app-shell--fill")).toBe(false);
  });

  it("adds the fill class with fillViewport and keeps the landmarks intact", () => {
    const { container } = renderShell({ fillViewport: true });

    const root = container.querySelector(".ui-app-shell");
    expect(root?.classList.contains("ui-app-shell--fill")).toBe(true);

    expect(
      screen.getByRole("link", { name: "Bỏ qua tới nội dung" }).getAttribute(
        "href"
      )
    ).toBe("#main");

    const main = screen.getByRole("main");
    expect(main.getAttribute("id")).toBe("main");
    expect(main.getAttribute("tabindex")).toBe("-1");

    expect(
      screen.getByRole("complementary", { name: "Điều hướng" })
    ).toBeTruthy();
    expect(container.querySelector(".ui-app-shell__topbar header")).toBeTruthy();
  });

  it("has no axe violations with fillViewport in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <AppShell
          fillViewport
          skipLink={{ label: "Bỏ qua tới nội dung" }}
          asideLabel="Điều hướng"
          topbar={
            <header>
              <span>ECOMMERCE</span>
            </header>
          }
          sidebar={<nav aria-label="Điều hướng chính">Nav</nav>}
        >
          <p>Nội dung</p>
        </AppShell>
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <AppShell
          fillViewport
          skipLink={{ label: "Bỏ qua tới nội dung" }}
          asideLabel="Điều hướng"
          topbar={
            <header>
              <span>ECOMMERCE</span>
            </header>
          }
          sidebar={<nav aria-label="Điều hướng chính">Nav</nav>}
        >
          <p>Nội dung</p>
        </AppShell>
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <AppShell
          skipLink={{ label: "Bỏ qua tới nội dung" }}
          asideLabel="Điều hướng"
          topbar={
            <header>
              <span>ECOMMERCE</span>
            </header>
          }
          sidebar={<nav aria-label="Điều hướng chính">Nav</nav>}
        >
          <p>Nội dung</p>
        </AppShell>
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <AppShell
          skipLink={{ label: "Bỏ qua tới nội dung" }}
          asideLabel="Điều hướng"
          topbar={
            <header>
              <span>ECOMMERCE</span>
            </header>
          }
          sidebar={<nav aria-label="Điều hướng chính">Nav</nav>}
        >
          <p>Nội dung</p>
        </AppShell>
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
