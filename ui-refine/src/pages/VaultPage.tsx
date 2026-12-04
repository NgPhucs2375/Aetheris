import { Card, Empty, Space, Typography } from 'antd'

export function VaultPage() {
  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Kho tài liệu
      </Typography.Title>
      <Card>
        <Empty description="Chưa có tài liệu. Kéo thả file để nén Zstd và mã hóa AES-256-GCM qua Rust core." />
      </Card>
    </Space>
  )
}
