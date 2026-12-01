import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Input } from "../../primitives/Input/Input";
import { getFormFieldId } from "../FormItem/FormItem";
import { FormErrorSummary } from "./FormErrorSummary";

const LABELS = {
  summaryTitle: "Không lưu được — kiểm tra các trường được đánh dấu.",
  summaryMore: (remaining: number) => `và ${remaining} lỗi khác`,
};

const FIELDS = ["code", "unitPrice", "quantity"];

function SummaryDemo({
  errors,
}: {
  errors: { name: string; message: string }[];
}) {
  return (
    <div style={{ display: "grid", gap: "var(--space-4)" }}>
      <FormErrorSummary errors={errors} labels={LABELS} />
      {FIELDS.map((name) => (
        <label key={name} htmlFor={getFormFieldId(name)}>
          {name}
          <Input id={getFormFieldId(name)} name={name} />
        </label>
      ))}
    </div>
  );
}

const meta = {
  title: "Patterns/FormErrorSummary",
  component: FormErrorSummary,
  parameters: { layout: "centered" },
  args: { errors: [], labels: LABELS },
} satisfies Meta<typeof FormErrorSummary>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => (
    <SummaryDemo
      errors={[
        { name: "code", message: "Mã là bắt buộc." },
        { name: "unitPrice", message: "Giá phải lớn hơn 0." },
      ]}
    />
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <div style={{ display: "grid", gap: "var(--space-6)" }}>
      <SummaryDemo
        errors={[
          { name: "code", message: "Mã là bắt buộc." },
          { name: "unitPrice", message: "Giá phải lớn hơn 0." },
          { name: "quantity", message: "Số lượng phải lớn hơn 0." },
        ]}
      />
      <SummaryDemo
        errors={[
          { name: "code", message: "Lỗi 1." },
          { name: "unitPrice", message: "Lỗi 2." },
          { name: "quantity", message: "Lỗi 3." },
          { name: "code", message: "Lỗi 4." },
          { name: "unitPrice", message: "Lỗi 5." },
          { name: "quantity", message: "Lỗi 6." },
          { name: "code", message: "Lỗi 7." },
        ]}
      />
    </div>
  ),
};
