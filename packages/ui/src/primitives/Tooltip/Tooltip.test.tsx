import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Button } from "../Button/Button";
import { Tooltip } from "./Tooltip";

function Sample() {
  return (
    <div>
      <Tooltip content="Tồn: 12 · Tạm giữ: 2 · Có thể bán: 10">
        <Button variant="secondary">Tồn kho</Button>
      </Tooltip>
      <Button variant="secondary">Sau đó</Button>
    </div>
  );
}

describe("Tooltip", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const user = userEvent.setup();
    const { container } = render(<Sample />);

    await user.tab();
    const tooltip = await screen.findByRole("tooltip");

    const results = await axe(container);
    const tooltipResults = await axe(tooltip);
    expect(results).toHaveNoViolations();
    expect(tooltipResults).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const user = userEvent.setup();
    const { container } = render(<Sample />);

    await user.tab();
    const tooltip = await screen.findByRole("tooltip");

    const results = await axe(container);
    const tooltipResults = await axe(tooltip);
    expect(results).toHaveNoViolations();
    expect(tooltipResults).toHaveNoViolations();
  });

  it("focus trigger hiện tooltip, Esc ẩn và focus vẫn ở trigger", async () => {
    const user = userEvent.setup();
    render(<Sample />);
    const trigger = screen.getByRole("button", { name: "Tồn kho" });

    await user.tab();
    expect(document.activeElement).toBe(trigger);
    expect(await screen.findByRole("tooltip")).toBeTruthy();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("tooltip")).toBeNull());
    expect(document.activeElement).toBe(trigger);
  });

  it("không trap focus — Tab rời trigger sang nút kế tiếp", async () => {
    const user = userEvent.setup();
    render(<Sample />);
    const after = screen.getByRole("button", { name: "Sau đó" });

    await user.tab();
    expect(await screen.findByRole("tooltip")).toBeTruthy();

    await user.tab();
    expect(document.activeElement).toBe(after);
    await waitFor(() => expect(screen.queryByRole("tooltip")).toBeNull());
  });

  it("content bắt buộc ở kiểu TS (BR-24)", () => {
    // @ts-expect-error — `content` là prop bắt buộc
    const missing = <Tooltip><Button>Thiếu content</Button></Tooltip>;
    expect(missing).toBeTruthy();
  });
});
