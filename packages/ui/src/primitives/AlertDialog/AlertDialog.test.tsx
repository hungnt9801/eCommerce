import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Button } from "../Button/Button";
import { AlertDialog } from "./AlertDialog";

function Sample({
  onConfirm = () => {},
  tone = "danger",
}: {
  onConfirm?: () => void;
  tone?: "danger" | "default";
}) {
  return (
    <AlertDialog
      tone={tone}
      trigger={<Button variant="danger">Mở xác nhận</Button>}
      title="Huỷ hoá đơn"
      description="Thao tác không hoàn tác được."
      labels={{ confirm: "Huỷ hoá đơn", cancel: "Không" }}
      onConfirm={onConfirm}
    />
  );
}

describe("AlertDialog", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở xác nhận" }));
    const dialog = await screen.findByRole("alertdialog");
    expect(dialog).toBeTruthy();

    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở xác nhận" }));
    const dialog = await screen.findByRole("alertdialog");
    expect(dialog).toBeTruthy();

    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("focus mặc định vào Cancel khi mở", async () => {
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở xác nhận" }));
    await screen.findByRole("alertdialog");

    const cancel = screen.getByRole("button", { name: "Không" });
    await waitFor(() => expect(document.activeElement).toBe(cancel));
  });

  it("Esc = Cancel: đóng, không gọi onConfirm, trả focus về trigger", async () => {
    const user = userEvent.setup();
    const onConfirm = vi.fn();
    render(<Sample onConfirm={onConfirm} />);
    const trigger = screen.getByRole("button", { name: "Mở xác nhận" });

    await user.click(trigger);
    expect(await screen.findByRole("alertdialog")).toBeTruthy();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("alertdialog")).toBeNull());
    expect(onConfirm).not.toHaveBeenCalled();
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("bấm Confirm gọi onConfirm và đóng", async () => {
    const user = userEvent.setup();
    const onConfirm = vi.fn();
    render(<Sample onConfirm={onConfirm} />);

    await user.click(screen.getByRole("button", { name: "Mở xác nhận" }));
    await screen.findByRole("alertdialog");

    await user.click(screen.getByRole("button", { name: "Huỷ hoá đơn" }));
    await waitFor(() => expect(onConfirm).toHaveBeenCalledTimes(1));
    await waitFor(() => expect(screen.queryByRole("alertdialog")).toBeNull());
  });

  it("tone=danger dùng nút confirm variant danger", async () => {
    const user = userEvent.setup();
    render(<Sample tone="danger" />);

    await user.click(screen.getByRole("button", { name: "Mở xác nhận" }));
    await screen.findByRole("alertdialog");

    const confirm = screen.getByRole("button", { name: "Huỷ hoá đơn" });
    expect(confirm.className).toContain("ui-btn--danger");
  });

  it("KHÔNG đóng bằng click overlay", async () => {
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở xác nhận" }));
    await screen.findByRole("alertdialog");

    const overlay = document.querySelector(".ui-alert-dialog__overlay");
    expect(overlay).not.toBeNull();
    if (overlay) await user.click(overlay);

    expect(screen.getByRole("alertdialog")).toBeTruthy();
  });

  it("title, description, labels.confirm/cancel bắt buộc ở kiểu TS (BR-24)", () => {
    // @ts-expect-error — thiếu title/description/labels
    const missingAll = <AlertDialog />;
    expect(missingAll).toBeTruthy();
  });
});
