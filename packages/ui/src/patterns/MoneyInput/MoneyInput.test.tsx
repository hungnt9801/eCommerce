import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it } from "vitest";

import { MoneyInput, type MoneyInputLabels, type MoneyInputProps } from "./MoneyInput";

const LABELS: MoneyInputLabels = {
  invalidInteger: "Chỉ nhập số nguyên (VND)",
  tooLarge: "Số tiền quá lớn",
};

function Harness(
  props: Partial<Omit<MoneyInputProps, "value" | "onValueChange">> & {
    initial?: string | null;
  }
) {
  const { initial = null, ...rest } = props;
  const [value, setValue] = useState<string | null>(initial);
  return (
    <div>
      <MoneyInput
        aria-label="Số tiền"
        labels={LABELS}
        {...rest}
        value={value}
        onValueChange={setValue}
      />
      <output data-testid="raw">{value === null ? "null" : value}</output>
    </div>
  );
}

function moneyInput(): HTMLInputElement {
  return screen.getByLabelText("Số tiền") as HTMLInputElement;
}

function raw(): string {
  return screen.getByTestId("raw").textContent ?? "";
}

function change(text: string) {
  fireEvent.change(moneyInput(), { target: { value: text } });
}

describe("MoneyInput", () => {
  it("empty field is null, not zero", () => {
    render(<Harness />);
    expect(raw()).toBe("null");
    expect(moneyInput().value).toBe("");
  });

  it("accepts 0 when allowZero (default)", () => {
    render(<Harness />);
    fireEvent.change(moneyInput(), { target: { value: "0" } });
    expect(raw()).toBe("0");
    expect(moneyInput().value).toBe("0");
  });

  it("rejects 0 when allowZero is false", () => {
    render(<Harness allowZero={false} />);
    fireEvent.change(moneyInput(), { target: { value: "0" } });
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert").textContent).toBe("Chỉ nhập số nguyên (VND)");
  });

  it("stores raw digits and shows vi grouping", () => {
    render(<Harness initial="150000" />);
    expect(raw()).toBe("150000");
    expect(moneyInput().value).toBe("150.000");
  });

  it("accepts a correctly grouped vi amount", () => {
    render(<Harness />);
    change("1.470.000");
    expect(raw()).toBe("1470000");
    expect(moneyInput().value).toBe("1.470.000");
  });

  it("accepts comma as a group of exactly three digits", () => {
    render(<Harness />);
    change("1,250");
    expect(raw()).toBe("1250");
  });

  it("rejects a fractional part instead of rounding", () => {
    render(<Harness />);
    change("1.470,5");
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert").textContent).toBe("Chỉ nhập số nguyên (VND)");
    expect(moneyInput().getAttribute("aria-invalid")).toBe("true");
  });

  it("rejects an ambiguous short group (1,5)", () => {
    render(<Harness />);
    change("1,5");
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert")).toBeTruthy();
  });

  it("rejects a negative amount by default", () => {
    render(<Harness />);
    change("-5000");
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert")).toBeTruthy();
  });

  it("accepts a negative amount when allowNegative", () => {
    render(<Harness allowNegative />);
    change("-5000");
    expect(raw()).toBe("-5000");
    expect(moneyInput().value).toBe("-5.000");
  });

  it("keeps the old value and shows an error when pasted text is invalid", () => {
    render(<Harness initial="150000" />);
    expect(moneyInput().value).toBe("150.000");
    change("abc");
    expect(raw()).toBe("150000");
    expect(moneyInput().value).toBe("150.000");
    expect(screen.getByRole("alert")).toBeTruthy();
  });

  it("rejects more than 15 digits", () => {
    render(<Harness />);
    change("1234567890123456");
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert").textContent).toBe("Số tiền quá lớn");
  });

  it("ignores grouping spaces", () => {
    render(<Harness />);
    change(" 12 000 ");
    expect(raw()).toBe("12000");
  });

  it("uses en separators when locale is en", () => {
    render(<Harness locale="en" />);
    change("1,470,000");
    expect(raw()).toBe("1470000");
    expect(moneyInput().value).toBe("1,470,000");
  });

  it("reverts to the focus value on Escape when revertOnEscape", async () => {
    const user = userEvent.setup();
    render(<Harness initial="150000" revertOnEscape />);
    const input = moneyInput();
    await user.click(input);
    await user.type(input, "0");
    expect(raw()).toBe("1500000");
    await user.keyboard("{Escape}");
    expect(raw()).toBe("150000");
  });

  it("types raw digits with user-event and formats them", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    const input = moneyInput();
    await user.type(input, "150000");
    expect(raw()).toBe("150000");
    expect(input.value).toBe("150.000");
  });

  it("marks the numeric input mode and never renders the currency sign", () => {
    render(<Harness initial="150000" />);
    const input = moneyInput();
    expect(input.getAttribute("inputmode")).toBe("numeric");
    expect(input.value).not.toContain("₫");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Harness initial="150000" />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Harness initial="150000" invalid />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
