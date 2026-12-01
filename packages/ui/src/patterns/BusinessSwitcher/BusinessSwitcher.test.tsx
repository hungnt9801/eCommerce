import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { BusinessSwitcher, type BusinessSwitcherProps } from "./BusinessSwitcher";

const labels = { label: "Doanh nghiệp", aria: "Chọn doanh nghiệp" };

const one = [{ id: "a", name: "Cửa hàng A" }];
const two = [
  { id: "a", name: "Cửa hàng A" },
  { id: "b", name: "Cửa hàng B" },
];

function renderSwitcher(overrides: Partial<BusinessSwitcherProps> = {}) {
  return render(
    <BusinessSwitcher
      businesses={one}
      currentId="a"
      onSwitch={() => {}}
      labels={labels}
      {...overrides}
    />
  );
}

describe("BusinessSwitcher", () => {
  it("one business renders a static label + name with no menu button", () => {
    renderSwitcher();

    expect(screen.getByText("Doanh nghiệp")).toBeTruthy();
    expect(screen.getByText("Cửa hàng A")).toBeTruthy();
    expect(screen.queryByRole("button")).toBeNull();
    expect(screen.queryByRole("menu")).toBeNull();
  });

  it("several businesses open a radio menu with the current one checked", async () => {
    const user = userEvent.setup();
    renderSwitcher({ businesses: two });

    const trigger = screen.getByRole("button", { name: /Doanh nghiệp/ });
    expect(trigger.getAttribute("aria-haspopup")).toBe("menu");

    await user.click(trigger);
    const radios = await screen.findAllByRole("menuitemradio");
    expect(radios).toHaveLength(2);

    expect(
      screen.getByRole("menuitemradio", { name: "Cửa hàng A" }).getAttribute(
        "aria-checked"
      )
    ).toBe("true");
    expect(
      screen.getByRole("menuitemradio", { name: "Cửa hàng B" }).getAttribute(
        "aria-checked"
      )
    ).toBe("false");
  });

  it("selecting another business calls onSwitch(id) and closes the menu", async () => {
    const user = userEvent.setup();
    const onSwitch = vi.fn();
    renderSwitcher({ businesses: two, onSwitch });

    await user.click(screen.getByRole("button", { name: /Doanh nghiệp/ }));
    await screen.findAllByRole("menuitemradio");

    await user.click(screen.getByRole("menuitemradio", { name: "Cửa hàng B" }));

    await waitFor(() => expect(onSwitch).toHaveBeenCalledWith("b"));
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
  });

  it("selecting the current business does not call onSwitch", async () => {
    const user = userEvent.setup();
    const onSwitch = vi.fn();
    renderSwitcher({ businesses: two, onSwitch });

    await user.click(screen.getByRole("button", { name: /Doanh nghiệp/ }));
    await screen.findAllByRole("menuitemradio");

    await user.click(screen.getByRole("menuitemradio", { name: "Cửa hàng A" }));

    expect(onSwitch).not.toHaveBeenCalled();
  });

  it("has no axe violations in the light and dark themes (static and menu)", async () => {
    for (const theme of ["light", "dark"] as const) {
      document.documentElement.setAttribute("data-theme", theme);
      const user = userEvent.setup();

      const single = render(
        <div data-theme={theme}>
          <BusinessSwitcher
            businesses={one}
            currentId="a"
            onSwitch={() => {}}
            labels={labels}
          />
        </div>
      );
      expect(await axe(single.container)).toHaveNoViolations();
      single.unmount();

      const multi = render(
        <div data-theme={theme}>
          <BusinessSwitcher
            businesses={two}
            currentId="a"
            onSwitch={() => {}}
            labels={labels}
          />
        </div>
      );
      await user.click(screen.getByRole("button", { name: /Doanh nghiệp/ }));
      const menu = await screen.findByRole("menu");
      expect(await axe(menu)).toHaveNoViolations();
      multi.unmount();
    }
  });
});
