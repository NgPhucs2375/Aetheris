import { useEffect } from 'react'
import { App as AntApp, Form, Input, Modal, Typography } from 'antd'
import { api, fileToBase64, formatBytes } from '../../api'

interface ImportModalProps {
  open: boolean
  file: File | null
  defaultTitle: string
  onClose: () => void
  onImported: () => void
}

interface ImportFormValues {
  title: string
  tags?: string
  password: string
}

export function ImportModal({ open, file, defaultTitle, onClose, onImported }: ImportModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<ImportFormValues>()

  useEffect(() => {
    if (!open) return
    form.resetFields()
    form.setFieldsValue({ title: defaultTitle })
  }, [open, defaultTitle, form])

  const submit = async () => {
    if (!file) return
    const values = await form.validateFields()
    try {
      const contentBase64 = await fileToBase64(file)
      await api.importVault({
        fileName: file.name,
        contentBase64,
        password: values.password,
        title: values.title.trim(),
        tags: values.tags?.trim() || undefined,
      })
      message.success('Đã nén Zstd + mã hóa AES-256-GCM và lưu vào vault.')
      onClose()
      onImported()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không nhập được tài liệu.')
    }
  }

  return (
    <Modal
      title="Mã hóa và nhập tài liệu"
      open={open}
      onCancel={onClose}
      onOk={() => submit()}
      okText="Mã hóa & lưu"
      cancelText="Hủy"
      forceRender
    >
      <Typography.Paragraph type="secondary">
        {file ? `${file.name} (${formatBytes(file.size)})` : 'Chưa chọn file'}
      </Typography.Paragraph>
      <Form form={form} layout="vertical">
        <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, message: 'Nhập tiêu đề.' }]}>
          <Input maxLength={200} />
        </Form.Item>
        <Form.Item name="tags" label="Tags (cách nhau bởi dấu phẩy)">
          <Input placeholder="hop-dong, hoc-tap" maxLength={500} />
        </Form.Item>
        <Form.Item
          name="password"
          label="Mật khẩu chính"
          rules={[
            { required: true, message: 'Nhập mật khẩu chính.' },
            { min: 8, message: 'Tối thiểu 8 ký tự.' },
          ]}
          extra="Mật khẩu chỉ dùng để dẫn xuất khóa Argon2id, không được lưu lại."
        >
          <Input.Password placeholder="Dùng để dẫn xuất khóa AES-256" />
        </Form.Item>
      </Form>
    </Modal>
  )
}
