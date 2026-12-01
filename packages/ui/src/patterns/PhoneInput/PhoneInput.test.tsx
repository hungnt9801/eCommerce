import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it } from "vitest";

import {
  PhoneInput,
  isValidPhone,
  normalizePhone,
  type PhoneInputLabels,
  type PhoneInputProps,
} from "./PhoneInput";

const LABELS: PhoneInputLabels = {
  invalid: "Số điện thoại phải có 10–11 chữ số và bắt đầu bằng 0",
};

function Harness({
  initial = "",
  ...rest
}: Partial<Omit<PhoneInputProps, "value" | "onValueChange">> & {
  initial?: string;
}) {
  const [value, setValue] = useState(initial);
  return (
    <div>
      <PhoneInput
        aria-label="Số điện thoại"
        labels={LABELS}
        {...rest}
        value={value}
        onValueChange={setValue}
      />
      <output data-testid="raw">{value}</output>
    </div>
  );
}

function phoneInput(): HTMLInputElement {
  return screen.getByLabelText("Số điện thoại") as HTMLInputElement;
}

function raw(): string {
  return screen.getByTestId("raw").textContent ?? "";
}

describe("PhoneInput", () => {
  it("normalizePhone removes separators and converts a leading +84 once", () => {
    expect(normalizePhone("0912 345 678")).toBe("0912345678");
    expect(normalizePhone("0912.345.678")).toBe("0912345678");
    expect(normalizePhone("0912-345-678")).toBe("0912345678");
    expect(normalizePhone("(0912) 345 678")).toBe("0912345678");
    expect(normalizePhone("+84 912 345 678")).toBe("0912345678");
    expect(normalizePhone("+84912345678")).toBe("0912345678");
    expect(normalizePhone("+84 912 345 678", false)).toBe("84912345678");
  });

  it("isValidPhone accepts 10–11 digits starting with 0 and rejects the rest", () => {
    expect(isValidPhone("")).toBe(false);
    expect(isValidPhone("0901234567")).toBe(true);
    expect(isValidPhone("09012345678")).toBe(true);
    expect(isValidPhone("090123456789")).toBe(false);
    expect(isValidPhone("1901234567")).toBe(false);
  });

  it("strips separators while typing, including a +84 prefix typed key by key", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    const input = phoneInput();

    await user.type(input, "0912 345 678");
    expect(raw()).toBe("0912345678");
    expect(input.value).toBe("0912345678");

    await user.clear(input);
    await user.type(input, "+84 912 345 678");
    expect(raw()).toBe("0912345678");
    expect(input.value).toBe("0912345678");
  });

  it("normalises a pasted +84 number in one change", () => {
    render(<Harness />);
    fireEvent.change(phoneInput(), { target: { value: "+84 (912) 345-678" } });
    expect(raw()).toBe("0912345678");
  });

  it("keeps normalize=false and does not convert +84", async () => {
    const user = userEvent.setup();
    render(<Harness normalize={false} />);
    await user.type(phoneInput(), "+84912345678");
    expect(raw()).toBe("+84912345678");
  });

  it("marks an invalid non-empty value and shows labels.invalid without truncating", () => {
    render(<Harness initial="090123456789" />);
    const input = phoneInput();

    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.value).toBe("090123456789");
    expect(raw()).toBe("090123456789");
    expect(screen.getByRole("alert").textContent).toBe(LABELS.invalid);
  });

  it("treats empty as valid and clears the message when the value becomes valid", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    const input = phoneInput();

    expect(screen.queryByRole("alert")).toBeNull();
    expect(input.getAttribute("aria-invalid")).not.toBe("true");

    await user.type(input, "12");
    expect(screen.getByRole("alert").textContent).toBe(LABELS.invalid);

    await user.clear(input);
    await user.type(input, "0901234567");
    expect(screen.queryByRole("alert")).toBeNull();
    expect(raw()).toBe("0901234567");
  });

  it("uses inputMode=tel and autoComplete=tel and forwards rest props", () => {
    render(<Harness data-testid="field" />);
    const input = phoneInput();
    expect(input.getAttribute("inputmode")).toBe("tel");
    expect(input.getAttribute("autocomplete")).toBe("tel");
    expect(screen.getByTestId("field")).toBe(input);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Harness initial="0901234567" />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Harness initial="12345" />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
