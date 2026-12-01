import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useForm } from "react-hook-form";
import { describe, expect, it, vi } from "vitest";

import { Form } from "../Form/Form";
import { Input } from "../../primitives/Input/Input";
import { Textarea } from "../../primitives/Textarea/Textarea";
import { FormItem, getFormFieldId } from "./FormItem";

interface Values {
  code: string;
  note: string;
}

function Harness({
  disabled = false,
  withError = false,
}: {
  disabled?: boolean;
  withError?: boolean;
}) {
  const form = useForm<Values>({ defaultValues: { code: "", note: "" } });
  return (
    <Form form={form} onValid={vi.fn()} disabled={disabled} aria-label="Sản phẩm">
      <FormItem
        name="code"
        label="Mã sản phẩm"
        control={form.control}
        required
        hint="Tối đa 20 ký tự"
      >
        {(field) => (
          <Input
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
            aria-invalid={field["aria-invalid"]}
          />
        )}
      </FormItem>
      <FormItem
        name="note"
        label="Ghi chú"
        control={form.control}
        hint="Không bắt buộc"
        error={withError ? "Ghi chú quá dài." : undefined}
      >
        {(field) => (
          <Textarea
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
            aria-invalid={field["aria-invalid"]}
          />
        )}
      </FormItem>
    </Form>
  );
}

function MissingControl() {
  return (
    // @ts-expect-error FormItem requires `control` (BR-37, D-363)
    <FormItem name="code" label="Mã sản phẩm">
      {(field) => <Input name={field.name} />}
    </FormItem>
  );
}

function MissingName() {
  const form = useForm<Values>();
  return (
    // @ts-expect-error FormItem requires `name` (BR-37, D-363)
    <FormItem label="Mã sản phẩm" control={form.control}>
      {(field) => <Input name={field.name} />}
    </FormItem>
  );
}

function MissingLabel() {
  const form = useForm<Values>();
  return (
    // @ts-expect-error FormItem requires `label` (BR-37, D-363)
    <FormItem name="code" control={form.control}>
      {(field) => <Input name={field.name} />}
    </FormItem>
  );
}

void MissingControl;
void MissingName;
void MissingLabel;

describe("FormItem", () => {
  it("derives a stable id from the field name", () => {
    expect(getFormFieldId("unitPrice")).toBe("ui-form-item-unitPrice");
    expect(getFormFieldId("lines.0.quantity")).toBe(
      "ui-form-item-lines-0-quantity"
    );
    expect(getFormFieldId("lines[0].quantity")).toBe(
      "ui-form-item-lines-0-quantity"
    );
  });

  it("wires label, hint, required and aria-required to the control", () => {
    render(<Harness />);
    const input = screen.getByLabelText(/Mã sản phẩm/);
    expect(input.hasAttribute("required")).toBe(true);
    expect(input.getAttribute("aria-required")).toBe("true");
    const describedBy = input.getAttribute("aria-describedby") ?? "";
    expect(describedBy.split(" ")).toContain(`${input.id}-hint`);
    expect(input.hasAttribute("aria-invalid")).toBe(false);

    const star = screen.getByText("*");
    expect(star.getAttribute("aria-hidden")).toBe("true");
  });

  it("replaces the hint with an alert error and marks the control invalid", () => {
    render(<Harness withError />);
    const textarea = screen.getByLabelText(/Ghi chú/);
    expect(textarea.getAttribute("aria-invalid")).toBe("true");
    const alert = screen.getByRole("alert");
    expect(alert.textContent).toBe("Ghi chú quá dài.");
    expect(alert.getAttribute("id")).toBe(`${textarea.id}-error`);
    expect(screen.queryByText("Không bắt buộc")).toBeNull();
    expect(textarea.getAttribute("aria-describedby") ?? "").not.toContain("-hint");
  });

  it("updates the controlled value as the user types", async () => {
    const user = userEvent.setup();
    render(<Harness />);
    const input = screen.getByLabelText(/Mã sản phẩm/);
    await user.type(input, "SP-01");
    expect((input as HTMLInputElement).value).toBe("SP-01");
  });

  it("forwards the Form disabled state to the control", () => {
    render(<Harness disabled />);
    expect((screen.getByLabelText(/Mã sản phẩm/) as HTMLInputElement).disabled).toBe(true);
    expect((screen.getByLabelText(/Ghi chú/) as HTMLTextAreaElement).disabled).toBe(true);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Harness />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Harness withError />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
