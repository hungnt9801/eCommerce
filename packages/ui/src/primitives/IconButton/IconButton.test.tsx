import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { IconButton } from "./IconButton";

function PlusIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path d="M10 4v12M4 10h12" stroke="currentColor" strokeWidth="2" />
    </svg>
  );
}

describe("IconButton", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <IconButton aria-label="Thêm mới" variant="primary">
          <PlusIcon />
        </IconButton>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <IconButton aria-label="Thêm mới" variant="primary">
          <PlusIcon />
        </IconButton>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("kích hoạt bằng Enter và Space", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(
      <IconButton aria-label="Thêm mới" onClick={onClick}>
        <PlusIcon />
      </IconButton>
    );
    const button = screen.getByRole("button", { name: "Thêm mới" });
    button.focus();

    await user.keyboard("{Enter}");
    await user.keyboard(" ");

    expect(onClick).toHaveBeenCalledTimes(2);
  });

  it("kiểu — aria-label bắt buộc", () => {
    // @ts-expect-error aria-label bắt buộc ở type
    const element = <IconButton>+</IconButton>;

    expect(element).toBeTruthy();
  });
});
