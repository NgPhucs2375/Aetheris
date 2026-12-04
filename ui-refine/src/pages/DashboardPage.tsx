import { useEffect, useState } from 'react'
import { Alert, Card, Col, Progress, Row, Space, Statistic, Tag, Typography } from 'antd'
import { api, formatMoney, type DashboardSummaryDto } from '../api'

export function DashboardPage() {
  const [summary, setSummary] = useState<DashboardSummaryDto | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    api
      .dashboard()
      .then(setSummary)
      .catch((reason: unknown) =>
        setError(reason instanceof Error ? reason.message : 'Không tải được tổng quan.'),
      )
  }, [])

  const alerts = (summary?.budgetAlerts ?? []).filter((alert) => alert.status >= 2)

  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Tổng quan
      </Typography.Title>

      {error && <Alert type="error" showIcon message={error} />}

      <Row gutter={16}>
        <Col span={6}>
          <Card>
            <Statistic
              title="Thu nhập tháng này"
              value={formatMoney(summary?.monthIncome ?? 0)}
              valueStyle={{ color: '#1F9D55' }}
            />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic
              title="Chi tiêu tháng này"
              value={formatMoney(summary?.monthExpense ?? 0)}
              valueStyle={{ color: '#D64545' }}
            />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic title="Tổng số dư ví" value={formatMoney(summary?.walletTotal ?? 0)} />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Space size={32}>
              <Statistic title="Tài liệu" value={summary?.vaultCount ?? 0} />
              <Statistic title="Việc đã xếp" value={summary?.activeTaskCount ?? 0} />
            </Space>
          </Card>
        </Col>
      </Row>

      <Card title="Cảnh báo ngân sách tháng này">
        {alerts.length === 0 ? (
          <Typography.Text type="secondary">
            Tất cả danh mục đang trong ngưỡng an toàn (&lt; 75% hạn mức).
          </Typography.Text>
        ) : (
          <Space direction="vertical" size={16} style={{ width: '100%' }}>
            {alerts.map((alert) => {
              const percent = alert.limit > 0 ? Math.round((alert.spent / alert.limit) * 100) : 0
              return (
                <div key={alert.categoryId}>
                  <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                    <Typography.Text strong>{alert.name}</Typography.Text>
                    <Space>
                      <Typography.Text type="secondary">
                        {formatMoney(alert.spent)} / {formatMoney(alert.limit)}
                      </Typography.Text>
                      <Tag color={alert.status === 3 ? 'error' : 'warning'}>
                        {alert.status === 3 ? 'Vượt hạn mức' : 'Cảnh báo 75%'}
                      </Tag>
                    </Space>
                  </Space>
                  <Progress
                    percent={Math.min(percent, 100)}
                    status={alert.status === 3 ? 'exception' : 'active'}
                    strokeColor={alert.status === 3 ? '#D64545' : '#E39A2C'}
                  />
                </div>
              )
            })}
          </Space>
        )}
      </Card>
    </Space>
  )
}
