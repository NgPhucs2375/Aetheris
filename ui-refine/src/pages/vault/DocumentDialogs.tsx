import { useEffect, useState } from 'react'
import { App as AntApp, Form, Input, Modal, Spin, Typography } from 'antd'
import { api, downloadBase64, type VaultDocumentDto } from '../../api'

interface ExportDialogProps {
  target: VaultDocumentDto | null
  sessionPassword: string | null
  onClose: () => void
}

export function ExportDialog({ target, sessionPassword, onClose }: ExportDialogProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<{ password: string }>()
  const [exporting, setExporting] = useState(false)

  useEffect(() => {
    if (!target) return
    form.resetFields()
    setExporting(false)
  }, [target, form])

  useEffect(() => {
    if (!target || !sessionPassword) return
    let cancelled = false
    setExporting(true)
    api
      .exportVault(target.id, sessionPassword)
      .then((result) => {
        if (cancelled) return
        downloadBase64(result.contentBase64, result.fileName)
        message.success('Đã giải mã và tải tài liệu về máy.')
        onClose()
      })
      .catch((reason) => {
        if (cancelled) return
        message.error(reason instanceof Error ? reason.message : 'Không giải mã được tài liệu.')
        onClose()
      })
    return () => {
      cancelled = true
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [target, sessionPassword])

  const submit = async () => {
    if (!target) return
    const values = await form.validateFields()
    setExporting(true)
    try {
      const result = await api.exportVault(target.id, values.password)
      downloadBase64(result.contentBase64, result.fileName)
      message.success('Đã giải mã và tải tài liệu về máy.')
      onClose()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không giải mã được tài liệu.')
    } finally {
      setExporting(false)
    }
  }

  return (
    <Modal
      title={`Giải mã "${target?.title ?? ''}"`}
      open={target !== null}
      onCancel={onClose}
      onOk={() => submit()}
      okText="Giải mã & tải xuống"
      cancelText="Hủy"
      confirmLoading={exporting}
      footer={sessionPassword ? null : undefined}
      forceRender
    >
      {sessionPassword ? (
        <div style={{ textAlign: 'center', padding: 24 }}>
          <Spin size="large" />
          <Typography.Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
            Đang giải mã bằng mật khẩu phiên và tải xuống…
          </Typography.Paragraph>
        </div>
      ) : (
        <>
          <Typography.Paragraph type="secondary">
            File được giải mã trong bộ nhớ, đối chiếu checksum SHA-256, rồi tải xuống — không ghi
            file tạm dạng rõ.
          </Typography.Paragraph>
          <Form form={form} layout="vertical">
            <Form.Item
              name="password"
              label="Mật khẩu chính"
              rules={[{ required: true, message: 'Nhập mật khẩu chính.' }]}
            >
              <Input.Password />
            </Form.Item>
          </Form>
        </>
      )}
    </Modal>
  )
}

interface EditDocumentDialogProps {
  target: VaultDocumentDto | null
  onClose: () => void
  onSaved: () => void
}

export function EditDocumentDialog({ target, onClose, onSaved }: EditDocumentDialogProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<{ title: string; tags?: string; folder?: string }>()

  useEffect(() => {
    if (!target) return
    form.resetFields()
    form.setFieldsValue({
      title: target.title,
      tags: target.tags ?? undefined,
      folder: target.folder ?? undefined,
    })
  }, [target, form])

  const submit = async () => {
    if (!target) return
    const values = await form.validateFields()
    try {
      await api.updateVault(
        target.id,
        values.title.trim(),
        values.tags?.trim() || undefined,
        values.folder?.trim() || undefined,
      )
      message.success('Đã cập nhật thông tin tài liệu.')
      onClose()
      onSaved()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không cập nhật được tài liệu.')
    }
  }

  return (
    <Modal
      title="Sửa thông tin tài liệu"
      open={target !== null}
      onCancel={onClose}
      onOk={() => submit()}
      okText="Lưu"
      cancelText="Hủy"
      forceRender
    >
      <Form form={form} layout="vertical">
        <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, message: 'Nhập tiêu đề.' }]}>
          <Input maxLength={200} />
        </Form.Item>
        <Form.Item name="folder" label="Thư mục">
          <Input placeholder="VD: Học tập" maxLength={200} />
        </Form.Item>
        <Form.Item name="tags" label="Tags (cách nhau bởi dấu phẩy)">
          <Input maxLength={500} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
