import { useState } from 'react'
import { Alert, App as AntApp, Form, Input, Modal } from 'antd'
import { KeyOutlined } from '@ant-design/icons'
import { api } from '../../api'

interface ChangePasswordModalProps {
  open: boolean
  onClose: () => void
  onChanged: (newPassword: string) => void
}

interface ChangePasswordFormValues {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

export function ChangePasswordModal({ open, onClose, onChanged }: ChangePasswordModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<ChangePasswordFormValues>()
  const [submitting, setSubmitting] = useState(false)

  const handleSubmit = async (values: ChangePasswordFormValues) => {
    setSubmitting(true)
    try {
      const reencryptedCount = await api.changeVaultPassword(
        values.currentPassword,
        values.newPassword,
      )
      message.success(
        reencryptedCount > 0
          ? `Đã đổi mật khẩu chính và mã hóa lại ${reencryptedCount} tài liệu.`
          : 'Đã đổi mật khẩu chính của Kho tài liệu.',
      )
      form.resetFields()
      onChanged(values.newPassword)
      onClose()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không đổi được mật khẩu chính.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <Modal
      open={open}
      title={
        <span>
          <KeyOutlined style={{ marginRight: 8 }} />
          Đổi mật khẩu chính Kho tài liệu
        </span>
      }
      okText="Xác nhận đổi"
      cancelText="Hủy"
      confirmLoading={submitting}
      destroyOnClose
      onCancel={() => {
        form.resetFields()
        onClose()
      }}
      onOk={() => form.submit()}
    >
      <Alert
        type="warning"
        showIcon
        style={{ marginBottom: 16 }}
        message="Lưu ý quan trọng"
        description="Toàn bộ tài liệu trong Kho sẽ được giải mã và mã hóa lại bằng mật khẩu mới. Không có chức năng khôi phục nếu bạn quên mật khẩu chính."
      />
      <Form form={form} layout="vertical" onFinish={handleSubmit}>
        <Form.Item
          name="currentPassword"
          label="Mật khẩu hiện tại"
          rules={[{ required: true, message: 'Vui lòng nhập mật khẩu hiện tại.' }]}
        >
          <Input.Password autoComplete="current-password" placeholder="Nhập mật khẩu đang dùng" />
        </Form.Item>
        <Form.Item
          name="newPassword"
          label="Mật khẩu mới"
          rules={[
            { required: true, message: 'Vui lòng nhập mật khẩu mới.' },
            { min: 8, message: 'Mật khẩu mới phải có ít nhất 8 ký tự.' },
          ]}
        >
          <Input.Password autoComplete="new-password" placeholder="Tối thiểu 8 ký tự" />
        </Form.Item>
        <Form.Item
          name="confirmPassword"
          label="Xác nhận mật khẩu mới"
          dependencies={['newPassword']}
          rules={[
            { required: true, message: 'Vui lòng nhập lại mật khẩu mới.' },
            ({ getFieldValue }) => ({
              validator(_, value) {
                if (!value || getFieldValue('newPassword') === value) {
                  return Promise.resolve()
                }
                return Promise.reject(new Error('Mật khẩu xác nhận không khớp.'))
              },
            }),
          ]}
        >
          <Input.Password autoComplete="new-password" placeholder="Nhập lại mật khẩu mới" />
        </Form.Item>
      </Form>
    </Modal>
  )
}
