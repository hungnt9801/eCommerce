import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

/**
 * Catalog token T0 — `Tokens/Catalog` (`UI-42`).
 *
 * KHÔNG dùng pipeline Tailwind trong Storybook: mọi màu/kích thước đọc trực
 * tiếp `var(--…)` qua inline style (D2/BR-15). Theme sáng/tối + mật độ đổi
 * bằng toolbar global (`preview.tsx`); story `So sánh` còn dựng song song cả
 * 2 theme × 2 mật độ bằng thuộc tính lồng.
 */
const meta: Meta = {
  title: "Tokens/Catalog",
  parameters: { layout: "fullscreen" },
};
export default meta;

type Story = StoryObj;

const page: CSSProperties = {
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
  fontSize: "var(--font-size-base)",
  minHeight: "100vh",
  padding: "var(--space-6)",
  boxSizing: "border-box",
};

const section: CSSProperties = {
  background: "var(--surface)",
  border: "1px solid var(--border)",
  borderRadius: "var(--radius)",
  padding: "var(--space-4)",
  marginBottom: "var(--space-6)",
};

const heading: CSSProperties = {
  fontSize: "var(--font-size-lg)",
  fontWeight: "var(--fw-semibold)",
  margin: "0 0 var(--space-3)",
};

const grid: CSSProperties = {
  display: "grid",
  gridTemplateColumns: "repeat(auto-fill, minmax(160px, 1fr))",
  gap: "var(--space-2)",
};

function Swatch({ name }: { name: string }) {
  return (
    <div style={{ fontSize: "var(--font-size-xs)", lineHeight: "var(--leading-tight)" }}>
      <div
        style={{
          height: 48,
          borderRadius: "var(--radius-sm)",
          border: "1px solid var(--border)",
          background: `var(${name})`,
        }}
      />
      <code style={{ color: "var(--text-muted)" }}>{name}</code>
    </div>
  );
}

function Pill({ bg, fg }: { bg: string; fg: string }) {
  return (
    <span
      style={{
        display: "inline-block",
        padding: "2px var(--space-2)",
        borderRadius: "var(--radius-full)",
        background: `var(${bg})`,
        color: `var(${fg})`,
        fontSize: "var(--font-size-xs)",
        fontWeight: "var(--fw-medium)",
      }}
    >
      Aa — {bg}
    </span>
  );
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section style={section}>
      <h2 style={heading}>{title}</h2>
      {children}
    </section>
  );
}

const PRIMITIVES: Record<string, string[]> = {
  Blue: ["--nh-blue-50", "--nh-blue-100", "--nh-blue-300", "--nh-blue-400", "--nh-blue-500", "--nh-blue-600", "--nh-blue-700", "--nh-blue-800", "--nh-blue-950"],
  Green: ["--nh-green-50", "--nh-green-300", "--nh-green-400", "--nh-green-500", "--nh-green-600", "--nh-green-700", "--nh-green-800", "--nh-green-900", "--nh-green-950", "--nh-green-960"],
  "Teal/Cyan/Sky": ["--nh-teal-700", "--nh-cyan-300", "--nh-cyan-400", "--nh-cyan-600", "--nh-cyan-950", "--nh-sky-300"],
  "Orange/Amber/Yellow": ["--nh-orange-500", "--nh-amber-50", "--nh-amber-300", "--nh-amber-400", "--nh-amber-800", "--nh-amber-950", "--nh-yellow-50", "--nh-yellow-300", "--nh-yellow-800", "--nh-yellow-950"],
  Red: ["--nh-red-50", "--nh-red-300", "--nh-red-400", "--nh-red-500", "--nh-red-700", "--nh-red-800", "--nh-red-950"],
  "Gray/White": ["--nh-white", "--nh-gray-100", "--nh-gray-200", "--nh-gray-300", "--nh-gray-450", "--nh-gray-500", "--nh-gray-600", "--nh-gray-800", "--nh-gray-900"],
  Slate: ["--nh-slate-50", "--nh-slate-75", "--nh-slate-100", "--nh-slate-200", "--nh-slate-300", "--nh-slate-400", "--nh-slate-500", "--nh-slate-600", "--nh-slate-700", "--nh-slate-750", "--nh-slate-800", "--nh-slate-850", "--nh-slate-900", "--nh-slate-950"],
};

const SEMANTIC: Record<string, string[]> = {
  "Hành động": ["--action-primary", "--action-primary-hover", "--action-primary-active", "--action-primary-fg", "--action-primary-disabled", "--action-danger", "--action-danger-hover", "--action-secondary-border", "--action-secondary-hover-bg"],
  Link: ["--link", "--link-hover", "--link-active", "--link-text"],
  "Bề mặt": ["--surface", "--surface-card", "--surface-alt", "--surface-app", "--surface-overlay", "--surface-sidebar", "--surface-topbar", "--surface-row-hover"],
  Chữ: ["--text", "--text-muted", "--text-muted-strong", "--text-inverse", "--text-disabled"],
  "Viền/focus": ["--border", "--border-strong", "--border-card", "--focus-ring-color"],
  "Legacy alias": ["--primary", "--primary-hover", "--primary-active", "--success", "--success-hover", "--success-active", "--secondary", "--info", "--warning", "--danger", "--brand", "--bg-app", "--bg-surface", "--bg-subtle", "--sidebar-bg", "--sidebar-text", "--topbar-bg", "--topbar-text"],
};

const SOFT: Array<[string, string]> = [
  ["--success-soft", "--success-on-soft"],
  ["--danger-soft", "--danger-on-soft"],
  ["--warning-soft", "--warning-on-soft"],
  ["--warning-soft-2", "--warning-on-soft-2"],
  ["--info-soft", "--info-on-soft"],
  ["--primary-soft", "--primary-on-soft"],
];

const TYPE_SCALE = ["--font-size-2xs", "--font-size-xs", "--font-size-sm", "--font-size-base", "--font-size-lg", "--font-size-xl", "--font-size-2xl", "--font-size-3xl", "--font-size-4xl"];
const SPACING = ["--space-0", "--space-1", "--space-2", "--space-3", "--space-4", "--space-5", "--space-6", "--space-8", "--space-10", "--space-12"];
const RADII = ["--radius-sm", "--radius", "--radius-full"];
const SHADOWS = ["--shadow-sm", "--shadow-md", "--shadow-overlay"];
const MOTIONS = ["--motion-fast", "--motion-base", "--motion-slow"];

export const Palette: Story = {
  name: "Palette (primitive)",
  render: () => (
    <div style={page}>
      <Section title="Tầng gốc — hex khai một lần (@primitive)">
        {Object.entries(PRIMITIVES).map(([group, tokens]) => (
          <div key={group} style={{ marginBottom: "var(--space-4)" }}>
            <div style={{ fontSize: "var(--font-size-xs)", color: "var(--text-muted)", marginBottom: "var(--space-1)" }}>{group}</div>
            <div style={grid}>
              {tokens.map((t) => (
                <Swatch key={t} name={t} />
              ))}
            </div>
          </div>
        ))}
      </Section>
    </div>
  ),
};

export const Semantics: Story = {
  name: "Ngữ nghĩa (sáng/tối theo toolbar)",
  render: () => (
    <div style={page}>
      {Object.entries(SEMANTIC).map(([group, tokens]) => (
        <Section key={group} title={group}>
          <div style={grid}>
            {tokens.map((t) => (
              <Swatch key={t} name={t} />
            ))}
          </div>
        </Section>
      ))}
      <Section title="Trạng thái + nền nhạt (badge)">
        <div style={{ display: "flex", flexWrap: "wrap", gap: "var(--space-2)" }}>
          {SOFT.map(([bg, fg]) => (
            <Pill key={bg} bg={bg} fg={fg} />
          ))}
          <Pill bg="--badge-count-bg" fg="--badge-count-fg" />
          <Pill bg="--badge-count-bg-aa" fg="--badge-count-fg" />
        </div>
      </Section>
    </div>
  ),
};

export const TypeScale: Story = {
  name: "Thang chữ",
  render: () => (
    <div style={page}>
      <Section title="Inter — gốc 14px">
        {TYPE_SCALE.map((t) => (
          <div key={t} style={{ display: "flex", alignItems: "baseline", gap: "var(--space-4)", marginBottom: "var(--space-2)" }}>
            <code style={{ color: "var(--text-muted)", fontSize: "var(--font-size-xs)", width: 130 }}>{t}</code>
            <span style={{ fontSize: `var(${t})` }}>Quản lý bán hàng đa kênh — 0123456789</span>
          </div>
        ))}
      </Section>
    </div>
  ),
};

const MONEY_ROWS: Array<[string, string]> = [
  ["Bàn phím cơ", "1,250,000"],
  ["Chuột không dây", "690,000"],
  ["Tổng cộng", "1,940,000"],
];

const moneyCell: CSSProperties = {
  padding: "var(--table-cell-py) var(--table-cell-px)",
};

const moneyCellRight: CSSProperties = {
  ...moneyCell,
  textAlign: "right",
  fontVariantNumeric: "var(--font-variant-numeric)",
};

export const NumericAndHeadings: Story = {
  name: "Chữ số & tiêu đề (S5)",
  render: () => (
    <div style={page}>
      <Section title="S5 — cột tiền căn phải, tabular-nums">
        <table style={{ width: "100%", borderCollapse: "collapse", fontSize: "var(--font-size-base)" }}>
          <tbody>
            {MONEY_ROWS.map(([label, amount]) => (
              <tr key={label} style={{ borderBottom: "1px solid var(--border)" }}>
                <td style={moneyCell}>{label}</td>
                <td style={moneyCellRight}>{amount} ₫</td>
              </tr>
            ))}
          </tbody>
        </table>
        <code style={{ display: "block", marginTop: "var(--space-2)", fontSize: "var(--font-size-xs)", color: "var(--text-muted)" }}>
          font-variant-numeric: var(--font-variant-numeric)
        </code>
      </Section>
      <Section title="S5 — tiêu đề trang, tracking-tight">
        <h1
          style={{
            margin: 0,
            fontSize: "var(--font-size-2xl)",
            fontWeight: "var(--fw-semibold)",
            letterSpacing: "var(--tracking-tight)",
          }}
        >
          Danh sách đơn hàng
        </h1>
        <code style={{ display: "block", marginTop: "var(--space-2)", fontSize: "var(--font-size-xs)", color: "var(--text-muted)" }}>
          letter-spacing: var(--tracking-tight)
        </code>
      </Section>
    </div>
  ),
};

export const SpacingRadiusShadowMotion: Story = {
  name: "Khoảng cách / bo góc / bóng / chuyển động",
  render: () => (
    <div style={page}>
      <Section title="Khoảng cách 4px">
        {SPACING.map((t) => (
          <div key={t} style={{ display: "flex", alignItems: "center", gap: "var(--space-3)", marginBottom: "var(--space-1)" }}>
            <code style={{ color: "var(--text-muted)", fontSize: "var(--font-size-xs)", width: 130 }}>{t}</code>
            <div style={{ height: 10, width: `var(${t})`, background: "var(--action-primary)", borderRadius: "var(--radius-sm)" }} />
          </div>
        ))}
      </Section>
      <Section title="Bo góc">
        <div style={{ display: "flex", gap: "var(--space-4)" }}>
          {RADII.map((t) => (
            <div key={t} style={{ textAlign: "center", fontSize: "var(--font-size-xs)", color: "var(--text-muted)" }}>
              <div style={{ width: 72, height: 48, background: "var(--surface-alt)", border: "1px solid var(--border-strong)", borderRadius: `var(${t})` }} />
              {t}
            </div>
          ))}
        </div>
      </Section>
      <Section title="Bóng">
        <div style={{ display: "flex", gap: "var(--space-6)", padding: "var(--space-2)" }}>
          {SHADOWS.map((t) => (
            <div key={t} style={{ background: "var(--surface)", boxShadow: `var(${t})`, borderRadius: "var(--radius)", padding: "var(--space-4)", fontSize: "var(--font-size-xs)" }}>
              {t}
            </div>
          ))}
        </div>
      </Section>
      <Section title="Chuyển động">
        <div style={{ display: "flex", gap: "var(--space-4)" }}>
          {MOTIONS.map((t) => (
            <code key={t} style={{ fontSize: "var(--font-size-xs)", color: "var(--text-muted)" }}>{t}</code>
          ))}
        </div>
      </Section>
    </div>
  ),
};

function DensitySample({ label }: { label: string }) {
  return (
    <div style={{ marginBottom: "var(--space-4)" }}>
      <div style={{ fontSize: "var(--font-size-xs)", color: "var(--text-muted)", marginBottom: "var(--space-1)" }}>{label}</div>
      <div
        style={{
          display: "flex",
          alignItems: "center",
          gap: "var(--space-3)",
          height: "var(--row-h)",
          padding: "var(--table-cell-py) var(--table-cell-px)",
          background: "var(--surface)",
          borderBottom: "1px solid var(--border)",
          fontSize: "var(--font-size-base)",
        }}
      >
        <span style={{ color: "var(--text-muted)", fontSize: "var(--font-size-xs)", minWidth: 120 }}>row-h {label}</span>
        <span style={{ color: "var(--text-muted)", fontSize: "var(--font-size-xs)" }}>--row-h / --control-h</span>
      </div>
      <button
        type="button"
        style={{
          height: "var(--control-h)",
          padding: "0 14px",
          marginTop: "var(--space-2)",
          borderRadius: "var(--radius)",
          border: "1px solid var(--border)",
          background: "var(--action-primary)",
          color: "var(--action-primary-fg)",
          fontSize: "var(--font-size-base)",
        }}
      >
        Nút {label}
      </button>
    </div>
  );
}

export const Density: Story = {
  name: "Mật độ (comfortable / compact)",
  render: () => (
    <div style={page}>
      <Section title="data-density">
        <div data-density="comfortable">
          <DensitySample label="comfortable" />
        </div>
        <div data-density="compact">
          <DensitySample label="compact" />
        </div>
      </Section>
    </div>
  ),
};

function ThemePanel({ theme, title }: { theme: "light" | "dark"; title: string }) {
  return (
    <div data-theme={theme} style={{ flex: 1, background: "var(--surface-app)", padding: "var(--space-4)", borderRadius: "var(--radius)" }}>
      <div style={{ fontSize: "var(--font-size-xs)", color: "var(--text-muted)", marginBottom: "var(--space-2)" }}>{title}</div>
      <div style={{ background: "var(--surface)", border: "1px solid var(--border)", borderRadius: "var(--radius)", padding: "var(--space-4)", color: "var(--text)" }}>
        <div style={{ fontWeight: "var(--fw-semibold)", marginBottom: "var(--space-1)" }}>Thẻ trên {title}</div>
        <p style={{ color: "var(--text-muted)", margin: "0 0 var(--space-3)" }}>Chữ phụ — {title.toLowerCase()}.</p>
        <div style={{ display: "flex", gap: "var(--space-2)", flexWrap: "wrap" }}>
          <button
            type="button"
            style={{
              height: "var(--control-h)",
              padding: "0 14px",
              borderRadius: "var(--radius)",
              border: "1px solid var(--action-primary)",
              background: "var(--action-primary)",
              color: "var(--action-primary-fg)",
              fontSize: "var(--font-size-base)",
            }}
          >
            Thêm mới
          </button>
          <span style={{ color: "var(--link-text)", fontSize: "var(--font-size-base)" }}>Liên kết AA</span>
        </div>
        <div style={{ marginTop: "var(--space-3)", display: "flex", gap: "var(--space-2)", flexWrap: "wrap" }}>
          <Pill bg="--success-soft" fg="--success-on-soft" />
          <Pill bg="--warning-soft-2" fg="--warning-on-soft-2" />
          <Pill bg="--danger-soft" fg="--danger-on-soft" />
        </div>
      </div>
    </div>
  );
}

export const Compare: Story = {
  name: "So sánh sáng/tối × comfortable/compact",
  render: () => (
    <div style={page}>
      <Section title="Cùng token — 2 theme, 2 mật độ">
        <div style={{ display: "flex", gap: "var(--space-4)" }}>
          <ThemePanel theme="light" title="Sáng" />
          <ThemePanel theme="dark" title="Tối" />
        </div>
        <div style={{ display: "flex", gap: "var(--space-4)", marginTop: "var(--space-4)" }}>
          <div data-density="comfortable" style={{ flex: 1 }}>
            <DensitySample label="comfortable" />
          </div>
          <div data-density="compact" style={{ flex: 1 }}>
            <DensitySample label="compact" />
          </div>
        </div>
      </Section>
    </div>
  ),
};
