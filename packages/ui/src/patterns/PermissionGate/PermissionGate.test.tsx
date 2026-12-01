import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Can } from "./PermissionGate";

describe("Can", () => {
  it("renders children when a Set contains the permission", () => {
    render(
      <Can permission="Promotions.Manage" granted={new Set(["Promotions.Manage"])}>
        <button type="button">Tạo khuyến mãi</button>
      </Can>
    );

    expect(screen.getByRole("button", { name: "Tạo khuyến mãi" })).toBeTruthy();
  });

  it("renders children when a string array contains the permission", () => {
    render(
      <Can permission="Promotions.Manage" granted={["Orders.View", "Promotions.Manage"]}>
        <button type="button">Tạo khuyến mãi</button>
      </Can>
    );

    expect(screen.getByRole("button", { name: "Tạo khuyến mãi" })).toBeTruthy();
  });

  it("renders the fallback when the permission is absent", () => {
    render(
      <Can
        permission="Promotions.Manage"
        granted={new Set(["Orders.View"])}
        fallback={<p>Cần quyền Promotions.Manage để tạo.</p>}
      >
        <button type="button">Tạo khuyến mãi</button>
      </Can>
    );

    expect(screen.queryByRole("button")).toBeNull();
    expect(screen.getByText("Cần quyền Promotions.Manage để tạo.")).toBeTruthy();
  });

  it("renders nothing (null) when denied without a fallback", () => {
    const { container } = render(
      <Can permission="Promotions.Manage" granted={[]}>
        <button type="button">Tạo khuyến mãi</button>
      </Can>
    );

    expect(container.textContent).toBe("");
  });

  it("fails closed when granted is missing at runtime", () => {
    render(
      <Can
        permission="Promotions.Manage"
        granted={undefined as unknown as string[]}
        fallback={<p>Không có quyền</p>}
      >
        <button type="button">Tạo khuyến mãi</button>
      </Can>
    );

    expect(screen.queryByRole("button")).toBeNull();
    expect(screen.getByText("Không có quyền")).toBeTruthy();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Can permission="Promotions.Manage" granted={new Set(["Promotions.Manage"])}>
          <button type="button">Tạo khuyến mãi</button>
        </Can>
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Can
          permission="Promotions.Manage"
          granted={[]}
          fallback={<p>Cần quyền Promotions.Manage để tạo.</p>}
        >
          <button type="button">Tạo khuyến mãi</button>
        </Can>
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
