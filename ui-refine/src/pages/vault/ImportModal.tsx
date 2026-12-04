import { useEffect, useState } from 'react'
import { App as AntApp, Form, Input, Modal, Typography, Upload } from 'antd'
import type { UploadFile } from 'antd'
import { InboxOutlined } from '@ant-design/icons'
import { api, extractTextFromFile, fileToBase64, guessContentType } from '../../api'

interface ImportModalProps {
  open: boolean
  onClose: () => void
  onImported: () => void
}

interface ImportFormValues {
  password: string
  folder?: string
  tags?: string
}

export function ImportModal({ open, onClose, onImported }: ImportModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<ImportFormValues>()
  const [fileList, setFileList] = useState<UploadFile[]>([])
  const [progress, setProgress] = useState('')
  const [importing, setImporting] = useState(false)

  useEffect(() => {
    if (!open) return
    form.resetFields()
    setFileList([])
    setProgress('')
  }, [open, form])

  const submit = async () => {
    const files = fileList.flatMap((item) => (item.originFileObj ? [item.originFileObj] : []))
    if (files.length === 0) {
      message.warning('Chọn ít nhất một file để nhập.')
      return
    }
    const values = await form.validateFields()
    setImporting(true)
    let success = 0
    const failures: string[] = []
    for (let index = 0; index < files.length; index++) {
      const file = files[index]
      setProgress(`Đang nhập ${index + 1}/${files.length}…`)
      try {
        const contentBase64 = await fileToBase64(file)
        const extractedText = await extractTextFromFile(file)
        await api.importVault({
          fileName: file.name,
          contentBase64,
          password: values.password,
          title: file.name.replace(/\.[^.]+$/, ''),
          tags: values.tags?.trim() || undefined,
          folder: values.folder?.trim() || undefined,
          contentType: guessContentType(file.name),
          extractedText,
        })
        success++
      } catch (reason) {
        failures.push(
          `${file.name}: ${reason instanceof Error ? reason.message : 'lỗi không xác định'}`,
        )
      }
    }
    setImporting(false)
    setProgress('')
    if (success > 0) {
      message.success(`Đã nhập ${success} tài liệu.`)
      if (failures.length > 0) {
        message.error(
          `Không nhập được ${failures.length} tài liệu: ${failures
            .slice(0, 3)
            .join('; ')}${failures.length > 3 ? '…' : ''}`,
        )
      }
      onClose()
      onImported()
    } else {
      message.error(
        `Không nhập được tài liệu nào: ${failures.slice(0, 3).join('; ')}${
          failures.length > 3 ? '…' : ''
        }`,
      )
    }
  }

  return (
    <Modal
      title="Mã hóa và nhập tài liệu (nhiều file)"
      open={open}
      onCancel={onClose}
      onOk={() => submit()}
      okText="Nhập"
      cancelText="Hủy"
      confirmLoading={importing}
      width={640}
      forceRender
    >
      <Upload.Dragger
        multiple
        fileList={fileList}
        beforeUpload={(file) => {
          setFileList((current) => [
            ...current,
            { uid: file.uid, name: file.name, size: file.size, status: 'done' as const, originFileObj: file },
          ])
          return false
        }}
        onRemove={(file) => {
          setFileList((current) => current.filter((item) => item.uid !== file.uid))
        }}
      >
        <p style={{ fontSize: 40, margin: 0, color: '#6C5CE7' }}>
          <InboxOutlined />
        </p>
        <p style={{ margin: '8px 0 2px' }}>Kéo thả nhiều file vào đây hoặc bấm để chọn</p>
        <p style={{ margin: 0, color: '#8C8C8C', fontSize: 12 }}>
          File gốc không được lưu dạng rõ — chỉ file .vault đã mã hóa.
        </p>
      </Upload.Dragger>
      <Form form={form} layout="vertical" style={{ marginTop: 16 }}>
        <Form.Item
          name="password"
          label="Mật khẩu chính (áp dụng cho tất cả file)"
          rules={[
            { required: true, message: 'Nhập mật khẩu chính.' },
            { min: 8, message: 'Tối thiểu 8 ký tự.' },
          ]}
          extra="Mật khẩu chỉ dùng để dẫn xuất khóa Argon2id, không được lưu lại."
        >
          <Input.Password placeholder="Dùng để dẫn xuất khóa AES-256" />
        </Form.Item>
        <Form.Item name="folder" label="Thư mục (áp dụng cho tất cả file)">
          <Input placeholder="VD: Học tập" maxLength={200} />
        </Form.Item>
        <Form.Item name="tags" label="Tags (cách nhau bởi dấu phẩy, áp dụng cho tất cả file)">
          <Input placeholder="hop-dong, hoc-tap" maxLength={500} />
        </Form.Item>
      </Form>
      {progress && (
        <Typography.Text type="secondary" style={{ display: 'block', textAlign: 'right' }}>
          {progress}
        </Typography.Text>
      )}
    </Modal>
  )
}
