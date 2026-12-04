import type { ThemeConfig } from 'antd'

export const appTheme: ThemeConfig = {
  token: {
    colorPrimary: '#6C5CE7',
    colorInfo: '#6C5CE7',
    colorSuccess: '#12B76A',
    colorWarning: '#F79009',
    colorError: '#F04438',
    colorBgLayout: '#F6F6FA',
    colorBgContainer: '#FFFFFF',
    colorBorderSecondary: '#ECECF3',
    colorText: '#1D1D29',
    colorTextSecondary: '#6B6B7B',
    borderRadius: 10,
    borderRadiusLG: 14,
    controlHeight: 36,
    fontFamily: "'Segoe UI Variable Text', 'Segoe UI', system-ui, -apple-system, sans-serif",
  },
  components: {
    Layout: {
      siderBg: '#FFFFFF',
      headerBg: '#FFFFFF',
      bodyBg: '#F6F6FA',
    },
    Menu: {
      itemSelectedBg: '#EFEBFF',
      itemSelectedColor: '#4B3FBF',
      itemBorderRadius: 10,
      itemMarginInline: 12,
      itemHeight: 42,
    },
    Card: {
      boxShadowTertiary: '0 1px 2px rgba(29, 29, 41, 0.05)',
    },
    Table: {
      headerBg: '#FAFAFD',
      headerColor: '#6B6B7B',
      rowHoverBg: '#FAFAFF',
    },
    Statistic: {
      contentFontSize: 22,
    },
    Tabs: {
      itemSelectedColor: '#4B3FBF',
      inkBarColor: '#6C5CE7',
    },
  },
}
