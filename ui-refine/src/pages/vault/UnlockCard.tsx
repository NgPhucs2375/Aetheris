import { useState } from 'react'
import { Alert, App as AntApp, Button, Card, Input, Space, Typography } from 'antd'
import { LockOutlined, UnlockOutlined } from '@ant-design/icons'
import { api } from '../../api'

interface UnlockCardProps {
  onUnlocked: (password: string) => void
}

export function UnlockCard({ onUnlocked }: UnlockCardProps) {
  const { message } = AntApp.useApp()
  const [password, setPassword] = useState('')
  const [loading, setLoading] = useState(false)
  const [justSetup, setJustSetup] = useState(false)

  const unlock = async () => {
    if (!password) {
      message.warning('Nhập mật khẩu chính trước.')
      return
    }
    setLoading(true)
    try {
      const result = await api.unlockVault(password)
      if (result.setup) setJustSetup(true)
      if (result.ok) {
        message.success('Phiên kho đã được mở khóa.')
        onUnlocked(password)
      } else {
        message.error('Không thể mở khóa kho. Hãy thử lại.')
      }
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không mở khóa được kho.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Card
      title={
        <Space>
          <LockOutlined />
          <span>Phiên kho đang khóa</span>
        </Space>
      }
    >
      <Space direction="vertical" size={12} style={{ width: '100%' }}>
        {justSetup && (
          <Alert type="info" showIcon message="Mật khẩu chính đã được thiết lập cho kho." />
        )}
        <Typography.Text type="secondary">
          Danh sách tài liệu vẫn hiển thị bình thường, nhưng cần mật khẩu chính để xem trước, giải
          mã, kiểm tra toàn vẹn và nhập tài liệu. Mật khẩu chỉ được giữ trong bộ nhớ phiên hiện tại.
        </Typography.Text>
        <Space.Compact style={{ width: '100%', maxWidth: 480 }}>
          <Input.Password
            prefix={<LockOutlined />}
            placeholder="Mật khẩu chính"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            onPressEnter={() => unlock()}
            autoFocus
          />
          <Button type="primary" icon={<UnlockOutlined />} loading={loading} onClick={() => unlock()}>
            Mở khóa
          </Button>
        </Space.Compact>
      </Space>
    </Card>
  )
}
