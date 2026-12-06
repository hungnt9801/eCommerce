import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useForm } from "react-hook-form";

import { Input } from "../../primitives/Input/Input";
import { Textarea } from "../../primitives/Textarea/Textarea";
import { Form } from "../Form/Form";
import { FormItem } from "./FormItem";

interface Values {
  code: string;
  note: string;
  price: string;
}

function DefaultDemo() {
  const form = useForm<Values>({
    defaultValues: { code: "SP-0001", note: "", price: "150000" },
  });
  return (
    <Form form={form} onValid={() => undefined} aria-label="Trường biểu mẫu">
      <FormItem
        name="code"
        label="Mã sản phẩm"
        control={form.control}
        required
        hint="Tối đa 20 ký tự, không dấu cách."
      >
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
      <FormItem name="price" label="Giá nhập" control={form.control}>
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
    </Form>
  );
}

function StatesDemo() {
  const form = useForm<Values>({
    defaultValues: { code: "", note: "", price: "" },
  });
  return (
    <Form form={form} onValid={() => undefined} aria-label="Các trạng thái trường">
      <FormItem name="code" label="Trường bắt buộc" control={form.control} required hint="Có gợi ý.">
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
      <FormItem
        name="price"
        label="Trường có lỗi"
        control={form.control}
        hint="Gợi ý bị thay bằng lỗi."
        error="Giá phải lớn hơn 0."
      >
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
      <FormItem name="note" label="Vùng văn bản" control={form.control} hint="Xuống dòng bằng Enter.">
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
    </Form>
  );
}

function DisabledDemo() {
  const form = useForm<Values>({
    defaultValues: { code: "SP-0001", note: "", price: "" },
  });
  return (
    <Form form={form} onValid={() => undefined} disabled aria-label="Biểu mẫu bị khoá">
      <FormItem name="code" label="Mã sản phẩm" control={form.control} required>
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
    </Form>
  );
}

const meta = {
  title: "Patterns/FormItem",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <div style={{ display: "grid", gap: "var(--space-6)" }}>
      <DefaultDemo />
      <StatesDemo />
      <DisabledDemo />
    </div>
  ),
};
