import { render, screen, within } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import {
  PageTabs,
  type PageTabsItem,
  type PageTabsLabels,
  type PageTabsRenderProps,
} from "./PageTabs";

const labels: PageTabsLabels = { nav: "Trạng thái đơn" };

const ITEMS: PageTabsItem[] = [
  { value: "all", label: "Tất cả", count: 158, href: "/orders" },
  { value: "new", label: "Đơn mới", count: 24, href: "/orders?status=new" },
  { value: "shipping", label: "Đang giao", count: 0, href: "/orders?status=shipping" },
  { value: "cancel", label: "Đã huỷ", href: "/orders?status=cancel" },
];

function renderTabs(props: Partial<Parameters<typeof PageTabs>[0]> = {}) {
  return render(
    <PageTabs items={ITEMS} value="new" labels={labels} {...props} />
  );
}

describe("PageTabs", () => {
  it("renders navigation links with exactly one aria-current on the active item", () => {
    const { container } = renderTabs();

    expect(screen.getByRole("navigation", { name: "Trạng thái đơn" })).toBeTruthy();
    expect(screen.getAllByRole("link")).toHaveLength(ITEMS.length);

    const current = container.querySelectorAll("[aria-current='page']");
    expect(current).toHaveLength(1);
    expect(current[0].textContent).toContain("Đơn mới");
    expect(container.querySelector("[role='tab']")).toBeNull();
  });

  it("keeps a zero-count badge rendered and skips the badge when count is undefined", () => {
    renderTabs();

    const shipping = screen.getByRole("link", { name: /Đang giao/ });
    expect(within(shipping).getByText("0")).toBeTruthy();

    const cancel = screen.getByRole("link", { name: "Đã huỷ" });
    expect(within(cancel).queryByText("0")).toBeNull();
    expect(cancel.querySelector(".ui-count-badge")).toBeNull();
  });

  it("hands href, className and aria-current to a custom renderLink", () => {
    const renderLink = vi.fn(
      (item: PageTabsItem, props: PageTabsRenderProps) => (
        <a {...props} data-custom={item.value}>
          {props.children}
        </a>
      )
    );
    renderTabs({ renderLink });

    expect(renderLink).toHaveBeenCalledTimes(ITEMS.length);
    const activeCall = renderLink.mock.calls.find(
      ([item]) => item.value === "new"
    );
    expect(activeCall?.[1]["aria-current"]).toBe("page");
    const inactiveCall = renderLink.mock.calls.find(
      ([item]) => item.value === "all"
    );
    expect(inactiveCall?.[1]["aria-current"]).toBeUndefined();
    expect(
      screen.getByRole("link", { name: /Đơn mới/ }).getAttribute("data-custom")
    ).toBe("new");
  });

  it("marks a disabled item aria-disabled and blocks activation", () => {
    renderTabs({
      items: [{ ...ITEMS[2], disabled: true }, ITEMS[0]],
      value: "all",
    });

    const disabled = screen.getByRole("link", { name: /Đang giao/ });
    expect(disabled.getAttribute("aria-disabled")).toBe("true");

    const event = new MouseEvent("click", { bubbles: true, cancelable: true });
    disabled.dispatchEvent(event);
    expect(event.defaultPrevented).toBe(true);
  });

  it("has no axe violations in the light and dark themes", async () => {
    // One labelled <nav> per document: two identical landmarks would fail
    // `landmark-unique`, so each theme is checked in its own render.
    const light = render(
      <div data-theme="light">
        <PageTabs items={ITEMS} value="new" labels={labels} />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <PageTabs items={ITEMS} value="shipping" labels={labels} />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
