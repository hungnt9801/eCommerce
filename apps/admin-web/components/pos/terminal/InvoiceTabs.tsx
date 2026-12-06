"use client";

import { useTranslations } from "next-intl";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { IconButton } from "@ecommerce/ui/primitives/IconButton";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@ecommerce/ui/primitives/Tabs";
import type { TabHoaDon } from "@/lib/pos";

/**
 * Dải tab hoá đơn + nút `+ HĐ mới` (A-02, `D-389`).
 * `Tabs` mặc định 38 comfortable / 34 compact — **không** override chiều cao tại call site.
 * Giữ `data-pos-tab`, `data-pos-tab-active` trên trigger và `data-pos-tab-moi` trên nút mới.
 */
export function InvoiceTabs({
  tabs,
  activeId,
  onSelect,
  onClose,
  onNew,
}: {
  tabs: TabHoaDon[];
  activeId: string | null;
  onSelect: (clientBillId: string) => void;
  onClose: (clientBillId: string) => void;
  onNew: () => void;
}) {
  const t = useTranslations("common.pos");

  return (
    <div className="flex items-center gap-1 flex-wrap border-b" style={{ borderColor: "var(--border)" }}>
      <Tabs value={activeId ?? ""} onValueChange={onSelect} className="min-w-0">
        {/* `TabsList` mang `display: contents` để trigger là item của lưới flex ngoài;
            nút đóng là **sibling ngoài** `role=tablist` (axe `aria-required-children`),
            `order` xen kẽ giữ cặp tab + nút đóng cạnh nhau. */}
        <div className="flex items-center gap-1 flex-wrap">
          <TabsList aria-label={t("tabs.label")} style={{ display: "contents" }}>
            {tabs.map((tab, i) => {
              const dangChon = tab.clientBillId === activeId;
              const soTab = i + 1;

              return (
                <TabsTrigger
                  key={tab.clientBillId}
                  value={tab.clientBillId}
                  data-pos-tab={i}
                  data-pos-tab-active={dangChon ? "1" : "0"}
                  style={{ order: i * 2 }}
                >
                  <span>{t("tabs.item", { number: soTab })}</span>
                  {tab.trangThai === "offline" && (
                    <Badge tone="warning" size="sm">
                      <span aria-hidden="true">⏳</span> {t("tabs.offline")}
                    </Badge>
                  )}
                  {tab.trangThai === "error" && (
                    <Badge tone="danger" size="sm">
                      <span aria-hidden="true">⚠</span> {t("tabs.error")}
                    </Badge>
                  )}
                </TabsTrigger>
              );
            })}
          </TabsList>

          {tabs.map((tab, i) => (
            <IconButton
              key={tab.clientBillId}
              size="xs"
              variant="ghost"
              aria-label={t("tabs.close", { number: i + 1 })}
              onClick={() => onClose(tab.clientBillId)}
              style={{ order: i * 2 + 1 }}
            >
              ×
            </IconButton>
          ))}
        </div>

        {/* Panel rỗng ẩn cho MỖI tab ⇒ `aria-controls` của mọi trigger có đích thật (axe). */}
        {tabs.map((tab) => (
          <TabsContent key={tab.clientBillId} value={tab.clientBillId} forceMount className="hidden" />
        ))}
      </Tabs>

      <Button
        type="button"
        variant="ghost"
        size="sm"
        onClick={onNew}
        title="F1"
        data-pos-tab-moi="1"
      >
        {t("tabs.new")}
      </Button>
    </div>
  );
}
