import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import { Input } from "../../primitives/Input/Input";
import { Label } from "../../primitives/Label/Label";
import {
  Wizard,
  WizardStep,
  type WizardLabels,
  type WizardStepDef,
} from "./Wizard";

const LABELS: WizardLabels = {
  next: "Tiếp",
  back: "Quay lại",
  submit: "Hoàn tất",
  cancel: "Huỷ",
  stepOf: (index, total) => `Bước ${index}/${total}`,
  stepError: "Bước này còn lỗi",
  stepsAriaLabel: "Các bước kết nối sàn",
  stepStatus: {
    statusComplete: "Đã xong",
    statusCurrent: "Đang làm",
    statusUpcoming: "Chưa tới",
    statusError: "Có lỗi",
  },
};

const STEPS: WizardStepDef[] = [
  {
    id: "store",
    title: "Thông tin cửa hàng",
    description: "Mã cửa hàng và tên hiển thị trên sàn.",
  },
  {
    id: "credentials",
    title: "Khoá kết nối",
    description: "Dán khoá API do sàn cấp.",
  },
  {
    id: "review",
    title: "Kiểm tra",
    description: "Xác nhận trước khi bật đồng bộ.",
  },
];

function Harness({
  initial,
  stepErrors,
}: {
  initial: string;
  stepErrors?: Record<string, string>;
}) {
  const [current, setCurrent] = useState(initial);

  return (
    <div style={{ width: 720 }}>
      <Wizard
        steps={STEPS}
        current={current}
        onStepChange={setCurrent}
        onCancel={() => undefined}
        stepErrors={stepErrors}
        labels={LABELS}
      >
        <WizardStep id="store">
          <div style={{ display: "grid", gap: "var(--space-3)" }}>
            <div style={{ display: "grid", gap: "var(--space-1)" }}>
              <Label htmlFor="wizard-code">Mã cửa hàng</Label>
              <Input id="wizard-code" defaultValue="SHOP-001" />
            </div>
            <div style={{ display: "grid", gap: "var(--space-1)" }}>
              <Label htmlFor="wizard-name">Tên hiển thị</Label>
              <Input id="wizard-name" defaultValue="Cửa hàng Hà Nội" />
            </div>
          </div>
        </WizardStep>
        <WizardStep id="credentials">
          <div style={{ display: "grid", gap: "var(--space-1)" }}>
            <Label htmlFor="wizard-key">Khoá API</Label>
            <Input id="wizard-key" defaultValue="sk_live_••••" />
          </div>
        </WizardStep>
        <WizardStep id="review">
          <p>Kiểm tra lại thông tin rồi bấm Hoàn tất.</p>
        </WizardStep>
      </Wizard>
    </div>
  );
}

const meta = {
  title: "Patterns/Wizard",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <Harness initial="store" />,
};

export const MidStep: Story = {
  render: () => <Harness initial="credentials" />,
};

export const StepError: Story = {
  render: () => (
    <Harness
      initial="credentials"
      stepErrors={{ credentials: "Khoá API không đúng định dạng." }}
    />
  ),
};
