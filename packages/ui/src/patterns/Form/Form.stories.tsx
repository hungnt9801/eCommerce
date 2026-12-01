import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useEffect } from "react";
import { useForm, useFormContext, type Control } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";

import { applyFieldErrors, normalizeApiFailure } from "../../lib/api-failure";
import { Button } from "../../primitives/Button/Button";
import { Input } from "../../primitives/Input/Input";
import { Textarea } from "../../primitives/Textarea/Textarea";
import { FormItem } from "../FormItem/FormItem";
import { Form } from "./Form";

const SCHEMA = z.object({
  code: z.string().min(1, "Mã là bắt buộc."),
  unitPrice: z.string().min(1, "Giá là bắt buộc."),
  note: z.string().optional(),
});

type Values = z.input<typeof SCHEMA>;

const LABELS = {
  summaryTitle: "Không lưu được — kiểm tra các trường được đánh dấu.",
  summaryMore: (remaining: number) => `và ${remaining} lỗi khác`,
  submitting: "Đang lưu…",
};

const SERVER_BODY = {
  error: {
    code: "eCommerce:Product:0010",
    message: "Dữ liệu không hợp lệ.",
    validationErrors: [
      { message: "Mã đã tồn tại.", members: ["Code"] },
      { message: "Giá phải lớn hơn 0.", members: ["UnitPrice"] },
    ],
  },
};

function Fields({ control }: { control: Control<Values> }) {
  const { formState } = useFormContext<Values>();
  return (
    <>
      <FormItem name="code" label="Mã sản phẩm" control={control} required hint="Tối đa 20 ký tự">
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
      <FormItem name="unitPrice" label="Giá nhập" control={control}>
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
      <FormItem name="note" label="Ghi chú" control={control}>
        {(field) => (
          <Textarea
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
          />
        )}
      </FormItem>
      <div>
        <Button
          type="submit"
          variant="primary"
          loading={formState.isSubmitting}
          labels={{ loading: "Đang lưu…" }}
        >
          Lưu (F9)
        </Button>
      </div>
    </>
  );
}

function DefaultDemo() {
  const form = useForm<Values>({
    defaultValues: { code: "SP-0001", unitPrice: "150000", note: "" },
  });
  return (
    <Form form={form} onValid={() => undefined} aria-label="Biểu mẫu sản phẩm">
      <Fields control={form.control} />
    </Form>
  );
}

function ValidationErrorsDemo() {
  const form = useForm<Values>({
    resolver: zodResolver(SCHEMA),
    defaultValues: { code: "", unitPrice: "", note: "" },
  });
  useEffect(() => {
    void form.handleSubmit(() => undefined)();
  }, [form]);

  return (
    <Form
      form={form}
      onValid={() => undefined}
      labels={LABELS}
      aria-label="Biểu mẫu sản phẩm có lỗi"
    >
      <Fields control={form.control} />
    </Form>
  );
}

function ServerFieldErrorsDemo() {
  const form = useForm<Values>({
    defaultValues: { code: "SP-0001", unitPrice: "150000", note: "" },
  });
  useEffect(() => {
    applyFieldErrors(form, normalizeApiFailure(SERVER_BODY, 400));
  }, [form]);

  return (
    <Form
      form={form}
      onValid={() => undefined}
      labels={LABELS}
      aria-label="Biểu mẫu sản phẩm có lỗi server"
    >
      <Fields control={form.control} />
    </Form>
  );
}

const NEVER: Promise<void> = new Promise(() => undefined);

function SubmittingDemo() {
  const form = useForm<Values>({
    defaultValues: { code: "SP-0001", unitPrice: "150000", note: "" },
  });
  useEffect(() => {
    void form.handleSubmit(() => NEVER)();
  }, [form]);

  return (
    <Form
      form={form}
      onValid={() => NEVER}
      labels={LABELS}
      aria-label="Biểu mẫu đang lưu"
    >
      <Fields control={form.control} />
    </Form>
  );
}

const meta = {
  title: "Patterns/Form",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };
export const ValidationErrors: Story = { render: () => <ValidationErrorsDemo /> };
export const ServerFieldErrors: Story = { render: () => <ServerFieldErrorsDemo /> };
export const Submitting: Story = { render: () => <SubmittingDemo /> };

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <div style={{ display: "grid", gap: "var(--space-6)" }}>
      <DefaultDemo />
      <ValidationErrorsDemo />
      <ServerFieldErrorsDemo />
    </div>
  ),
};
