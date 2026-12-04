import { useEffect } from 'react'
import { App as AntApp, Col, DatePicker, Form, Input, InputNumber, Modal, Row, Select } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { api, TaskPriorityLabel, type TaskDto } from '../../api'

interface TaskFormModalProps {
  open: boolean
  editing: TaskDto | null
  onClose: () => void
  onSaved: () => void
}

interface TaskFormValues {
  title: string
  description?: string
  priority: number
  estimatedMinutes: number
  dueDate?: Dayjs
}

export function TaskFormModal({ open, editing, onClose, onSaved }: TaskFormModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<TaskFormValues>()

  useEffect(() => {
    if (!open) return
    form.resetFields()
    if (editing) {
      form.setFieldsValue({
        title: editing.title,
        description: editing.description ?? undefined,
        priority: editing.priority,
        estimatedMinutes: editing.estimatedMinutes,
        dueDate: editing.dueDate ? dayjs(editing.dueDate) : undefined,
      })
    } else {
      form.setFieldsValue({ priority: 2, estimatedMinutes: 30 })
    }
  }, [open, editing, form])

  const submit = async () => {
    const values = await form.validateFields()
    const payload = {
      title: values.title.trim(),
      description: values.description?.trim() || undefined,
      priority: values.priority,
      estimatedMinutes: values.estimatedMinutes,
      dueDate: values.dueDate?.toISOString(),
    }
    try {
      if (editing) {
        await api.updateTask({ ...payload, id: editing.id })
        message.success('Đã cập nhật công việc.')
      } else {
        await api.createTask(payload)
        message.success('Đã thêm công việc vào Backlog.')
      }
      onClose()
      onSaved()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')
    }
  }

  return (
    <Modal
      title={editing ? 'Sửa công việc' : 'Tạo công việc'}
      open={open}
      onCancel={onClose}
      onOk={() => submit()}
      okText={editing ? 'Lưu' : 'Thêm vào Backlog'}
      cancelText="Hủy"
      forceRender
    >
      <Form form={form} layout="vertical">
        <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, message: 'Nhập tiêu đề.' }]}>
          <Input maxLength={200} placeholder="VD: Hoàn thiện chương 3 báo cáo" />
        </Form.Item>
        <Form.Item name="description" label="Mô tả">
          <Input.TextArea rows={2} maxLength={2000} />
        </Form.Item>
        <Row gutter={12}>
          <Col span={12}>
            <Form.Item name="priority" label="Ưu tiên" rules={[{ required: true }]}>
              <Select
                options={Object.entries(TaskPriorityLabel).map(([value, label]) => ({
                  value: Number(value),
                  label,
                }))}
              />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name="estimatedMinutes"
              label="Thời lượng (phút)"
              rules={[{ required: true, message: 'Nhập thời lượng.' }]}
            >
              <InputNumber style={{ width: '100%' }} min={5} max={1440} step={15} />
            </Form.Item>
          </Col>
        </Row>
        <Form.Item name="dueDate" label="Hạn chót">
          <DatePicker showTime style={{ width: '100%' }} format="DD/MM/YYYY HH:mm" />
        </Form.Item>
      </Form>
    </Modal>
  )
}
