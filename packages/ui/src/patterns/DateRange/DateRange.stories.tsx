import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import { DateRange, type DateRangeValue } from "./DateRange";

const LABELS = {
  placeholder: "Chọn khoảng ngày",
  clear: "Xoá khoảng ngày",
  invalidRange: "Ngày kết thúc phải sau ngày bắt đầu",
  from: "Từ",
  to: "Đến",
  ariaLabel: "Khoảng ngày",
  prevMonth: "Tháng trước",
  nextMonth: "Tháng sau",
};

function DefaultDemo() {
  const [value, setValue] = useState<DateRangeValue>({
    from: new Date(2026, 11, 1),
    to: new Date(2026, 11, 7),
  });
  return (
    <div style={{ width: 320 }}>
      <DateRange value={value} onChange={setValue} labels={LABELS} />
    </div>
  );
}

function InvalidRangeDemo() {
  const [value, setValue] = useState<DateRangeValue>({
    from: new Date(2026, 11, 10),
    to: new Date(2026, 11, 1),
  });
  return (
    <div style={{ width: 320 }}>
      <DateRange value={value} onChange={setValue} labels={LABELS} />
    </div>
  );
}

function EmptyDemo() {
  const [value, setValue] = useState<DateRangeValue>({ from: null, to: null });
  return (
    <div style={{ width: 320 }}>
      <DateRange
        value={value}
        onChange={setValue}
        labels={LABELS}
        presets={[
          { label: "Hôm nay", days: 1 },
          { label: "7 ngày qua", days: 7 },
          { label: "30 ngày qua", days: 30 },
        ]}
      />
    </div>
  );
}

const meta = {
  title: "Patterns/DateRange",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };
export const InvalidRange: Story = { render: () => <InvalidRangeDemo /> };
export const Empty: Story = { render: () => <EmptyDemo /> };
