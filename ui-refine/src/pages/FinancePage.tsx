import { Card, Empty, Space, Typography } from 'antd'

export function FinancePage() {
  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Tài chính
      </Typography.Title>
      <Card>
        <Empty description="Chưa có giao dịch. Tạo ví và danh mục để bắt đầu ghi nhận thu chi." />
      </Card>
    </Space>
  )
}
