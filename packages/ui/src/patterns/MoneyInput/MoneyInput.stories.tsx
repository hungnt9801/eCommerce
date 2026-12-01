import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import { MoneyInput } from "./MoneyInput";

const LABELS = {
  invalidInteger: "Chỉ nhập số nguyên (VND)",
  tooLarge: "Số tiền quá lớn",
};

function DefaultDemo() {
  const [value, setValue] = useState<string | null>("1470000");
  return (
    <MoneyInput
      value={value}
      onValueChange={setValue}
      locale="vi"
      labels={LABELS}
      aria-label="Số tiền"
    />
  );
}

function CaseMoney(props: {
  label: string;
  initial: string | null;
  locale?: string;
  allowNegative?: boolean;
  allowZero?: boolean;
}) {
  const [value, setValue] = useState<string | null>(props.initial);
  return (
    <div style={{ display: "grid", gap: "var(--space-1)" }}>
      <span
        style={{ fontSize: "var(--font-size-xs)", color: "var(--text-muted-strong)" }}
      >
        {props.label}
      </span>
      <MoneyInput
        value={value}
        onValueChange={setValue}
        locale={props.locale ?? "vi"}
        allowNegative={props.allowNegative}
        allowZero={props.allowZero}
        labels={LABELS}
        aria-label={props.label}
      />
    </div>
  );
}

function EdgeCasesDemo() {
  return (
    <div style={{ display: "grid", gap: "var(--space-4)", width: 280 }}>
      <CaseMoney label="Rỗng" initial={null} />
      <CaseMoney label="Không (0)" initial="0" />
      <CaseMoney label="Âm bị chặn" initial={null} allowNegative={false} />
      <CaseMoney label="Âm được phép" initial="-5000" allowNegative />
      <CaseMoney label="Định dạng en" initial="1470000" locale="en" />
    </div>
  );
}

function InvalidDemo() {
  return (
    <div style={{ display: "grid", gap: "var(--space-1)", width: 280 }}>
      <MoneyInput
        value="150000"
        onValueChange={() => undefined}
        locale="vi"
        invalid
        labels={LABELS}
        aria-label="Số tiền không hợp lệ"
      />
      <span style={{ fontSize: "var(--font-size-xs)", color: "var(--danger-on-soft)" }}>
        Lỗi từ schema/Zod hiển thị trong FormItem.
      </span>
    </div>
  );
}

const meta = {
  title: "Patterns/MoneyInput",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };
export const EdgeCases: Story = { render: () => <EdgeCasesDemo /> };
export const Invalid: Story = { render: () => <InvalidDemo /> };
