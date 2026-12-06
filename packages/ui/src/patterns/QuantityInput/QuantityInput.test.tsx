import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it } from "vitest";

import {
  QuantityInput,
  type QuantityInputLabels,
  type QuantityInputProps,
} from "./QuantityInput";

const LABELS: QuantityInputLabels = {
  tooManyDecimals: "Tối đa 3 chữ số thập phân",
  invalid: "Số lượng không hợp lệ",
};

function Harness(
  props: Partial<Omit<QuantityInputProps, "value" | "onValueChange">> & {
    initial?: string | null;
  }
) {
  const { initial = null, ...rest } = props;
  const [value, setValue] = useState<string | null>(initial);
  return (
    <div>
      <QuantityInput
        aria-label="Số lượng"
        labels={LABELS}
        {...rest}
        value={value}
        onValueChange={setValue}
      />
      <output data-testid="raw">{value === null ? "null" : value}</output>
    </div>
  );
}

function quantityInput(): HTMLInputElement {
  return screen.getByLabelText("Số lượng") as HTMLInputElement;
}

function raw(): string {
  return screen.getByTestId("raw").textContent ?? "";
}

function change(text: string) {
  fireEvent.change(quantityInput(), { target: { value: text } });
}

describe("QuantityInput", () => {
  it("empty field is null, not zero", () => {
    render(<Harness />);
    expect(raw()).toBe("null");
    expect(quantityInput().value).toBe("");
  });

  it("accepts 0 when allowZero (default)", () => {
    render(<Harness />);
    change("0");
    expect(raw()).toBe("0");
  });

  it("reads a vi thousands group (1.250) as 1250", () => {
    render(<Harness />);
    change("1.250");
    expect(raw()).toBe("1250");
    expect(quantityInput().value).toBe("1.250");
  });

  it("normalises a vi decimal comma (1,25 -> 1.25)", () => {
    render(<Harness />);
    change("1,25");
    expect(raw()).toBe("1.25");
    expect(quantityInput().value).toBe("1,25");
  });

  it("treats three digits after a vi comma as decimals (1,250 -> 1.25)", () => {
    render(<Harness />);
    change("1,250");
    expect(raw()).toBe("1.25");
  });

  it("rejects a fourth decimal instead of rounding", () => {
    render(<Harness />);
    change("1,2500");
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert").textContent).toBe("Tối đa 3 chữ số thập phân");
    expect(quantityInput().getAttribute("aria-invalid")).toBe("true");
  });

  it("rejects mixed separators (1.2,5)", () => {
    render(<Harness />);
    change("1.2,5");
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert").textContent).toBe("Số lượng không hợp lệ");
  });

  it("rejects a negative quantity by default", () => {
    render(<Harness />);
    change("-2,5");
    expect(raw()).toBe("null");
    expect(screen.getByRole("alert")).toBeTruthy();
  });

  it("accepts a negative quantity when allowNegative", () => {
    render(<Harness allowNegative />);
    change("-2,5");
    expect(raw()).toBe("-2.5");
    expect(quantityInput().value).toBe("-2,5");
  });

  it("keeps the old value and shows an error when pasted text is invalid", () => {
    render(<Harness initial="1.25" />);
    expect(quantityInput().value).toBe("1,25");
    change("abc");
    expect(raw()).toBe("1.25");
    expect(quantityInput().value).toBe("1,25");
    expect(screen.getByRole("alert")).toBeTruthy();
  });

  it("drops trailing zeros (1,200 -> 1.2)", () => {
    render(<Harness />);
    change("1,200");
    expect(raw()).toBe("1.2");
  });

  it("separates by locale: en reads 1,250.5", () => {
    render(<Harness locale="en" />);
    change("1,250.5");
    expect(raw()).toBe("1250.5");
    expect(quantityInput().value).toBe("1,250.5");
  });

  it("renders the app-supplied unit label without fetching it", () => {
    render(<Harness unitLabel="kg" />);
    expect(screen.getByText("kg")).toBeTruthy();
  });

  it("reverts to the focus value on Escape when revertOnEscape", async () => {
    const user = userEvent.setup();
    render(<Harness initial="1.25" revertOnEscape />);
    const input = quantityInput();
    await user.click(input);
    await user.type(input, "5");
    expect(raw()).toBe("1.255");
    await user.keyboard("{Escape}");
    expect(raw()).toBe("1.25");
  });

  it("types digits with user-event and groups them", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    const input = quantityInput();
    await user.type(input, "1250");
    expect(raw()).toBe("1250");
    expect(input.value).toBe("1.250");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Harness initial="1.25" unitLabel="kg" />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Harness initial="1.25" unitLabel="kg" invalid />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
