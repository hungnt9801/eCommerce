import { useEffect, useState } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useForm, type Control } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";

import {
  Accordion,
  AccordionItem,
  Alert,
  Badge,
  Button,
  Card,
  CardHeader,
  CardTitle,
  ConfirmDialog,
  DatePicker,
  DescriptionItem,
  DescriptionList,
  FileUpload,
  Form,
  FormItem,
  Input,
  MoneyInput,
  PageHeader,
  QuantityInput,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Textarea,
  type DatePickerLabels,
  type FileUploadLabels,
  type PageHeaderLabels,
  type UploadFile,
} from "../../../src/index";

/**
 * **Template `Templates/CRUD/Sua`** (§3.6.2, BR-23). Như `Tao` + `defaultValues`
 * từ dữ liệu, rail hiện `updatedAt`; `Dirty` rời trang ⇒ `ConfirmDialog`,
 * `Conflict` (409) ⇒ `Alert danger` + “Tải lại”, `DeleteAction` ở rail ⇒
 * `ConfirmDialog`. Dữ liệu giả, không gọi API.
 */

const SCHEMA = z.object({
  code: z.string().min(1, "Nhập mã sản phẩm."),
  name: z.string().min(1, "Nhập tên sản phẩm."),
  unit: z.string().min(1, "Chọn đơn vị tính."),
  unitPrice: z.string().min(1, "Nhập giá bán."),
  quantity: z.string().optional(),
  sku: z.string().optional(),
  status: z.string().min(1, "Chọn trạng thái."),
  note: z.string().optional(),
});

type Values = z.input<typeof SCHEMA>;

const RECORD: Values = {
  code: "SP-0001",
  name: "Áo thun cotton",
  unit: "piece",
  unitPrice: "150000",
  quantity: "25",
  sku: "AT-0001",
  status: "active",
  note: "Chất liệu cotton 100%, co giãn 4 chiều.",
};

const HEADER_LABELS: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

const DATE_LABELS: DatePickerLabels = {
  ariaLabel: "Ngày đăng bán",
  prevMonth: "Tháng trước",
  nextMonth: "Tháng sau",
};

const FILE_LABELS: FileUploadLabels = {
  dropzone: "Kéo ảnh vào đây hoặc bấm để chọn",
  browse: "Chọn ảnh",
  hint: (max) => `Tối đa ${max}`,
  remove: (name) => `Xoá ${name}`,
  retry: (name) => `Thử lại ${name}`,
  wrongType: (name) => `Định dạng ảnh không hỗ trợ: ${name}`,
  tooLarge: (name, max) => `Ảnh vượt quá ${max}: ${name}`,
  tooMany: (max) => `Chỉ chọn tối đa ${max} ảnh`,
  uploading: "Đang tải lên…",
  failed: "Tải lên thất bại",
  selected: "Đã chọn",
  done: "Xong",
};

const FORM_LABELS = {
  summaryTitle: "Không lưu được — kiểm tra các trường được đánh dấu.",
  summaryMore: (remaining: number) => `và ${remaining} lỗi khác`,
  submitting: "Đang lưu…",
};

const MONEY_LABELS = {
  invalidInteger: "Chỉ nhập số nguyên (VND)",
  tooLarge: "Số tiền quá lớn",
};

const QTY_LABELS = {
  tooManyDecimals: "Tối đa 3 chữ số thập phân",
  invalid: "Số lượng không hợp lệ",
};

const LEAVE_LABELS = {
  confirm: "Rời đi",
  cancel: "Ở lại",
};

const DELETE_LABELS = {
  confirm: "Xoá",
  cancel: "Không",
};

function useNarrow(): boolean {
  const [narrow, setNarrow] = useState(false);
  useEffect(() => {
    if (
      typeof window === "undefined" ||
      typeof window.matchMedia !== "function"
    ) {
      return;
    }
    const query = window.matchMedia("(max-width: 1024px)");
    const update = () => setNarrow(query.matches);
    update();
    query.addEventListener?.("change", update);
    return () => query.removeEventListener?.("change", update);
  }, []);
  return narrow;
}

function GeneralFields({ control }: { control: Control<Values> }) {
  return (
    <Card as="section">
      <CardHeader>
        <CardTitle as="h2">Thông tin chung</CardTitle>
      </CardHeader>
      <div style={{ display: "grid", gap: "var(--space-4)" }}>
        <FormItem
          name="code"
          label="Mã sản phẩm"
          control={control}
          required
          hint="Không đổi được sau khi lưu."
        >
          {(field) => (
            <Input
              name={field.name}
              id={field.id}
              value={field.value}
              onChange={field.onChange}
              onBlur={field.onBlur}
              ref={field.ref}
              readOnly
              aria-invalid={field["aria-invalid"]}
            />
          )}
        </FormItem>

        <FormItem name="name" label="Tên sản phẩm" control={control} required>
          {(field) => (
            <Input
              name={field.name}
              id={field.id}
              value={field.value}
              onChange={field.onChange}
              onBlur={field.onBlur}
              ref={field.ref}
              aria-invalid={field["aria-invalid"]}
            />
          )}
        </FormItem>

        <FormItem name="unit" label="Đơn vị tính" control={control} required>
          {(field) => (
            <Select value={field.value} onValueChange={field.onChange}>
              <SelectTrigger id={field.id} aria-label="Đơn vị tính">
                <SelectValue placeholder="Chọn đơn vị" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="piece">Cái</SelectItem>
                <SelectItem value="kg">Kg</SelectItem>
                <SelectItem value="box">Hộp</SelectItem>
              </SelectContent>
            </Select>
          )}
        </FormItem>

        <FormItem name="note" label="Mô tả" control={control}>
          {(field) => (
            <Textarea
              name={field.name}
              id={field.id}
              value={field.value}
              onChange={field.onChange}
              onBlur={field.onBlur}
              ref={field.ref}
              rows={4}
            />
          )}
        </FormItem>
      </div>
    </Card>
  );
}

function PricingFields({ control }: { control: Control<Values> }) {
  return (
    <Accordion type="multiple" defaultValue={["pricing"]}>
      <AccordionItem value="pricing" title="Giá & tồn kho">
        <div style={{ display: "grid", gap: "var(--space-4)" }}>
          <FormItem name="unitPrice" label="Giá bán" control={control} required>
            {(field) => (
              <MoneyInput
                name={field.name}
                id={field.id}
                value={field.value}
                onValueChange={(value) => field.onChange(value ?? "")}
                onBlur={field.onBlur}
                ref={field.ref}
                invalid={field["aria-invalid"]}
                labels={MONEY_LABELS}
              />
            )}
          </FormItem>

          <FormItem name="quantity" label="Số lượng" control={control}>
            {(field) => (
              <QuantityInput
                name={field.name}
                id={field.id}
                value={field.value ?? ""}
                onValueChange={(value) => field.onChange(value ?? "")}
                onBlur={field.onBlur}
                ref={field.ref}
                invalid={field["aria-invalid"]}
                unitLabel="cái"
                labels={QTY_LABELS}
              />
            )}
          </FormItem>

          <FormItem name="sku" label="Mã kho (SKU)" control={control}>
            {(field) => (
              <Input
                name={field.name}
                id={field.id}
                value={field.value ?? ""}
                onChange={field.onChange}
                onBlur={field.onBlur}
                ref={field.ref}
              />
            )}
          </FormItem>
        </div>
      </AccordionItem>
    </Accordion>
  );
}

interface RailProps {
  control: Control<Values>;
  onDelete: () => void;
}

function RailFields({ control, onDelete }: RailProps) {
  const [date, setDate] = useState<Date | null>(null);
  const [files, setFiles] = useState<UploadFile[]>([]);

  return (
    <div style={{ display: "grid", gap: "var(--space-4)" }}>
      <Card>
        <CardHeader>
          <CardTitle as="h2">Trạng thái & thời gian</CardTitle>
        </CardHeader>
        <div style={{ display: "grid", gap: "var(--space-4)" }}>
          <FormItem name="status" label="Trạng thái" control={control} required>
            {(field) => (
              <Select value={field.value} onValueChange={field.onChange}>
                <SelectTrigger id={field.id} aria-label="Trạng thái bán">
                  <SelectValue placeholder="Chọn trạng thái" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="active">Đang bán</SelectItem>
                  <SelectItem value="stopped">Ngừng bán</SelectItem>
                  <SelectItem value="draft">Bản nháp</SelectItem>
                </SelectContent>
              </Select>
            )}
          </FormItem>

          <div style={{ display: "grid", gap: "var(--space-2)" }}>
            <span
              style={{
                fontSize: "var(--text-sm)",
                fontWeight: 600,
                color: "var(--text)",
              }}
            >
              Ngày đăng bán
            </span>
            <DatePicker
              value={date}
              onChange={(value) => setDate(value instanceof Date ? value : null)}
              labels={DATE_LABELS}
              placeholder="dd/mm/yyyy"
            />
          </div>
        </div>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle as="h2">Cập nhật</CardTitle>
        </CardHeader>
        <DescriptionList columns={1}>
          <DescriptionItem term="Cập nhật lần cuối">
            24/11/2026 09:12
          </DescriptionItem>
          <DescriptionItem term="Người sửa">Nguyễn Thu Hà</DescriptionItem>
          <DescriptionItem term="Phiên bản">3</DescriptionItem>
        </DescriptionList>
        <div style={{ marginTop: "var(--space-4)" }}>
          <Button type="button" variant="danger" onClick={onDelete}>
            Xoá sản phẩm
          </Button>
        </div>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle as="h2">Ảnh đại diện</CardTitle>
        </CardHeader>
        <FileUpload
          value={files}
          onChange={setFiles}
          upload={async (file: File): Promise<UploadFile> => ({
            id: file.name,
            name: file.name,
            size: file.size,
            type: file.type,
            status: "done",
            progress: 100,
          })}
          labels={FILE_LABELS}
          accept="image/*"
          maxFiles={1}
        />
      </Card>
    </div>
  );
}

interface SuaProps {
  variant?: "default" | "dirty" | "conflict" | "delete";
}

function SuaPage({ variant = "default" }: SuaProps) {
  const narrow = useNarrow();
  const [leaveOpen, setLeaveOpen] = useState(variant === "dirty");
  const [deleteOpen, setDeleteOpen] = useState(variant === "delete");
  const form = useForm<Values>({
    resolver: zodResolver(SCHEMA),
    defaultValues: RECORD,
  });

  return (
    <main
      style={{
        display: "grid",
        gap: "var(--space-4)",
        padding: "var(--space-6)",
      }}
    >
      <PageHeader
        labels={HEADER_LABELS}
        breadcrumb={[
          { label: "Tổng quan", href: "/" },
          { label: "Hàng hoá", href: "/products" },
          { label: "Sản phẩm", href: "/products" },
          { label: "SP-0001" },
        ]}
        title="Áo thun cotton"
        description="Mã SP-0001 · Đang bán · Cập nhật 24/11/2026 09:12"
        actions={
          variant === "dirty" ? <Badge tone="warning">Chưa lưu</Badge> : null
        }
      />

      {variant === "conflict" ? (
        <Alert
          tone="danger"
          title="Dữ liệu đã thay đổi ở nơi khác"
          actions={
            <Button type="button" variant="secondary" size="sm">
              Tải lại
            </Button>
          }
        >
          Bản ghi này vừa được người khác cập nhật. Tải lại để lấy phiên bản mới
          trước khi lưu.
        </Alert>
      ) : null}

      <Form
        form={form}
        onValid={() => undefined}
        labels={FORM_LABELS}
        aria-label="Biểu mẫu sửa sản phẩm"
      >
        <div
          style={{
            display: "grid",
            gridTemplateColumns: narrow ? "minmax(0,1fr)" : "minmax(0,1fr) 320px",
            gap: "var(--space-4)",
            alignItems: "start",
          }}
        >
          <div style={{ display: "grid", gap: "var(--space-6)" }}>
            <GeneralFields control={form.control} />
            <PricingFields control={form.control} />
          </div>

          <aside
            style={{
              display: "grid",
              gap: "var(--space-4)",
              position: narrow ? "static" : "sticky",
              top: "var(--space-4)",
            }}
          >
            <RailFields
              control={form.control}
              onDelete={() => setDeleteOpen(true)}
            />
          </aside>
        </div>

        <div
          style={{
            position: "sticky",
            bottom: 0,
            display: "flex",
            alignItems: "center",
            justifyContent: "space-between",
            gap: "var(--space-3)",
            minHeight: 56,
            padding: "var(--space-3) var(--space-6)",
            marginTop: "var(--space-4)",
            background: "var(--surface)",
            borderTop: "1px solid var(--border)",
          }}
        >
          <Button type="button" variant="ghost" onClick={() => setLeaveOpen(true)}>
            Huỷ
          </Button>
          <div style={{ display: "flex", gap: "var(--space-2)" }}>
            <Button type="button" variant="secondary">
              Lưu nháp
            </Button>
            <Button
              type="submit"
              variant="primary"
              loading={form.formState.isSubmitting}
              labels={{ loading: "Đang lưu…" }}
            >
              Lưu
            </Button>
          </div>
        </div>
      </Form>

      <ConfirmDialog
        open={leaveOpen}
        onOpenChange={setLeaveOpen}
        title="Rời trang?"
        description="Bạn có thay đổi chưa lưu. Rời đi sẽ mất các thay đổi này."
        labels={LEAVE_LABELS}
        tone="default"
      />

      <ConfirmDialog
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        title="Xoá sản phẩm?"
        description="Thao tác này không hoàn tác được."
        labels={DELETE_LABELS}
        onConfirm={() => setDeleteOpen(false)}
      />
    </main>
  );
}

const meta = {
  title: "Templates/CRUD/Sua",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <SuaPage />,
};

export const Dirty: Story = {
  render: () => <SuaPage variant="dirty" />,
};

export const Conflict: Story = {
  render: () => <SuaPage variant="conflict" />,
};

export const DeleteAction: Story = {
  render: () => <SuaPage variant="delete" />,
};
