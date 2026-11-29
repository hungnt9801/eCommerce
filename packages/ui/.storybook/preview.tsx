import { useEffect } from "react";
import type { Decorator, Preview } from "@storybook/nextjs-vite";
import { withThemeByDataAttribute } from "@storybook/addon-themes";
// Font Inter tự host cho Storybook (S1 — `D-356`): đúng 4 weight 400/500/600/700.
import "@fontsource/inter/400.css";
import "@fontsource/inter/500.css";
import "@fontsource/inter/600.css";
import "@fontsource/inter/700.css";
import "../src/tokens/tokens.css";
import "../src/tokens/theme.css";
import "./preview.css";

/**
 * Đặt `data-density` + `lang` lên `<html>` của iframe theo toolbar global.
 * (Theme sáng/tối do `withThemeByDataAttribute` quản `data-theme`.)
 */
const withDensityAndLocale: Decorator = (Story, context) => {
  const density = String(context.globals.density ?? "comfortable");
  const locale = String(context.globals.locale ?? "vi");

  useEffect(() => {
    const root = document.documentElement;
    root.setAttribute("data-density", density);
    root.setAttribute("lang", locale);
  }, [density, locale]);

  return <Story />;
};

/**
 * Khung canvas story (S7 — BR-28). Story đơn lẻ đặt trên khung thẻ
 * (`--surface-card` + `--border-card` + `--shadow-sm`) nổi trên nền `--surface`;
 * story `AllStates` giữ nền `--surface-app` và không có khung thẻ.
 */
const withStoryCanvas: Decorator = (Story, context) => {
  const isAllStates = String(context.name ?? "").startsWith("AllStates");

  if (isAllStates) {
    return (
      <div
        style={{
          background: "var(--surface-app)",
          minHeight: "100vh",
          boxSizing: "border-box",
        }}
      >
        <Story />
      </div>
    );
  }

  return (
    <div
      style={{
        background: "var(--surface)",
        minHeight: "100vh",
        boxSizing: "border-box",
      }}
    >
      <div
        style={{
          background: "var(--surface-card)",
          border: "1px solid var(--border-card)",
          boxShadow: "var(--shadow-sm)",
          borderRadius: "var(--radius)",
          padding: "var(--space-6)",
          margin: "var(--space-6)",
        }}
      >
        <Story />
      </div>
    </div>
  );
};

const preview: Preview = {
  parameters: {
    layout: "fullscreen",
    a11y: { test: "todo" },
  },
  globalTypes: {
    density: {
      description: "Mật độ hiển thị",
      toolbar: {
        title: "Mật độ",
        icon: "component",
        items: [
          { value: "comfortable", title: "Comfortable" },
          { value: "compact", title: "Compact" },
        ],
        dynamicTitle: true,
      },
    },
    locale: {
      description: "Ngôn ngữ (affordance — WP-42 chưa có i18n)",
      toolbar: {
        title: "Ngôn ngữ",
        icon: "globe",
        items: [
          { value: "vi", title: "Tiếng Việt" },
          { value: "en", title: "English" },
        ],
        dynamicTitle: true,
      },
    },
  },
  initialGlobals: {
    theme: "Sáng",
    density: "comfortable",
    locale: "vi",
  },
  decorators: [
    withThemeByDataAttribute({
      themes: { "Sáng": "light", "Tối": "dark" },
      defaultTheme: "Sáng",
      attributeName: "data-theme",
    }),
    withDensityAndLocale,
    withStoryCanvas,
  ],
};

export default preview;
