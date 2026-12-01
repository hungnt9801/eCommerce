import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import { BarcodeInput } from "./BarcodeInput";

function DefaultDemo() {
  const [value, setValue] = useState("");
  return (
    <div style={{ width: 320 }}>
      <BarcodeInput
        value={value}
        onValueChange={setValue}
        onScan={() => undefined}
        scanLabel="Quét mã vạch"
        placeholder="Quét hoặc nhập mã vạch rồi Enter"
        aria-label="Mã vạch"
      />
    </div>
  );
}

function ScanEnterDemo() {
  const [value, setValue] = useState("8938505971234");
  const [lastScan, setLastScan] = useState<string | null>(null);
  return (
    <div style={{ display: "grid", gap: "var(--space-2)", width: 320 }}>
      <BarcodeInput
        value={value}
        onValueChange={setValue}
        onScan={setLastScan}
        scanLabel="Quét mã vạch"
        placeholder="Quét hoặc nhập mã vạch rồi Enter"
        aria-label="Mã vạch"
      />
      <span style={{ fontSize: "var(--font-size-xs)", color: "var(--text-muted-strong)" }}>
        {lastScan ? `Đã quét: ${lastScan}` : "Nhấn Enter khi ô có giá trị để quét thử."}
      </span>
    </div>
  );
}

const meta = {
  title: "Patterns/BarcodeInput",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };
export const ScanEnter: Story = { render: () => <ScanEnterDemo /> };
