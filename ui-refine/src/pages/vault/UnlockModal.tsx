import { useEffect, useState } from 'react'
import { App as AntApp, Form, Input, Modal, Typography } from 'antd'
import { LockOutlined } from '@ant-design/icons'
import { api } from '../../api'

interface UnlockModalProps {
  open: boolean
  isConfigured: boolean
  onClose: () => void
  onUnlocked: (password: string) => void
}

export function UnlockModal({ open, isConfigured, onClose, onUnlocked }: UnlockModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<{ password: string; confirmation: string }>()
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    if (open) form.resetFields()
  }, [open, form])

  const submit = async () => {
    const values = await form.validateFields()
    setLoading(true)
    try {
      if (isConfigured) {
        const result = await api.unlockVault(values.password)
        if (!result.ok) throw new Error('Không thể mở khóa kho. Hãy kiểm tra mật khẩu.')
      } else {
        await api.setupVaultPassword(values.password)
      }
      message.success(isConfigured ? 'Đã mở khóa kho.' : 'Đã thiết lập mật khẩu chính.')
      onUnlocked(values.password)
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không thể xác thực kho.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Modal
      title={isConfigured ? 'Mở khóa kho' : 'Thiết lập mật khẩu chính'}
      open={open}
      onCancel={onClose}
      onOk={() => submit()}
      okText={isConfigured ? 'Mở khóa' : 'Thiết lập'}
      cancelText="Hủy"
      confirmLoading={loading}
      width={420}
    >
      <Typography.Paragraph type="secondary">
        {isConfigured
          ? 'Hành động này cần mật khẩu chính.'
          : 'Tạo mật khẩu tối thiểu 8 ký tự và xác nhận lại. Nếu quên mật khẩu, dữ liệu đã mã hóa không thể khôi phục.'}{' '}
        Mật khẩu chỉ được giữ trong bộ nhớ phiên hiện tại và không được lưu lại.
      </Typography.Paragraph>
      <Form form={form} layout="vertical">
        <Form.Item
          name="password"
          label="Mật khẩu chính"
          rules={[
            { required: true, message: 'Nhập mật khẩu chính.' },
            ...(!isConfigured
              ? [{ min: 8, message: 'Mật khẩu cần ít nhất 8 ký tự.' }]
              : []),
          ]}
        >
          <Input.Password
            prefix={<LockOutlined />}
            autoComplete={isConfigured ? 'current-password' : 'new-password'}
            placeholder="Dùng để dẫn xuất khóa AES-256"
          />
        </Form.Item>
        {!isConfigured && (
          <Form.Item
            name="confirmation"
            label="Xác nhận mật khẩu"
            dependencies={['password']}
            rules={[
              { required: true, message: 'Nhập lại mật khẩu chính.' },
              ({ getFieldValue }) => ({
                validator(_, value: string | undefined) {
                  if (!value || getFieldValue('password') === value) return Promise.resolve()
                  return Promise.reject(new Error('Hai mật khẩu chưa khớp.'))
                },
              }),
            ]}
          >
            <Input.Password prefix={<LockOutlined />} autoComplete="new-password" />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}
