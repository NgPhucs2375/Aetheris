import { Card, Empty, Space, Typography } from 'antd'

export function SchedulePage() {
  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Công việc
      </Typography.Title>
      <Card>
        <Empty description="Chưa có đầu việc. Tạo task trong Backlog rồi chạy Auto-Schedule để lấp đầy tuần." />
      </Card>
    </Space>
  )
}
