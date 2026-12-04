import { useState } from 'react'
import { Refine } from '@refinedev/core'
import { App as AntApp, ConfigProvider, Layout, Menu, Typography } from 'antd'
import { photinoDataProvider } from './providers/PhotinoDataProvider'
import { appTheme } from './theme/theme'
import { DashboardPage } from './pages/DashboardPage'
import { FinancePage } from './pages/FinancePage'
import { VaultPage } from './pages/VaultPage'
import { SchedulePage } from './pages/SchedulePage'

type PageKey = 'dashboard' | 'finance' | 'vault' | 'schedule'

const menuItems = [
  { key: 'dashboard', label: 'Tổng quan' },
  { key: 'finance', label: 'Tài chính' },
  { key: 'vault', label: 'Tài liệu' },
  { key: 'schedule', label: 'Công việc' },
]

export default function App() {
  const [page, setPage] = useState<PageKey>('dashboard')

  return (
    <Refine dataProvider={photinoDataProvider}>
      <ConfigProvider theme={appTheme}>
        <AntApp>
          <Layout style={{ minHeight: '100vh' }}>
          <Layout.Sider
            width={220}
            theme="light"
            style={{ borderRight: '1px solid #EDEDF2' }}
          >
            <div style={{ padding: '20px 24px' }}>
              <Typography.Text strong style={{ fontSize: 16 }}>
                Personal Workspace
              </Typography.Text>
              <Typography.Paragraph type="secondary" style={{ margin: 0, fontSize: 12 }}>
                Local-first
              </Typography.Paragraph>
            </div>
            <Menu
              mode="inline"
              selectedKeys={[page]}
              items={menuItems}
              onClick={({ key }) => setPage(key as PageKey)}
              style={{ borderInlineEnd: 'none' }}
            />
          </Layout.Sider>
          <Layout>
            <Layout.Header
              style={{
                background: '#FFFFFF',
                borderBottom: '1px solid #EDEDF2',
                paddingInline: 24,
                lineHeight: '64px',
              }}
            >
              <Typography.Text type="secondary">
                Quản lý tài chính · Kho tài liệu · Xếp lịch
              </Typography.Text>
            </Layout.Header>
            <Layout.Content style={{ padding: 24 }}>
              {page === 'dashboard' && <DashboardPage />}
              {page === 'finance' && <FinancePage />}
              {page === 'vault' && <VaultPage />}
              {page === 'schedule' && <SchedulePage />}
            </Layout.Content>
          </Layout>
        </Layout>
        </AntApp>
      </ConfigProvider>
    </Refine>
  )
}
