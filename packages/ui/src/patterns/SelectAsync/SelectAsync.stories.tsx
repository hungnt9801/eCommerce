import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useEffect, useRef, useState, type ReactNode } from "react";

import {
  SelectAsync,
  type SelectAsyncOption,
  type SelectAsyncPage,
} from "./SelectAsync";

const LABELS = {
  loading: "Đang tải…",
  empty: "Không có kết quả",
  error: "Không tải được dữ liệu",
  retry: "Thử lại",
  clear: "Xoá",
  placeholder: "Chọn sản phẩm",
  searchPlaceholder: "Tìm sản phẩm",
};

const PRODUCTS: SelectAsyncOption[] = [
  { value: "sp01", label: "Áo thun nam", description: "SP-001" },
  { value: "sp02", label: "Quần jeans", description: "SP-002" },
  { value: "sp03", label: "Giày thể thao", description: "SP-003" },
  { value: "sp04", label: "Mũ lưỡi trai", description: "SP-004" },
];

async function loadProducts(query: string): Promise<SelectAsyncPage> {
  const needle = query.trim().toLowerCase();
  const items = PRODUCTS.filter(
    (option) => option.label.toLowerCase().includes(needle)
  );
  return { items };
}

function loadSelected(value: string): Promise<SelectAsyncOption | null> {
  return Promise.resolve(PRODUCTS.find((option) => option.value === value) ?? null);
}

function loadForever(): Promise<SelectAsyncPage> {
  return new Promise(() => undefined);
}

async function loadEmpty(): Promise<SelectAsyncPage> {
  return { items: [] };
}

async function loadError(): Promise<SelectAsyncPage> {
  // `globalThis.Error`: the story export named `Error` shadows the global here.
  throw new globalThis.Error("demo");
}

/** Story-only helper: click the trigger once so the popover state is visible. */
function AutoOpen({ children }: { children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    ref.current
      ?.querySelector<HTMLButtonElement>("button.ui-combobox__trigger")
      ?.click();
  }, []);
  return <div ref={ref}>{children}</div>;
}

function DefaultDemo() {
  const [value, setValue] = useState<string | string[] | null>(null);
  return (
    <div style={{ width: 320 }}>
      <SelectAsync
        value={value}
        onValueChange={setValue}
        loadOptions={loadProducts}
        labels={LABELS}
        ariaLabel="Chọn sản phẩm"
      />
    </div>
  );
}

function LoadingDemo() {
  return (
    <div style={{ width: 320 }}>
      <AutoOpen>
        <SelectAsync
          value={null}
          onValueChange={() => undefined}
          loadOptions={loadForever}
          labels={LABELS}
          ariaLabel="Chọn sản phẩm"
        />
      </AutoOpen>
    </div>
  );
}

function EmptyDemo() {
  return (
    <div style={{ width: 320 }}>
      <AutoOpen>
        <SelectAsync
          value={null}
          onValueChange={() => undefined}
          loadOptions={loadEmpty}
          labels={LABELS}
          ariaLabel="Chọn sản phẩm"
        />
      </AutoOpen>
    </div>
  );
}

function ErrorDemo() {
  const [value, setValue] = useState<string | string[] | null>(null);
  return (
    <div style={{ width: 320 }}>
      <SelectAsync
        value={value}
        onValueChange={setValue}
        loadOptions={loadError}
        labels={LABELS}
        ariaLabel="Chọn sản phẩm"
      />
    </div>
  );
}

function MultipleDemo() {
  const [value, setValue] = useState<string | string[] | null>(["sp01", "sp03"]);
  return (
    <div style={{ width: 320 }}>
      <SelectAsync
        multiple
        value={value}
        onValueChange={setValue}
        loadOptions={loadProducts}
        loadSelected={loadSelected}
        labels={LABELS}
        ariaLabel="Chọn sản phẩm"
      />
    </div>
  );
}

const meta = {
  title: "Patterns/SelectAsync",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = { render: () => <DefaultDemo /> };
export const Loading: Story = { render: () => <LoadingDemo /> };
export const Empty: Story = { render: () => <EmptyDemo /> };
export const Error: Story = { render: () => <ErrorDemo /> };
export const Multiple: Story = { render: () => <MultipleDemo /> };
