import type { ReactNode } from "react";
import {
  Archive,
  ArrowCounterClockwise,
  ArrowUUpLeft,
  ArrowsDownUp,
  ArrowsLeftRight,
  Bell,
  ChartBar,
  ChartLine,
  EnvelopeSimple,
  FileText,
  ListChecks,
  MapPin,
  MapTrifold,
  Package,
  PaperPlaneTilt,
  Percent,
  Receipt,
  SquaresFour,
  Star,
  Storefront,
  Tag,
  TreeStructure,
  UserGear,
  Users,
} from "@phosphor-icons/react";

/**
 * Icon Phosphor 20px theo `labelKey` của `MENU` (`docs/ui/07-shell-thi-diem.md` §3.6).
 *
 * App cấp icon cho `Sidebar`/`CommandPalette` của `packages/ui`; gói chỉ render node.
 * `labelKey` không có trong bảng ⇒ `undefined` — Sidebar tự render chấm tròn 6px
 * (không vỡ), nên thêm mục menu mới không bắt buộc phải thêm icon.
 *
 * ⚠️ Không dùng asset/logo của Nhanh (U4) — chỉ icon thư viện.
 */
export const SHELL_ICONS: Record<string, ReactNode> = {
  dashboard: <SquaresFour size={20} aria-hidden />,
  products: <Package size={20} aria-hidden />,
  brand: <Tag size={20} aria-hidden />,
  category: <TreeStructure size={20} aria-hidden />,
  inventory: <Archive size={20} aria-hidden />,
  stockInOut: <ArrowsDownUp size={20} aria-hidden />,
  stockCount: <ListChecks size={20} aria-hidden />,
  stockTransfer: <ArrowsLeftRight size={20} aria-hidden />,
  pos: <Storefront size={20} aria-hidden />,
  orders: <Receipt size={20} aria-hidden />,
  returns: <ArrowUUpLeft size={20} aria-hidden />,
  orderReturns: <ArrowCounterClockwise size={20} aria-hidden />,
  retailInvoices: <FileText size={20} aria-hidden />,
  promotions: <Percent size={20} aria-hidden />,
  customers: <Users size={20} aria-hidden />,
  staff: <UserGear size={20} aria-hidden />,
  loyalty: <Star size={20} aria-hidden />,
  revenue: <ChartLine size={20} aria-hidden />,
  reportInventory: <ChartBar size={20} aria-hidden />,
  notifTemplates: <Bell size={20} aria-hidden />,
  notifQueue: <EnvelopeSimple size={20} aria-hidden />,
  notifBatches: <PaperPlaneTilt size={20} aria-hidden />,
  addressReview: <MapPin size={20} aria-hidden />,
  addressMapping: <MapTrifold size={20} aria-hidden />,
};
