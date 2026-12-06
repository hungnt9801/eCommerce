import { useState, type ReactNode } from "react";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { ConfirmDialog } from "./ConfirmDialog";

type HarnessProps = {
  requireTypedText?: string;
  tone?: "danger" | "default";
  pending?: boolean;
  error?: ReactNode;
  onConfirm?: () => void | Promise<void>;
  onCancel?: () => void;
  initialOpen?: boolean;
};

function Harness({
  requireTypedText,
  tone,
  pending,
  error,
  onConfirm,
  onCancel,
  initialOpen = false,
}: HarnessProps) {
  const [open, setOpen] = useState(initialOpen);

  const common = {
    open,
    onOpenChange: setOpen,
    title: "Xoá sản phẩm?",
    description: "Thao tác không hoàn tác được.",
    tone,
    pending,
    error,
    onConfirm,
    onCancel,
  };

  if (requireTypedText !== undefined) {
    return (
      <div>
        <button type="button" onClick={() => setOpen(true)}>
          Mở hộp
        </button>
        <ConfirmDialog
          {...common}
          requireTypedText={requireTypedText}
          labels={{
            confirm: "Xoá",
            cancel: "Huỷ",
            typeToConfirm: (text) => `Gõ “${text}” để xác nhận`,
            confirmMismatch: "Chưa khớp",
          }}
        />
      </div>
    );
  }

  return (
    <div>
      <button type="button" onClick={() => setOpen(true)}>
        Mở hộp
      </button>
      <ConfirmDialog {...common} labels={{ confirm: "Xoá", cancel: "Huỷ" }} />
    </div>
  );
}

describe("ConfirmDialog", () => {
  it("focuses Cancel by default when opened", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    await user.click(screen.getByRole("button", { name: "Mở hộp" }));
    expect(await screen.findByRole("alertdialog")).toBeTruthy();

    const cancel = screen.getByRole("button", { name: "Huỷ" });
    await waitFor(() => expect(document.activeElement).toBe(cancel));
  });

  it("calls onCancel once on Escape, closes and returns focus to the trigger", async () => {
    const user = userEvent.setup();
    const onCancel = vi.fn();
    render(<Harness onCancel={onCancel} />);
    const trigger = screen.getByRole("button", { name: "Mở hộp" });

    await user.click(trigger);
    await screen.findByRole("alertdialog");

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("alertdialog")).toBeNull());
    expect(onCancel).toHaveBeenCalledTimes(1);
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("calls onCancel once on Cancel and closes", async () => {
    const user = userEvent.setup();
    const onCancel = vi.fn();
    render(<Harness onCancel={onCancel} />);

    await user.click(screen.getByRole("button", { name: "Mở hộp" }));
    await screen.findByRole("alertdialog");
    await user.click(screen.getByRole("button", { name: "Huỷ" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).toBeNull());
    expect(onCancel).toHaveBeenCalledTimes(1);
  });

  it("does not close when the overlay is clicked", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    await user.click(screen.getByRole("button", { name: "Mở hộp" }));
    await screen.findByRole("alertdialog");

    const overlay = document.querySelector(".ui-alert-dialog__overlay");
    expect(overlay).not.toBeNull();
    if (overlay) await user.click(overlay);

    expect(screen.getByRole("alertdialog")).toBeTruthy();
  });

  it("uses the danger confirm variant by default and primary for tone=default", async () => {
    const first = render(<Harness initialOpen />);
    await screen.findByRole("alertdialog");
    expect(screen.getByRole("button", { name: "Xoá" }).className).toContain(
      "ui-btn--danger"
    );
    first.unmount();

    render(<Harness initialOpen tone="default" />);
    await screen.findByRole("alertdialog");
    expect(screen.getByRole("button", { name: "Xoá" }).className).toContain(
      "ui-btn--primary"
    );
  });

  it("keeps confirm disabled until the exact typed text matches", async () => {
    const user = userEvent.setup();
    render(<Harness initialOpen requireTypedText="XOA" />);
    await screen.findByRole("alertdialog");

    const confirm = screen.getByRole("button", { name: "Xoá" });
    const input = screen.getByLabelText("Gõ “XOA” để xác nhận");
    expect(confirm).toHaveProperty("disabled", true);

    await user.type(input, "xoa");
    expect(confirm).toHaveProperty("disabled", true);
    expect(screen.getByText("Chưa khớp")).toBeTruthy();

    await user.clear(input);
    await user.type(input, "XOA");
    expect(confirm).toHaveProperty("disabled", false);
  });

  it("shows loading + aria-busy and blocks repeat confirm while the promise is pending", async () => {
    const user = userEvent.setup();
    let resolvePromise: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      resolvePromise = resolve;
    });
    const onConfirm = vi.fn(() => gate);

    render(<Harness initialOpen onConfirm={onConfirm} />);
    await screen.findByRole("alertdialog");

    const confirm = screen.getByRole("button", { name: "Xoá" });
    await user.click(confirm);
    expect(onConfirm).toHaveBeenCalledTimes(1);
    expect(confirm).toHaveProperty("disabled", true);
    expect(confirm.getAttribute("aria-busy")).toBe("true");

    await user.click(confirm);
    expect(onConfirm).toHaveBeenCalledTimes(1);

    resolvePromise();
    await waitFor(() => expect(screen.queryByRole("alertdialog")).toBeNull());
  });

  it("stays open and re-enables confirm when the confirmation fails", async () => {
    const user = userEvent.setup();
    const onConfirm = vi.fn(() => Promise.reject(new Error("fail")));

    render(
      <Harness
        initialOpen
        error="Không xoá được sản phẩm."
        onConfirm={onConfirm}
      />
    );
    await screen.findByRole("alertdialog");

    await user.click(screen.getByRole("button", { name: "Xoá" }));
    await waitFor(() => expect(onConfirm).toHaveBeenCalledTimes(1));

    expect(screen.getByRole("alertdialog")).toBeTruthy();
    expect(screen.getByText("Không xoá được sản phẩm.")).toBeTruthy();
    await waitFor(() =>
      expect(screen.getByRole("button", { name: "Xoá" })).toHaveProperty(
        "disabled",
        false
      )
    );
  });

  it("spreads rest props (data-testid) onto the dialog content", async () => {
    render(
      <ConfirmDialog
        open
        onOpenChange={() => undefined}
        title="Xoá?"
        description="Không hoàn tác được."
        labels={{ confirm: "Xoá", cancel: "Huỷ" }}
        data-testid="confirm-dialog"
      />
    );

    const dialog = await screen.findByRole("alertdialog");
    expect(screen.getByTestId("confirm-dialog")).toBe(dialog);
  });

  it("requires title, description, labels and the typed label at the type level", () => {
    // @ts-expect-error — thiếu title/description/labels (BR-37)
    const missingAll = <ConfirmDialog open={false} />;
    // @ts-expect-error — thiếu labels.confirm (BR-37)
    const missingConfirm = <ConfirmDialog open={false} title="A" description="B" labels={{ cancel: "Huỷ" }} />;
    // @ts-expect-error — requireTypedText thiếu labels.typeToConfirm
    const missingTypedLabel = <ConfirmDialog open={false} title="A" description="B" requireTypedText="XOA" labels={{ confirm: "Xoá", cancel: "Huỷ" }} />;

    expect([missingAll, missingConfirm, missingTypedLabel]).toHaveLength(3);
  });

  it("has no axe violations in the light and dark themes", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(<Harness initialOpen requireTypedText="XOA" />);
    const lightDialog = await screen.findByRole("alertdialog");
    expect(await axe(lightDialog)).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const dark = render(<Harness initialOpen error="Không xoá được." />);
    const darkDialog = await screen.findByRole("alertdialog");
    expect(await axe(darkDialog)).toHaveNoViolations();
    dark.unmount();
  });
});
