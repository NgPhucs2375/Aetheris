import { useState } from 'react'
import { App as AntApp, Button, Card, Input, Space, Typography } from 'antd'
import { LockOutlined, SafetyCertificateOutlined, UnlockOutlined } from '@ant-design/icons'
import { api } from '../../api'

interface UnlockCardProps {
  isConfigured: boolean
  onUnlocked: (password: string) => void
}

export function UnlockCard({ isConfigured, onUnlocked }: UnlockCardProps) {
  const { message } = AntApp.useApp()
  const [password, setPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [loading, setLoading] = useState(false)

  const unlock = async () => {
    if (!password) {
      message.warning('Nhập mật khẩu chính.')
      return
    }
    if (!isConfigured && password.length < 8) {
      message.warning('Mật khẩu chính cần ít nhất 8 ký tự.')
      return
    }
    if (!isConfigured && password !== confirmation) {
      message.warning('Hai mật khẩu chưa khớp.')
      return
    }
    setLoading(true)
    try {
      if (isConfigured) {
        const result = await api.unlockVault(password)
        if (!result.ok) throw new Error('Không thể mở khóa kho. Hãy kiểm tra mật khẩu.')
      } else {
        await api.setupVaultPassword(password)
      }
      message.success(isConfigured ? 'Phiên kho đã được mở khóa.' : 'Đã thiết lập mật khẩu chính.')
      onUnlocked(password)
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không thể xác thực kho.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Card
      title={
        <Space>
          {isConfigured ? <LockOutlined /> : <SafetyCertificateOutlined />}
          <span>{isConfigured ? 'Phiên kho đang khóa' : 'Thiết lập bảo vệ cho kho'}</span>
        </Space>
      }
    >
      <Space direction="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Text type="secondary">
          {isConfigured
            ? 'Danh sách tài liệu vẫn hiển thị bình thường, nhưng cần mật khẩu chính để xem trước, giải mã, kiểm tra toàn vẹn và nhập tài liệu.'
            : 'Tạo mật khẩu chính để bảo vệ các tài liệu mới. Mật khẩu không thể khôi phục nếu bị quên.'}{' '}
          Mật khẩu chỉ được giữ trong bộ nhớ phiên hiện tại.
        </Typography.Text>
        <Space direction="vertical" size={8} style={{ width: '100%', maxWidth: 480 }}>
          <Input.Password
            prefix={<LockOutlined />}
            aria-label={isConfigured ? 'Mật khẩu chính' : 'Tạo mật khẩu chính'}
            placeholder={isConfigured ? 'Mật khẩu chính' : 'Tạo mật khẩu (ít nhất 8 ký tự)'}
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            onPressEnter={() => unlock()}
            autoComplete={isConfigured ? 'current-password' : 'new-password'}
            autoFocus
          />
          {!isConfigured && (
            <Input.Password
              prefix={<LockOutlined />}
              aria-label="Xác nhận mật khẩu chính"
              placeholder="Nhập lại mật khẩu chính"
              value={confirmation}
              onChange={(event) => setConfirmation(event.target.value)}
              onPressEnter={() => unlock()}
              autoComplete="new-password"
            />
          )}
          <Button
            type="primary"
            icon={isConfigured ? <UnlockOutlined /> : <SafetyCertificateOutlined />}
            loading={loading}
            onClick={() => unlock()}
          >
            {isConfigured ? 'Mở khóa' : 'Thiết lập mật khẩu'}
          </Button>
        </Space>
      </Space>
    </Card>
  )
}
