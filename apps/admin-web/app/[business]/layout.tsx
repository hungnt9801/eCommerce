import { redirect } from "next/navigation";
import { auth } from "@/lib/auth";
import { getGrantedPermissions } from "@/lib/api";
import { MENU, MENU_PERMISSIONS } from "@/lib/menu";
import { getThemeState } from "@/lib/theme";
import { ShellChrome } from "@/components/shell/ShellChrome";

// Mọi trang dưới `/{business}` phụ thuộc session + dữ liệu sống ⇒ không render tĩnh lúc build.
export const dynamic = "force-dynamic";

export default async function AdminLayout({
  children,
  params,
}: {
  children: React.ReactNode;
  params: Promise<{ business: string }>;
}) {
  const { business } = await params;
  const session = await auth();

  // 🔒 Guard ở server — không dựa vào middleware/client.
  if (!session?.accessToken) {
    redirect(`/login?next=/${encodeURIComponent(business)}`);
  }

  const granted = await getGrantedPermissions(MENU_PERMISSIONS);

  // Ẩn mục không có quyền; ẩn nhóm rỗng (đúng quy tắc menu 2 tầng của Nhanh).
  const menu = MENU.map((group) => ({
    ...group,
    items: group.items.filter((item) => !item.permission || granted.has(item.permission)),
  })).filter((group) => group.items.length > 0);

  // Mật độ đọc cookie `nh-density` ở server để `ShellChrome` hiển thị đúng trạng
  // thái trong menu người dùng (theme tối BẬT từ WP-51 — `D-344`, `D-397`).
  const { density } = await getThemeState();

  return (
    <ShellChrome
      business={business}
      businessName={business}
      userName={session.user?.name ?? undefined}
      density={density}
      menu={menu}
    >
      {children}
    </ShellChrome>
  );
}
