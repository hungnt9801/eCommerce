import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import { QuantityInput } from "./QuantityInput";

const LABELS = {
  tooManyDecimals: "Tối đa 3 chữ số thập phân",
  invalid: "Số lượng không hợp lệ",
};

function DefaultDemo() {
  const [value, setValue] = useState<string | null>("1250.5");
  return (
    <QuantityInput
      value={value}
      onValueChange={setValue}
      locale="vi"
      unitLabel="kg"
      labels={LABELS}
      aria-label="Số lượng"
    />
  );
}

function CaseQuantity(props: {
  label: string;
  initial: string | null;
  locale?: string;
  allowNegative?: boolean;
  unitLabel?: string;
}) {
  const [value, setValue] = useState<string | null>(props.initial);
  return (
    <div style={{ display: "grid", gap: "var(--space-1)" }}>
      <span
        style={{ fontSize: "var(--font-size-xs)", color: "var(--text-muted-strong)" }}
      >
        {props.label}
      </span>
      <QuantityInput
        value={value}
        onValueChange={setValue}
        locale={props.locale ?? "vi"}
        allowNegative={props.allowNegative}
        unitLabel={props.unitLabel}
        labels={LABELS}
        aria-label={props.label}
      />
    </div>
  );
}

function EdgeCasesDemo() {
  return (
    <div style={{ display: "grid", gap: "var(--space-4)", width: 280 }}>
      <CaseQuantity label="Rỗng" initial={null} unitLabel="kg" />
      <CaseQuantity label="Không (0)" initial="0" />
      <CaseQuantity label="Ba chữ số lẻ" initial="0.001" unitLabel="kg" />
      <CaseQuantity label="Âm được phép" initial="-2.5" allowNegative unitLabel="kg" />
      <CaseQuantity label="Định dạng en" initial="1250.5" locale="en" />
    </div>
  );
}

function InvalidDemo() {
  return (
    <div style={{ display: "grid", gap: "var(--space-1)", width: 280 }}>
      <QuantityInput
        value="1.25"
        onValueChange={() => undefined}
        locale="vi"
        invalid
        unitLabel="kg"
        labels={LABELS}
        aria-label="Số lượng không hợp lệ"
      />
      <span style={{ fontSize: "var(--font-size-xs)", color: "var(--danger-on-soft)" }}>
        Lỗi từ schema/Zod hiển thị trong FormItem.
      </span>
    </div>
  );
}

const meta = {
  title: "Patterns/QuantityInput",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };
export const EdgeCases: Story = { render: () => <EdgeCasesDemo /> };
export const Invalid: Story = { render: () => <InvalidDemo /> };
