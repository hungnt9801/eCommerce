import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

import { BarcodeInput, type BarcodeInputProps } from "./BarcodeInput";

type HarnessProps = Partial<Omit<BarcodeInputProps, "value" | "onValueChange" | "onScan">> & {
  initial?: string;
  onScan?: (code: string) => void;
  onSubmit?: () => void;
};

function Harness({ initial = "", onScan = () => undefined, onSubmit = () => undefined, ...rest }: HarnessProps) {
  const [value, setValue] = useState(initial);
  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      <BarcodeInput
        aria-label="Mã vạch"
        scanLabel="Quét mã vạch"
        placeholder="Quét hoặc nhập mã vạch rồi Enter"
        {...rest}
        value={value}
        onValueChange={setValue}
        onScan={onScan}
      />
      <button type="submit">Lưu</button>
    </form>
  );
}

function barcodeInput(): HTMLInputElement {
  return screen.getByLabelText("Mã vạch") as HTMLInputElement;
}

describe("BarcodeInput", () => {
  it("scans once on Enter with a value, clears the field and keeps the form from submitting", async () => {
    const user = userEvent.setup();
    const onScan = vi.fn();
    const onSubmit = vi.fn();
    render(<Harness onScan={onScan} onSubmit={onSubmit} />);
    const input = barcodeInput();

    await user.type(input, "8938505971234{Enter}");

    expect(onScan).toHaveBeenCalledTimes(1);
    expect(onScan).toHaveBeenCalledWith("8938505971234");
    expect(onSubmit).not.toHaveBeenCalled();
    expect(input.value).toBe("");
    expect(document.activeElement).toBe(input);
  });

  it("lets the form submit when Enter is pressed on an empty field", async () => {
    const user = userEvent.setup();
    const onScan = vi.fn();
    const onSubmit = vi.fn();
    render(<Harness onScan={onScan} onSubmit={onSubmit} />);
    const input = barcodeInput();

    await user.click(input);
    await user.keyboard("{Enter}");

    expect(onScan).not.toHaveBeenCalled();
    expect(onSubmit).toHaveBeenCalledTimes(1);
  });

  it("does not scan a pasted code without Enter", () => {
    const onScan = vi.fn();
    render(<Harness onScan={onScan} />);
    fireEvent.change(barcodeInput(), { target: { value: "8938505971234" } });
    expect(onScan).not.toHaveBeenCalled();
    expect(barcodeInput().value).toBe("8938505971234");
  });

  it("keeps the value after a scan when clearOnScan is false", async () => {
    const user = userEvent.setup();
    const onScan = vi.fn();
    render(<Harness initial="123" clearOnScan={false} onScan={onScan} />);
    const input = barcodeInput();

    await user.type(input, "{Enter}");

    expect(onScan).toHaveBeenCalledWith("123");
    expect(input.value).toBe("123");
  });

  it("clears the field on Escape by default", async () => {
    const user = userEvent.setup();
    render(<Harness initial="123" />);
    const input = barcodeInput();

    await user.click(input);
    await user.keyboard("{Escape}");

    expect(input.value).toBe("");
  });

  it("scans from the IconButton named through scanLabel", async () => {
    const user = userEvent.setup();
    const onScan = vi.fn();
    render(<Harness initial="456" onScan={onScan} />);

    const scanButton = screen.getByRole("button", { name: "Quét mã vạch" });
    await user.click(scanButton);

    expect(onScan).toHaveBeenCalledWith("456");
    expect(barcodeInput().value).toBe("");
  });

  it("does not scan when the button is pressed with an empty field", async () => {
    const user = userEvent.setup();
    const onScan = vi.fn();
    render(<Harness onScan={onScan} />);

    await user.click(screen.getByRole("button", { name: "Quét mã vạch" }));

    expect(onScan).not.toHaveBeenCalled();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Harness initial="8938505971234" />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Harness />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
