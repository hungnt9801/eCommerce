import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { BusinessSwitcher } from "../BusinessSwitcher/BusinessSwitcher";
import { UserMenu, type UserMenuLabels } from "../UserMenu/UserMenu";
import { Topbar } from "./Topbar";

const businesses = [
  { id: "a", name: "Cửa hàng A" },
  { id: "b", name: "Cửa hàng B" },
];

const userLabels: UserMenuLabels = {
  aria: "Menu người dùng",
  density: "Mật độ",
  theme: "Giao diện",
  themeDisabled: "Áp dụng từ WP-51",
  language: "Ngôn ngữ",
  comfortable: "Comfortable",
  compact: "Compact",
  light: "Sáng",
  dark: "Tối",
};

function DemoTopbar({ multi = false }: { multi?: boolean }) {
  return (
    <Topbar
      brand="ECOMMERCE"
      businessSwitcher={
        <BusinessSwitcher
          businesses={multi ? businesses : businesses.slice(0, 1)}
          currentId="a"
          onSwitch={() => {}}
          labels={{ label: "Doanh nghiệp", aria: "Chọn doanh nghiệp" }}
        />
      }
      search={{ label: "Tìm kiếm…", onOpen: () => {} }}
      userMenu={
        <UserMenu
          name="Nguyễn Văn A"
          avatarText="NA"
          density="comfortable"
          onDensityChange={() => {}}
          theme="light"
          themeEnabled={false}
          logoutSlot={
            <button type="button" role="menuitem" className="ui-dropdown__item">
              Đăng xuất
            </button>
          }
          labels={userLabels}
        />
      }
    />
  );
}

const meta = {
  title: "Patterns/Topbar",
  component: Topbar,
  parameters: { layout: "fullscreen" },
} satisfies Meta<typeof Topbar>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Sáng — 1 doanh nghiệp",
  render: () => <DemoTopbar />,
};

export const MultiBusiness: Story = {
  name: "Nhiều doanh nghiệp",
  render: () => <DemoTopbar multi />,
};

export const Dark: Story = {
  name: "Tối",
  render: () => (
    <div data-theme="dark" style={{ background: "var(--surface-app)" }}>
      <DemoTopbar />
    </div>
  ),
};

export const Compact: Story = {
  name: "Compact",
  render: () => (
    <div data-density="compact">
      <DemoTopbar />
    </div>
  ),
};
