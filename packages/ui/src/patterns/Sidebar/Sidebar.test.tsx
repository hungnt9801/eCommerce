import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import type { UiStorage } from "../../lib/storage";
import {
  Sidebar,
  type SidebarGroup,
  type SidebarLabels,
  type SidebarRenderProps,
} from "./Sidebar";

const labels: SidebarLabels = {
  expand: "Mở rộng menu",
  collapse: "Thu gọn menu",
  nav: "Điều hướng chính",
  empty: "Chưa có mục điều hướng",
};

const GROUPS: SidebarGroup[] = [
  {
    id: "sales",
    label: "Bán hàng",
    items: [
      {
        id: "orders",
        label: "Đơn hàng",
        href: "/demo/orders",
        active: true,
      },
      {
        id: "returns",
        label: "Trả hàng",
        href: "/demo/returns",
        disabled: true,
        note: "Sắp có",
      },
    ],
  },
  {
    id: "inventory",
    label: "Kho hàng",
    items: [{ id: "bills", label: "Phiếu nhập kho", href: "/demo/inventory/bill" }],
  },
];

type SidebarOverrides = Partial<Parameters<typeof Sidebar>[0]>;

function renderSidebar(overrides: SidebarOverrides = {}) {
  return render(<Sidebar groups={GROUPS} labels={labels} {...overrides} />);
}

function sidebarOf(container: HTMLElement): HTMLElement {
  const aside = container.querySelector<HTMLElement>(".ui-sidebar");
  if (!aside) throw new Error("Sidebar not rendered");
  return aside;
}

function memoryStorage(initial: Record<string, string> = {}) {
  const map = new Map<string, string>(Object.entries(initial));
  const getItem = vi.fn((key: string) => map.get(key) ?? null);
  const setItem = vi.fn((key: string, value: string) => {
    map.set(key, value);
  });
  return { storage: { getItem, setItem } satisfies UiStorage, getItem, setItem, map };
}

describe("Sidebar", () => {
  it("renders the nav landmark, every group and link, with one aria-current", () => {
    const { container } = renderSidebar();

    expect(
      screen.getByRole("navigation", { name: labels.nav })
    ).toBeTruthy();
    expect(screen.getAllByRole("link")).toHaveLength(2);

    const salesTrigger = screen.getByRole("button", { name: /Bán hàng/ });
    expect(salesTrigger.getAttribute("aria-expanded")).toBe("true");
    expect(screen.getByRole("button", { name: /Kho hàng/ })).toBeTruthy();

    const current = container.querySelectorAll("[aria-current='page']");
    expect(current).toHaveLength(1);
    expect(current[0].textContent).toContain("Đơn hàng");
  });

  it("toggles width and aria-label between expanded and collapsed", async () => {
    const user = userEvent.setup();
    const onCollapsedChange = vi.fn();
    const { container } = renderSidebar({ onCollapsedChange });
    const aside = sidebarOf(container);

    expect(aside.dataset.collapsed).toBe("false");
    expect(aside.style.width).toBe("256px");

    await user.click(screen.getByRole("button", { name: labels.collapse }));

    expect(aside.dataset.collapsed).toBe("true");
    expect(aside.style.width).toBe("64px");
    expect(screen.getByRole("button", { name: labels.expand })).toBeTruthy();
    expect(onCollapsedChange).toHaveBeenCalledWith(true);
  });

  it("restores the remembered collapsed state from storage after mount", async () => {
    const { storage } = memoryStorage({ "nh:sidebar": "true" });
    const { container } = renderSidebar({
      collapsedStorageKey: "nh:sidebar",
      storage,
    });
    const aside = sidebarOf(container);

    await waitFor(() => expect(aside.dataset.collapsed).toBe("true"));
    expect(storage.getItem).toHaveBeenCalledWith("nh:sidebar");
  });

  it("writes the collapsed state back to storage on toggle", async () => {
    const user = userEvent.setup();
    const { storage, map } = memoryStorage();
    renderSidebar({ collapsedStorageKey: "nh:sidebar", storage });

    await user.click(screen.getByRole("button", { name: labels.collapse }));

    expect(storage.setItem).toHaveBeenCalledWith("nh:sidebar", "true");
    expect(map.get("nh:sidebar")).toBe("true");
  });

  it("lets a controlled collapsed prop win over storage", async () => {
    const user = userEvent.setup();
    const { storage } = memoryStorage({ "nh:sidebar": "true" });
    const onCollapsedChange = vi.fn();
    const { container } = renderSidebar({
      collapsed: false,
      collapsedStorageKey: "nh:sidebar",
      storage,
      onCollapsedChange,
    });
    const aside = sidebarOf(container);

    expect(aside.dataset.collapsed).toBe("false");
    expect(storage.getItem).not.toHaveBeenCalled();

    await user.click(screen.getByRole("button", { name: labels.collapse }));

    expect(onCollapsedChange).toHaveBeenCalledWith(true);
    // The caller owns the state; the visual state does not move until it does.
    expect(aside.dataset.collapsed).toBe("false");
  });

  it("renders a disabled item as a non-link span with its note badge", () => {
    renderSidebar();

    const disabled = screen.getByText("Trả hàng").closest(".ui-sidebar__link");
    expect(disabled?.tagName).toBe("SPAN");
    expect(disabled?.getAttribute("aria-disabled")).toBe("true");
    expect(screen.getByText("Sắp có")).toBeTruthy();
    expect(screen.queryByRole("link", { name: "Trả hàng" })).toBeNull();
  });

  it("shows the empty message and no links when groups is empty", () => {
    renderSidebar({ groups: [] });

    expect(screen.getByText(labels.empty)).toBeTruthy();
    expect(screen.queryAllByRole("link")).toHaveLength(0);
  });

  it("collapsed mode shows a tooltip for the focused icon-only item", async () => {
    const user = userEvent.setup();
    renderSidebar({ defaultCollapsed: true });

    const link = screen.getByRole("link", { name: "Đơn hàng" });
    await user.tab();
    await user.tab();
    expect(document.activeElement).toBe(link);

    const tooltip = await screen.findByRole("tooltip");
    expect(tooltip.textContent).toContain("Đơn hàng");
  });

  it("hands the item, href, className and aria-current to a custom renderLink", () => {
    const renderLink = vi.fn(
      (item: { id: string }, props: SidebarRenderProps) => (
        <a {...props} data-item={item.id}>
          {props.children}
        </a>
      )
    );
    renderSidebar({ renderLink });

    expect(renderLink).toHaveBeenCalledTimes(2);
    const activeCall = renderLink.mock.calls.find(
      ([item]) => item.id === "orders"
    );
    expect(activeCall?.[1]["aria-current"]).toBe("page");
    expect(activeCall?.[1].className).toContain("ui-sidebar__link--active");
    expect(activeCall?.[1].href).toBe("/demo/orders");

    const inactiveCall = renderLink.mock.calls.find(
      ([item]) => item.id === "bills"
    );
    expect(inactiveCall?.[1]["aria-current"]).toBeUndefined();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Sidebar groups={GROUPS} labels={labels} />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Sidebar groups={GROUPS} labels={labels} defaultCollapsed />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
