import { useState } from 'react'
import { Refine } from '@refinedev/core'
import { App as AntApp, ConfigProvider, Layout, Menu, Space, Typography } from 'antd'
import {
  AppstoreOutlined,
  CalendarOutlined,
  FileProtectOutlined,
  SettingOutlined,
  WalletOutlined,
} from '@ant-design/icons'
import { photinoDataProvider } from './providers/PhotinoDataProvider'
import { appTheme } from './theme/theme'
import aetherisLogo from './assets/Aetheris.svg'
import { DashboardPage } from './pages/DashboardPage'
import { FinancePage } from './pages/finance/FinancePage'
import { VaultPage } from './pages/VaultPage'
import { SchedulePage } from './pages/schedule/SchedulePage'
import { SettingsPage } from './pages/SettingsPage'
import { CommandPalette } from './components/CommandPalette'
import { NotificationBell } from './components/NotificationBell'

export type PageKey = 'dashboard' | 'finance' | 'vault' | 'schedule' | 'settings'

const TODAY_LABEL = new Date().toLocaleDateString('vi-VN', {
  weekday: 'long',
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
})

const menuItems = [
  { key: 'dashboard', icon: <AppstoreOutlined />, label: 'Tổng quan' },
  { key: 'finance', icon: <WalletOutlined />, label: 'Tài chính' },
  { key: 'vault', icon: <FileProtectOutlined />, label: 'Tài liệu' },
  { key: 'schedule', icon: <CalendarOutlined />, label: 'Công việc' },
  { key: 'settings', icon: <SettingOutlined />, label: 'Cài đặt' },
]

const pageTitles: Record<PageKey, string> = {
  dashboard: 'Tổng quan',
  finance: 'Tài chính',
  vault: 'Kho tài liệu',
  schedule: 'Công việc',
  settings: 'Cài đặt',
}

export default function App() {
  const [page, setPage] = useState<PageKey>('dashboard')
  const [paletteOpen, setPaletteOpen] = useState(false)
  const [collapsed, setCollapsed] = useState(false)

  return (
    <Refine dataProvider={photinoDataProvider}>
      <ConfigProvider theme={appTheme}>
        <AntApp>
          <Layout style={{ minHeight: '100vh' }}>
            <Layout.Sider
              width={224}
              theme="light"
              collapsible
              collapsed={collapsed}
              onCollapse={setCollapsed}
              breakpoint="lg"
              style={{ borderRight: '1px solid var(--pw-border)' }}
            >
              <div
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  gap: 10,
                  padding: collapsed ? '20px 0 24px' : '18px 20px 24px',
                  justifyContent: collapsed ? 'center' : 'flex-start',
                }}
              >
                <img
                  src={aetherisLogo}
                  alt="Aetheris"
                  width={36}
                  height={36}
                  style={{ flexShrink: 0, borderRadius: 10 }}
                />
                {!collapsed && (
                  <div style={{ whiteSpace: 'nowrap', overflow: 'hidden' }}>
                    <div
                      style={{
                        fontWeight: 700,
                        fontSize: 16,
                        letterSpacing: '-0.01em',
                        lineHeight: '20px',
                      }}
                    >
                      Aetheris
                    </div>
                    <Typography.Text type="secondary" style={{ fontSize: 11 }}>
                      Local-first workspace
                    </Typography.Text>
                  </div>
                )}
              </div>
              <Menu
                mode="inline"
                selectedKeys={[page]}
                items={menuItems}
                onClick={({ key }) => setPage(key as PageKey)}
                style={{ borderInlineEnd: 'none' }}
              />
            </Layout.Sider>
            <Layout style={{ minWidth: 0 }}>
              <Layout.Header
                className="pw-app-header"
                style={{
                  background: 'var(--pw-bg)',
                  borderBottom: '1px solid var(--pw-border)',
                  paddingInline: 28,
                  lineHeight: '60px',
                  height: 60,
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  gap: 12,
                }}
              >
                <Typography.Text strong>{pageTitles[page]}</Typography.Text>
                <Space size={16} align="center" style={{ flexShrink: 0 }}>
                  <Typography.Text
                    keyboard
                    onClick={() => setPaletteOpen(true)}
                    style={{ cursor: 'pointer', fontSize: 11 }}
                  >
                    Ctrl K
                  </Typography.Text>
                  <NotificationBell />
                  <Typography.Text type="secondary" style={{ fontSize: 13, whiteSpace: 'nowrap' }}>
                    {TODAY_LABEL}
                  </Typography.Text>
                </Space>
              </Layout.Header>
              <Layout.Content
                className="pw-app-content"
                style={{ padding: 28, minWidth: 0, overflowX: 'hidden' }}
              >
                <div key={page} className="pw-page-enter">
                  {page === 'dashboard' && <DashboardPage onNavigate={setPage} />}
                  {page === 'finance' && <FinancePage />}
                  {page === 'vault' && <VaultPage />}
                  {page === 'schedule' && <SchedulePage />}
                  {page === 'settings' && <SettingsPage />}
                </div>
              </Layout.Content>
              <CommandPalette
                open={paletteOpen}
                onOpenChange={setPaletteOpen}
                onNavigate={setPage}
              />
            </Layout>
          </Layout>
        </AntApp>
      </ConfigProvider>
    </Refine>
  )
}
