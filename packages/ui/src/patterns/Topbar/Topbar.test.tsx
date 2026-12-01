import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Topbar, type TopbarProps } from "./Topbar";

function renderTopbar(overrides: Partial<TopbarProps> = {}) {
  return render(
    <Topbar
      brand={<span>ECOMMERCE</span>}
      businessSwitcher={<span>Cửa hàng A</span>}
      search={{ label: "Tìm kiếm…", onOpen: vi.fn() }}
      userMenu={<span>NV</span>}
      {...overrides}
    />
  );
}

describe("Topbar", () => {
  it("renders a banner <header> with the brand, switcher and user slots", () => {
    const { container } = renderTopbar();

    const header = screen.getByRole("banner");
    expect(header.tagName).toBe("HEADER");
    expect(header.classList.contains("ui-topbar")).toBe(true);
    expect(container.querySelector(".ui-topbar__brand")?.textContent).toBe(
      "ECOMMERCE"
    );
    expect(container.querySelector(".ui-topbar__business")?.textContent).toBe(
      "Cửa hàng A"
    );
    expect(container.querySelector(".ui-topbar__right")?.textContent).toBe("NV");
  });

  it("search trigger name contains the visible label and rendered hotkey", () => {
    const { container } = renderTopbar();

    // WCAG 2.5.3: the visible text is “Tìm kiếm…” + “Ctrl + K”, so the
    // accessible name must contain the hotkey too; `aria-keyshortcuts` still
    // exposes the real key binding.
    const button = screen.getByRole("button", {
      name: "Tìm kiếm… Ctrl + K",
    });
    expect(button.getAttribute("type")).toBe("button");
    expect(button.getAttribute("aria-label")).toBe("Tìm kiếm… Ctrl + K");
    expect(button.getAttribute("aria-keyshortcuts")).toBe("Control+K");

    // Kbd renders both keys plus the “+” separator.
    const kbd = button.querySelector(".ui-topbar__search-kbd");
    expect(kbd).not.toBeNull();
    expect(kbd?.textContent?.replace(/\s/g, "")).toBe("Ctrl+K");
    expect(container.querySelector(".ui-topbar__search-icon svg")).not.toBeNull();

    // Label-in-name invariant (the rule axe enforces on real routes): every
    // visible character must appear in the accessible name.
    const visible = (button.textContent ?? "").replace(/\s/g, "");
    const name = (button.getAttribute("aria-label") ?? "").replace(/\s/g, "");
    expect(visible.length).toBeGreaterThan(0);
    expect(name).toContain(visible);
  });

  it("search trigger calls onOpen and honours custom hotkey/shortcut", async () => {
    const user = userEvent.setup();
    const onOpen = vi.fn();
    render(
      <Topbar
        search={{
          label: "Tìm kiếm",
          hotkey: ["⌘", "K"],
          shortcut: "Meta+K",
          onOpen,
        }}
      />
    );

    const button = screen.getByRole("button", { name: "Tìm kiếm ⌘ + K" });
    expect(button.getAttribute("aria-keyshortcuts")).toBe("Meta+K");
    expect(button.getAttribute("aria-label")).toBe("Tìm kiếm ⌘ + K");
    expect(button.textContent?.replace(/\s/g, "")).toContain("⌘+K");

    await user.click(button);
    expect(onOpen).toHaveBeenCalledTimes(1);
  });

  it("renders labels.businessLabel only when no switcher slot is given", () => {
    const { rerender } = renderTopbar({
      businessSwitcher: undefined,
      labels: { businessLabel: "Doanh nghiệp" },
    });
    expect(screen.getByText("Doanh nghiệp")).toBeTruthy();

    rerender(
      <Topbar
        brand={<span>ECOMMERCE</span>}
        businessSwitcher={<span>Cửa hàng A</span>}
        labels={{ businessLabel: "Doanh nghiệp" }}
      />
    );
    expect(screen.queryByText("Doanh nghiệp")).toBeNull();
  });

  it("omits the search button when no search config is supplied", () => {
    renderTopbar({ search: undefined });
    expect(screen.queryByRole("button")).toBeNull();
  });

  it("has no axe violations in the light and dark themes", async () => {
    for (const theme of ["light", "dark"] as const) {
      const view = render(
        <div data-theme={theme}>
          <Topbar
            brand={<span>ECOMMERCE</span>}
            businessSwitcher={<span>Cửa hàng A</span>}
            search={{ label: "Tìm kiếm…", onOpen: () => {} }}
            userMenu={<span>NV</span>}
          />
        </div>
      );
      expect(await axe(view.container)).toHaveNoViolations();
      view.unmount();
    }
  });
});
