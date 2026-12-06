import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import { PhoneInput } from "./PhoneInput";

const LABELS = {
  invalid: "Số điện thoại phải có 10–11 chữ số và bắt đầu bằng 0",
};

function DefaultDemo() {
  const [value, setValue] = useState("0901234567");
  return (
    <div style={{ width: 280 }}>
      <PhoneInput
        value={value}
        onValueChange={setValue}
        labels={LABELS}
        placeholder="Nhập số điện thoại"
        aria-label="Số điện thoại"
      />
    </div>
  );
}

function InvalidDemo() {
  const [value, setValue] = useState("0901234");
  return (
    <div style={{ width: 280 }}>
      <PhoneInput
        value={value}
        onValueChange={setValue}
        labels={LABELS}
        placeholder="Nhập số điện thoại"
        aria-label="Số điện thoại"
      />
    </div>
  );
}

const meta = {
  title: "Patterns/PhoneInput",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };
export const Invalid: Story = { render: () => <InvalidDemo /> };
