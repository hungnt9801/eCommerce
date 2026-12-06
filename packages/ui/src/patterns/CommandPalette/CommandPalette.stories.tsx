import { useEffect, useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  CommandPalette,
  type CommandPaletteGroup,
  type CommandPaletteLabels,
} from "./CommandPalette";

const labels: CommandPaletteLabels = {
  title: "Tìm kiếm lệnh",
  placeholder: "Tìm lệnh hoặc màn hình…",
  empty: "Không có kết quả",
  close: "Đóng",
  hint: "Di chuyển và chọn",
  groupIds: { "Điều hướng": "Nhóm điều hướng màn hình" },
};

function OrdersIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M4 3.5h9l3 3v10H4v-13Z"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinejoin="round"
      />
      <path d="M7 9h6M7 12.5h4" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
    </svg>
  );
}

function ProductIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M3 6.5 10 3l7 3.5v7L10 17l-7-3.5v-7Z"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinejoin="round"
      />
      <path d="M3 6.5 10 10l7-3.5M10 10v7" stroke="currentColor" strokeWidth="1.5" />
    </svg>
  );
}

function WarehouseIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M2.5 8 10 3l7.5 5v8.5h-15V8Z"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinejoin="round"
      />
      <path d="M7 16.5v-5h6v5" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="round" />
    </svg>
  );
}

function PaletteIcon() {
  return (
    <svg viewBox="0 0 20 20" fill="none" aria-hidden="true" focusable="false">
      <path
        d="M10 3a7 7 0 1 0 0 14c1 0 1.5-.7 1.5-1.5 0-.9-.8-1.2-.8-2 0-.7.6-1.2 1.3-1.2H14a3 3 0 0 0 3-3A7 7 0 0 0 10 3Z"
        stroke="currentColor"
        strokeWidth="1.5"
      />
      <circle cx="7" cy="8" r="1" fill="currentColor" />
      <circle cx="10" cy="6.5" r="1" fill="currentColor" />
    </svg>
  );
}

const GROUPS: CommandPaletteGroup[] = [
  {
    id: "nav",
    heading: "Điều hướng",
    items: [
      { id: "orders", label: "Đơn hàng", icon: <OrdersIcon /> },
      { id: "products", label: "Sản phẩm", icon: <ProductIcon />, keywords: "hàng hoá" },
      { id: "inventory", label: "Tồn kho", icon: <WarehouseIcon />, keywords: "kho" },
    ],
  },
  {
    id: "utility",
    heading: "Tiện ích",
    items: [
      { id: "density", label: "Đổi mật độ", icon: <PaletteIcon /> },
      { id: "theme", label: "Đổi giao diện", disabled: true },
    ],
  },
];

function ThemeScope({
  theme,
  density,
  children,
}: {
  theme?: "light" | "dark";
  density?: "comfortable" | "compact";
  children: ReactNode;
}) {
  useEffect(() => {
    const root = document.documentElement;
    if (theme) root.setAttribute("data-theme", theme);
    if (density) root.setAttribute("data-density", density);
    return () => {
      root.removeAttribute("data-theme");
      root.removeAttribute("data-density");
    };
  }, [theme, density]);

  return <>{children}</>;
}

function Demo({
  groups = GROUPS,
  initialOpen = true,
}: {
  groups?: CommandPaletteGroup[];
  initialOpen?: boolean;
}) {
  const [open, setOpen] = useState(initialOpen);

  return (
    <CommandPalette
      open={open}
      onOpenChange={setOpen}
      groups={groups}
      onSelect={() => setOpen(false)}
      labels={labels}
    />
  );
}

const meta = {
  title: "Patterns/CommandPalette",
  component: CommandPalette,
  parameters: { layout: "fullscreen" },
  args: {
    open: true,
    onOpenChange: () => {},
    groups: GROUPS,
    onSelect: () => {},
    labels,
  },
} satisfies Meta<typeof CommandPalette>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Open: Story = {
  name: "Mở",
  render: () => <Demo />,
};

export const Empty: Story = {
  name: "Không có kết quả",
  render: () => <Demo groups={[]} />,
};

export const Narrow: Story = {
  name: "Hẹp (360px)",
  render: () => (
    <>
      <style>
        {
          ".ui-dialog.ui-command-palette__dialog { width: min(360px, 92vw); max-width: min(360px, 92vw); }"
        }
      </style>
      <Demo />
    </>
  ),
};

export const Dark: Story = {
  name: "Tối",
  render: () => (
    <ThemeScope theme="dark">
      <Demo />
    </ThemeScope>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => (
    <ThemeScope density="compact">
      <Demo />
    </ThemeScope>
  ),
};
