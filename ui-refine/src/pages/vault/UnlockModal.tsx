import { useEffect, useState } from 'react'
import { App as AntApp, Form, Input, Modal, Typography } from 'antd'
import { LockOutlined } from '@ant-design/icons'
import { api } from '../../api'

interface UnlockModalProps {
  open: boolean
  onClose: () => void
  onUnlocked: (password: string) => void
}

export function UnlockModal({ open, onClose, onUnlocked }: UnlockModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<{ password: string }>()
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    if (open) form.resetFields()
  }, [open, form])

  const submit = async () => {
    const values = await form.validateFields()
    setLoading(true)
    try {
      const result = await api.unlockVault(values.password)
      if (result.setup) {
        message.info('Mật khẩu chính đã được thiết lập cho kho.')
      }
      if (result.ok) {
        onUnlocked(values.password)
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
    <Modal
      title="Mở khóa kho"
      open={open}
      onCancel={onClose}
      onOk={() => submit()}
      okText="Mở khóa"
      cancelText="Hủy"
      confirmLoading={loading}
      width={420}
    >
      <Typography.Paragraph type="secondary">
        Hành động này cần mật khẩu chính. Mật khẩu chỉ được giữ trong bộ nhớ phiên hiện tại và
        không được lưu lại.
      </Typography.Paragraph>
      <Form form={form} layout="vertical">
        <Form.Item
          name="password"
          label="Mật khẩu chính"
          rules={[{ required: true, message: 'Nhập mật khẩu chính.' }]}
        >
          <Input.Password prefix={<LockOutlined />} placeholder="Dùng để dẫn xuất khóa AES-256" />
        </Form.Item>
      </Form>
    </Modal>
  )
}
