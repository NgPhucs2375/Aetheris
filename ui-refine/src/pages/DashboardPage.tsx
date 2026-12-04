import { useState } from 'react'
import { Alert, Button, Card, Col, Row, Space, Statistic, Typography } from 'antd'
import { invoke } from '../providers/photinoBridge'

interface PingResult {
  pong: boolean
  version: string
}

type PingState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'ok'; result: PingResult }
  | { status: 'error'; message: string }

export function DashboardPage() {
  const [ping, setPing] = useState<PingState>({ status: 'idle' })

  const checkIpc = async () => {
    setPing({ status: 'loading' })
    try {
      const result = await invoke<PingResult>('system.ping')
      setPing({ status: 'ok', result })
    } catch (error) {
      setPing({
        status: 'error',
        message: error instanceof Error ? error.message : 'Lỗi không xác định.',
      })
    }
  }

  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Tổng quan
      </Typography.Title>

      <Row gutter={16}>
        <Col span={8}>
          <Card>
            <Statistic title="Thu chi tháng này" value={0} suffix="₫" />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic title="Tài liệu đã mã hóa" value={0} />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic title="Công việc trong tuần" value={0} />
          </Card>
        </Col>
      </Row>

      <Card title="Kiểm tra kết nối IPC (Photino → .NET → Rust)">
        <Space direction="vertical" size={12} style={{ width: '100%' }}>
          <Button type="primary" loading={ping.status === 'loading'} onClick={checkIpc}>
            Kiểm tra IPC
          </Button>
          {ping.status === 'ok' && (
            <Alert
              type="success"
              showIcon
              message={`IPC OK — personal_core v${ping.result.version}`}
            />
          )}
          {ping.status === 'error' && <Alert type="error" showIcon message={ping.message} />}
        </Space>
      </Card>
    </Space>
  )
}
