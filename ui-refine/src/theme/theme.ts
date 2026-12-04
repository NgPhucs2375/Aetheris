import type { ThemeConfig } from 'antd'

export const appTheme: ThemeConfig = {
  token: {
    colorPrimary: '#6C5CE7',
    colorInfo: '#6C5CE7',
    colorBgLayout: '#F5F5F7',
    colorText: '#1F1F1F',
    borderRadius: 10,
    fontFamily: "'Segoe UI', system-ui, -apple-system, sans-serif",
  },
  components: {
    Layout: {
      siderBg: '#FFFFFF',
      headerBg: '#FFFFFF',
    },
    Menu: {
      itemSelectedBg: '#EEEAFF',
      itemSelectedColor: '#4B3FBF',
    },
  },
}
