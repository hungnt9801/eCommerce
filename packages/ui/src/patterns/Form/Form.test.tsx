import {
  act,
  fireEvent,
  render,
  screen,
  waitFor,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useForm, useFormContext } from "react-hook-form";
import { describe, expect, it, vi } from "vitest";
import { z } from "zod";

import { Input } from "../../primitives/Input/Input";
import { FormItem } from "../FormItem/FormItem";
import { Form } from "./Form";

const BASIC_SCHEMA = z.object({
  code: z.string().min(1, "Mã là bắt buộc."),
});

const TRANSFORM_SCHEMA = z.object({
  amount: z
    .string()
    .min(1, "Số tiền là bắt buộc.")
    .transform((value) => Number(value)),
});

const LABELS = {
  summaryTitle: "Không lưu được — kiểm tra các trường được đánh dấu.",
  summaryMore: (remaining: number) => `và ${remaining} lỗi khác`,
  submitting: "Đang lưu…",
};

interface BranchAValues {
  code: string;
}

function BranchAForm({
  onValid,
  disabled = false,
}: {
  onValid: (values: BranchAValues) => void | Promise<void>;
  disabled?: boolean;
}) {
  const form = useForm<BranchAValues>({ defaultValues: { code: "" } });
  return (
    <Form
      form={form}
      onValid={onValid}
      disabled={disabled}
      labels={LABELS}
      aria-label="Biểu mẫu sản phẩm"
    >
      <FormItem name="code" label="Mã sản phẩm" control={form.control} required>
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
      <button type="submit">Lưu</button>
    </Form>
  );
}

// Branch (b) owns its form; fields read the control from the FormProvider.
function SchemaAmountFields() {
  const { control } = useFormContext<z.input<typeof TRANSFORM_SCHEMA>>();
  return (
    <>
      <FormItem name="amount" label="Số tiền" control={control}>
        {(field) => (
          <Input
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
          />
        )}
      </FormItem>
      <button type="submit">Lưu</button>
    </>
  );
}

function SchemaCodeFields() {
  const { control } = useFormContext<z.input<typeof BASIC_SCHEMA>>();
  return (
    <>
      <FormItem name="code" label="Mã sản phẩm" control={control} required>
        {(field) => (
          <Input
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
          />
        )}
      </FormItem>
      <button type="submit">Lưu</button>
    </>
  );
}

function MissingUnion() {
  // @ts-expect-error Form requires either `form` or `schema` + `defaultValues`
  return <Form />;
}

function BranchAWithSchema() {
  const form = useForm<BranchAValues>({ defaultValues: { code: "" } });
  // @ts-expect-error branch (a) must not accept `schema` or `defaultValues`
  return <Form form={form} schema={BASIC_SCHEMA} defaultValues={{ code: "" }} onValid={() => undefined} />;
}

void MissingUnion;
void BranchAWithSchema;

describe("Form", () => {
  it("creates the form from a schema and passes parsed values to onValid", async () => {
    const onValid = vi.fn();
    const user = userEvent.setup();

    render(
      <Form
        schema={TRANSFORM_SCHEMA}
        defaultValues={{ amount: "12" }}
        onValid={onValid}
        aria-label="Biểu mẫu số tiền"
      >
        <SchemaAmountFields />
      </Form>
    );

    const input = screen.getByLabelText("Số tiền");
    await user.clear(input);
    await user.type(input, "42");
    await user.click(screen.getByRole("button", { name: "Lưu" }));

    await waitFor(() => expect(onValid).toHaveBeenCalledTimes(1));
    expect(onValid).toHaveBeenCalledWith({ amount: 42 });
  });

  it("does not call onValid when the schema fails and focuses the first field", async () => {
    const onValid = vi.fn();
    const user = userEvent.setup();

    render(
      <Form
        schema={BASIC_SCHEMA}
        defaultValues={{ code: "" }}
        onValid={onValid}
        labels={LABELS}
        aria-label="Biểu mẫu sản phẩm"
      >
        <SchemaCodeFields />
      </Form>
    );

    await user.click(screen.getByRole("button", { name: "Lưu" }));

    await waitFor(() =>
      expect(screen.getAllByText("Mã là bắt buộc.").length).toBeGreaterThan(0)
    );
    expect(onValid).not.toHaveBeenCalled();
    const input = screen.getByLabelText(/Mã sản phẩm/);
    await waitFor(() => expect(document.activeElement).toBe(input));
    expect(input.getAttribute("aria-invalid")).toBe("true");
  });

  it("submits through Enter in a text input (keyboard)", async () => {
    const onValid = vi.fn();
    const user = userEvent.setup();
    render(<BranchAForm onValid={onValid} />);

    const input = screen.getByLabelText(/Mã sản phẩm/);
    await user.type(input, "SP-01{Enter}");

    await waitFor(() => expect(onValid).toHaveBeenCalledTimes(1));
    expect(onValid).toHaveBeenCalledWith({ code: "SP-01" });
  });

  it("keeps a single onValid call while a submit is in flight", async () => {
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    const onValid = vi.fn(async () => {
      await gate;
    });

    const { container } = render(<BranchAForm onValid={onValid} />);
    const formElement = container.querySelector("form");
    if (!formElement) throw new Error("form not rendered");
    const input = screen.getByLabelText(/Mã sản phẩm/);
    await userEvent.setup().type(input, "SP-01");

    fireEvent.submit(formElement);
    fireEvent.submit(formElement);
    fireEvent.submit(formElement);

    await waitFor(() => expect(onValid).toHaveBeenCalledTimes(1));
    await waitFor(() =>
      expect(formElement.getAttribute("aria-busy")).toBe("true")
    );

    await act(async () => {
      release();
    });
  });

  it("blocks submit when the Form is disabled", async () => {
    const onValid = vi.fn();
    const user = userEvent.setup();
    render(<BranchAForm onValid={onValid} disabled />);

    await user.click(screen.getByRole("button", { name: "Lưu" }));
    expect(onValid).not.toHaveBeenCalled();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <BranchAForm onValid={() => undefined} />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <BranchAForm onValid={() => undefined} />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
