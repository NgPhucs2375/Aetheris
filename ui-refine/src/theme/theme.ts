import type { ThemeConfig } from 'antd'

export const appTheme: ThemeConfig = {
  token: {
    colorPrimary: '#1D4ED8',
    colorInfo: '#0284C7',
    colorSuccess: '#12B76A',
    colorWarning: '#F79009',
    colorError: '#F04438',
    colorBgLayout: '#F8FAFC',
    colorBgContainer: '#FFFFFF',
    colorBorderSecondary: '#E2E8F0',
    colorText: '#0F172A',
    colorTextSecondary: '#475569',
    borderRadius: 10,
    borderRadiusLG: 14,
    controlHeight: 36,
    fontFamily: "'Segoe UI Variable Text', 'Segoe UI', system-ui, -apple-system, sans-serif",
  },
  components: {
    Layout: {
      siderBg: '#FFFFFF',
      headerBg: '#FFFFFF',
      bodyBg: '#F8FAFC',
    },
    Menu: {
      itemSelectedBg: '#EFF6FF',
      itemSelectedColor: '#1E40AF',
      itemBorderRadius: 10,
      itemMarginInline: 12,
      itemHeight: 42,
    },
    Card: {
      boxShadowTertiary: '0 1px 2px rgba(15, 23, 42, 0.05)',
    },
    Table: {
      headerBg: '#F8FAFC',
      headerColor: '#475569',
      rowHoverBg: '#F0F9FF',
    },
    Statistic: {
      contentFontSize: 22,
    },
    Tabs: {
      itemSelectedColor: '#1E40AF',
      inkBarColor: '#1D4ED8',
    },
  },
}
