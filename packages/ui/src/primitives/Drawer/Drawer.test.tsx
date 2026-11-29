import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Button } from "../Button/Button";
import { Drawer } from "./Drawer";

function Sample({
  side = "right",
  width = 400,
  dismissible = true,
}: {
  side?: "right" | "left";
  width?: number;
  dismissible?: boolean;
}) {
  return (
    <Drawer
      side={side}
      width={width}
      dismissible={dismissible}
      trigger={<Button variant="primary">Mở ngăn kéo</Button>}
      title="Chi tiết lô nhập"
      description="Thông tin lô và nhà cung cấp."
      labels={{ close: "Đóng" }}
      footer={
        <>
          <Button variant="secondary">Huỷ</Button>
          <Button variant="primary">Lưu</Button>
        </>
      }
    >
      <p>Nội dung chi tiết lô nhập.</p>
    </Drawer>
  );
}

describe("Drawer", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở ngăn kéo" }));
    const sheet = await screen.findByRole("dialog");
    expect(sheet).toBeTruthy();

    const results = await axe(sheet);
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở ngăn kéo" }));
    const sheet = await screen.findByRole("dialog");
    expect(sheet).toBeTruthy();

    const results = await axe(sheet);
    expect(results).toHaveNoViolations();
  });

  it("focus trap: Tab/Shift+Tab không thoát ra ngoài", async () => {
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở ngăn kéo" }));
    const sheet = await screen.findByRole("dialog");
    await waitFor(() => expect(sheet.contains(document.activeElement)).toBe(true));

    for (let index = 0; index < 5; index += 1) {
      await user.tab();
      expect(sheet.contains(document.activeElement)).toBe(true);
    }
    await user.tab({ shift: true });
    expect(sheet.contains(document.activeElement)).toBe(true);
  });

  it("Esc đóng và trả focus về trigger", async () => {
    const user = userEvent.setup();
    render(<Sample />);
    const trigger = screen.getByRole("button", { name: "Mở ngăn kéo" });

    await user.click(trigger);
    expect(await screen.findByRole("dialog")).toBeTruthy();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("side và width áp lên phần tử content", async () => {
    const user = userEvent.setup();
    render(<Sample side="left" width={560} />);

    await user.click(screen.getByRole("button", { name: "Mở ngăn kéo" }));
    const sheet = await screen.findByRole("dialog");
    expect(sheet.className).toContain("ui-drawer--left");
    expect(sheet.style.width).toBe("560px");
  });

  it("dismissible=false: Esc không đóng", async () => {
    const user = userEvent.setup();
    render(<Sample dismissible={false} />);

    await user.click(screen.getByRole("button", { name: "Mở ngăn kéo" }));
    expect(await screen.findByRole("dialog")).toBeTruthy();

    await user.keyboard("{Escape}");
    expect(screen.getByRole("dialog")).toBeTruthy();
  });

  it("nút đóng dùng labels.close và đóng ngăn kéo", async () => {
    const user = userEvent.setup();
    render(<Sample />);

    await user.click(screen.getByRole("button", { name: "Mở ngăn kéo" }));
    await screen.findByRole("dialog");

    await user.click(screen.getByRole("button", { name: "Đóng" }));
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  });

  it("title và labels.close bắt buộc ở kiểu TS (BR-24)", () => {
    // @ts-expect-error — `title` bắt buộc
    const missingTitle = <Drawer labels={{ close: "Đóng" }} />;
    // @ts-expect-error — `labels.close` bắt buộc
    const missingLabels = <Drawer title="Thiếu labels" />;
    expect(missingTitle).toBeTruthy();
    expect(missingLabels).toBeTruthy();
  });
});
