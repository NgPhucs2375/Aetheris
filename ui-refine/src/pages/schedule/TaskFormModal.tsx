import { useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
} from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { api, TaskPriorityLabel, type TaskDto, type VaultDocumentDto } from '../../api'

interface TaskFormModalProps {
  open: boolean
  editing: TaskDto | null
  tasks: TaskDto[]
  presetDueDate?: string | null
  presetScheduleStart?: string | null
  onClose: () => void
  onSaved: () => void
}

interface TaskFormValues {
  title: string
  description?: string
  priority: number
  estimatedMinutes: number
  dueDate?: Dayjs
  tags?: string
  parentId?: string
  documentId?: string
  remindMinutesBefore?: number | null
  scheduledStart?: Dayjs
  scheduledEnd?: Dayjs
}

export function TaskFormModal({
  open,
  editing,
  tasks,
  presetDueDate,
  presetScheduleStart,
  onClose,
  onSaved,
}: TaskFormModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<TaskFormValues>()
  const [docs, setDocs] = useState<VaultDocumentDto[]>([])

  useEffect(() => {
    if (!open) return
    api
      .vault()
      .then(setDocs)
      .catch(() => setDocs([]))
  }, [open])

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
        tags: editing.tags ?? undefined,
        parentId: editing.parentId ?? undefined,
        documentId: editing.documentId ?? undefined,
        remindMinutesBefore: editing.remindMinutesBefore ?? undefined,
        scheduledStart: editing.scheduledStart ? dayjs(editing.scheduledStart) : undefined,
        scheduledEnd: editing.scheduledEnd ? dayjs(editing.scheduledEnd) : undefined,
      })
    } else {
      form.setFieldsValue({
        priority: 2,
        estimatedMinutes: 30,
        dueDate: presetDueDate ? dayjs(presetDueDate).hour(9).minute(0) : undefined,
        scheduledStart: presetScheduleStart ? dayjs(presetScheduleStart) : undefined,
      })
    }
  }, [open, editing, form, presetDueDate, presetScheduleStart])

  const excludedParentIds = useMemo(() => {
    if (!editing) return new Set<string>()
    const ids = new Set<string>()
    const stack = [editing.id]
    while (stack.length > 0) {
      const current = stack.pop()!
      tasks.forEach((task) => {
        if (task.parentId === current && !ids.has(task.id)) {
          ids.add(task.id)
          stack.push(task.id)
        }
      })
    }
    return ids
  }, [editing, tasks])

  const parentOptions = useMemo(
    () =>
      tasks
        .filter((task) => task.id !== editing?.id && !excludedParentIds.has(task.id))
        .map((task) => ({ value: task.id, label: task.title })),
    [tasks, editing, excludedParentIds],
  )

  const documentOptions = useMemo(() => {
    const options = docs.map((doc) => ({ value: doc.id, label: doc.title }))
    if (
      editing?.documentId &&
      !docs.some((doc) => doc.id === editing.documentId)
    ) {
      options.unshift({
        value: editing.documentId,
        label: editing.documentTitle ?? editing.documentId,
      })
    }
    return options
  }, [docs, editing])

  const onPickStart = (value: Dayjs | null) => {
    if (!value) return
    const end = form.getFieldValue('scheduledEnd') as Dayjs | undefined
    if (!end) {
      const minutes = (form.getFieldValue('estimatedMinutes') as number | undefined) ?? 30
      form.setFieldsValue({ scheduledEnd: value.add(minutes, 'minute') })
    }
  }

  const submit = async () => {
    const values = await form.validateFields()
    const payload = {
      title: values.title.trim(),
      description: values.description?.trim() || undefined,
      priority: values.priority,
      estimatedMinutes: values.estimatedMinutes,
      dueDate: values.dueDate?.toISOString(),
      tags: values.tags?.trim() || undefined,
      parentId: values.parentId || undefined,
      documentId: values.documentId || undefined,
      remindMinutesBefore: values.remindMinutesBefore ?? undefined,
      scheduledStart: values.scheduledStart?.toISOString(),
      scheduledEnd: values.scheduledEnd?.toISOString(),
    }
    try {
      if (editing) {
        await api.updateTask({ ...payload, id: editing.id })
        message.success('Đã cập nhật công việc.')
      } else {
        await api.createTask(payload)
        message.success(
          values.scheduledStart
            ? 'Đã thêm công việc và xếp vào lịch.'
            : 'Đã thêm công việc vào Backlog.',
        )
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
      okText={editing ? 'Lưu' : 'Thêm công việc'}
      cancelText="Hủy"
      forceRender
      width={640}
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
        <Form.Item
          label="Xếp lịch (bắt đầu — kết thúc)"
          tooltip="Điền để xếp công việc thẳng vào lịch Tuần/Tháng; bỏ trống để giữ ở Backlog"
          style={{ marginBottom: 0 }}
        >
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="scheduledStart" noStyle>
                <DatePicker
                  showTime
                  style={{ width: '100%' }}
                  format="DD/MM/YYYY HH:mm"
                  placeholder="Bắt đầu"
                  onChange={onPickStart}
                />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item
                name="scheduledEnd"
                noStyle
                dependencies={['scheduledStart']}
                rules={[
                  ({ getFieldValue }) => ({
                    validator(_, value) {
                      if (getFieldValue('scheduledStart') && !value) {
                        return Promise.reject(new Error('Chọn giờ kết thúc.'))
                      }
                      if (value && getFieldValue('scheduledStart') && value.isBefore(getFieldValue('scheduledStart'))) {
                        return Promise.reject(new Error('Giờ kết thúc phải sau giờ bắt đầu.'))
                      }
                      return Promise.resolve()
                    },
                  }),
                ]}
              >
                <DatePicker
                  showTime
                  style={{ width: '100%' }}
                  format="DD/MM/YYYY HH:mm"
                  placeholder="Kết thúc"
                />
              </Form.Item>
            </Col>
          </Row>
        </Form.Item>
        <Row gutter={12}>
          <Col span={16}>
            <Form.Item name="tags" label="Nhãn">
              <Input placeholder="học, ôn thi" />
            </Form.Item>
          </Col>
          <Col span={8}>
            <Form.Item
              name="remindMinutesBefore"
              label="Nhắc trước"
              tooltip="Nhắc nhở trước giờ bắt đầu"
            >
              <InputNumber style={{ width: '100%' }} min={1} max={10080} placeholder="Phút" />
            </Form.Item>
          </Col>
        </Row>
        <Row gutter={12}>
          <Col span={12}>
            <Form.Item name="parentId" label="Công việc cha">
              <Select
                allowClear
                showSearch
                optionFilterProp="label"
                placeholder="Không có"
                options={parentOptions}
              />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item name="documentId" label="Tài liệu đính kèm">
              <Select
                allowClear
                showSearch
                optionFilterProp="label"
                placeholder="Chọn tài liệu từ kho"
                options={documentOptions}
              />
            </Form.Item>
          </Col>
        </Row>
      </Form>
    </Modal>
  )
}
