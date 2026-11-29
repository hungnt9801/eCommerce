import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Button } from "../Button/Button";
import { Dialog } from "./Dialog";

function Sample({ dismissible = true }: { dismissible?: boolean }) {
  return (
    <Dialog
      dismissible={dismissible}
      trigger={<Button variant="primary">Mở hộp thoại</Button>}
      title="Xác nhận duyệt lô"
      description="Lô nhập sẽ được duyệt và không thể hoàn tác."
      labels={{ close: "Đóng" }}
      footer={
        <>
          <Button variant="secondary">Huỷ</Button>
          <Button variant="primary">Duyệt lô</Button>
        </>
      }
    >
      <p>Nội dung chi tiết.</p>
    </Dialog>
  );
}

describe("Dialog", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở hộp thoại" }));
    const dialog = await screen.findByRole("dialog");
    expect(dialog).toBeTruthy();

    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở hộp thoại" }));
    const dialog = await screen.findByRole("dialog");
    expect(dialog).toBeTruthy();

    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("focus trap: Tab/Shift+Tab không thoát ra ngoài", async () => {
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở hộp thoại" }));
    const dialog = await screen.findByRole("dialog");
    await waitFor(() => expect(dialog.contains(document.activeElement)).toBe(true));

    for (let index = 0; index < 5; index += 1) {
      await user.tab();
      expect(dialog.contains(document.activeElement)).toBe(true);
    }
    await user.tab({ shift: true });
    expect(dialog.contains(document.activeElement)).toBe(true);
  });

  it("Esc đóng và trả focus về trigger", async () => {
    const user = userEvent.setup();
    render(<Sample />);
    const trigger = screen.getByRole("button", { name: "Mở hộp thoại" });

    await user.click(trigger);
    expect(await screen.findByRole("dialog")).toBeTruthy();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("dismissible=false: Esc không đóng", async () => {
    const user = userEvent.setup();
    render(<Sample dismissible={false} />);

    await user.click(screen.getByRole("button", { name: "Mở hộp thoại" }));
    expect(await screen.findByRole("dialog")).toBeTruthy();

    await user.keyboard("{Escape}");
    expect(screen.getByRole("dialog")).toBeTruthy();
  });

  it("nút đóng dùng labels.close và đóng hộp thoại", async () => {
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở hộp thoại" }));
    await screen.findByRole("dialog");

    await user.click(screen.getByRole("button", { name: "Đóng" }));
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  });

  it("title và labels.close bắt buộc ở kiểu TS (BR-24)", () => {
    // @ts-expect-error — `title` bắt buộc
    const missingTitle = <Dialog labels={{ close: "Đóng" }} />;
    // @ts-expect-error — `labels.close` bắt buộc
    const missingLabels = <Dialog title="Thiếu labels" />;
    expect(missingTitle).toBeTruthy();
    expect(missingLabels).toBeTruthy();
  });
});
