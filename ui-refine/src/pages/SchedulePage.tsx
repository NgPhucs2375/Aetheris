import { useCallback, useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Alert,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import {
  api,
  TaskPriorityColor,
  TaskPriorityLabel,
  TaskStatusColor,
  TaskStatusLabel,
  type SchedulePreviewDto,
  type TaskDto,
} from '../api'

interface TaskFormValues {
  title: string
  description?: string
  priority: number
  estimatedMinutes: number
  dueDate?: Dayjs
}

const ACTIVE_STATUSES = [1, 2, 3, 5]

export function SchedulePage() {
  const { message } = AntApp.useApp()

  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [createOpen, setCreateOpen] = useState(false)
  const [creating, setCreating] = useState(false)
  const [taskForm] = Form.useForm<TaskFormValues>()

  const [preview, setPreview] = useState<SchedulePreviewDto | null>(null)
  const [previewOpen, setPreviewOpen] = useState(false)
  const [previewing, setPreviewing] = useState(false)
  const [applying, setApplying] = useState(false)

  const fail = useCallback(
    (reason: unknown) => message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
    [message],
  )

  const load = useCallback(() => {
    api
      .tasks()
      .then(setTasks)
      .catch(fail)
  }, [fail])

  useEffect(() => {
    api
      .tasks()
      .then(setTasks)
      .catch(fail)
  }, [fail])

  const taskById = useMemo(() => new Map(tasks.map((task) => [task.id, task])), [tasks])

  const weekStart = dayjs().startOf('day').subtract((dayjs().day() + 6) % 7, 'day')
  const weekDays = Array.from({ length: 7 }, (_, index) => weekStart.add(index, 'day'))
  const dayNames = ['Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7', 'CN']

  const scheduledByDay = useMemo(() => {
    const map = new Map<string, TaskDto[]>()
    tasks
      .filter((task) => task.scheduledStart)
      .forEach((task) => {
        const key = dayjs(task.scheduledStart).format('YYYY-MM-DD')
        const list = map.get(key) ?? []
        list.push(task)
        map.set(key, list)
      })
    map.forEach((list) =>
      list.sort(
        (left, right) =>
          dayjs(left.scheduledStart!).valueOf() - dayjs(right.scheduledStart!).valueOf(),
      ),
    )
    return map
  }, [tasks])

  const submitCreate = async () => {
    const values = await taskForm.validateFields()
    setCreating(true)
    try {
      await api.createTask({
        title: values.title.trim(),
        description: values.description?.trim() || undefined,
        priority: values.priority,
        estimatedMinutes: values.estimatedMinutes,
        dueDate: values.dueDate?.toISOString(),
      })
      message.success('Đã thêm công việc vào Backlog.')
      setCreateOpen(false)
      taskForm.resetFields()
      load()
    } catch (reason) {
      fail(reason)
    } finally {
      setCreating(false)
    }
  }

  const transition = async (id: string, action: string) => {
    try {
      await api.transitionTask(id, action)
      message.success('Đã cập nhật trạng thái công việc.')
      load()
    } catch (reason) {
      fail(reason)
    }
  }

  const runPreview = async () => {
    setPreviewing(true)
    try {
      const result = await api.previewSchedule()
      setPreview(result)
      setPreviewOpen(true)
    } catch (reason) {
      fail(reason)
    } finally {
      setPreviewing(false)
    }
  }

  const applyPreview = async () => {
    if (!preview) return
    setApplying(true)
    try {
      const count = await api.applySchedule(preview.assignments)
      message.success(`Đã xếp ${count} công việc vào lịch tuần.`)
      setPreviewOpen(false)
      setPreview(null)
      load()
    } catch (reason) {
      fail(reason)
    } finally {
      setApplying(false)
    }
  }

  const columns: TableColumnsType<TaskDto> = [
    {
      title: 'Công việc',
      dataIndex: 'title',
      render: (_: string, record) => (
        <Space direction="vertical" size={0}>
          <Typography.Text strong>{record.title}</Typography.Text>
          {record.description && (
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              {record.description}
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: 'Ưu tiên',
      dataIndex: 'priority',
      width: 110,
      render: (value: number) => (
        <Tag color={TaskPriorityColor[value]}>{TaskPriorityLabel[value]}</Tag>
      ),
    },
    {
      title: 'Thời lượng',
      dataIndex: 'estimatedMinutes',
      width: 100,
      render: (value: number) => `${value} phút`,
    },
    {
      title: 'Hạn chót',
      dataIndex: 'dueDate',
      width: 130,
      render: (value: string | null) => (value ? dayjs(value).format('DD/MM HH:mm') : '—'),
    },
    {
      title: 'Lịch',
      dataIndex: 'scheduledStart',
      width: 170,
      render: (_: string | null, record) =>
        record.scheduledStart && record.scheduledEnd
          ? `${dayjs(record.scheduledStart).format('HH:mm DD/MM')} → ${dayjs(
              record.scheduledEnd,
            ).format('HH:mm')}`
          : '—',
    },
    {
      title: 'Trạng thái',
      dataIndex: 'status',
      width: 130,
      render: (value: number) => (
        <Tag color={TaskStatusColor[value]}>{TaskStatusLabel[value]}</Tag>
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 190,
      render: (_: unknown, record) => (
        <Space size={4}>
          {record.status === 2 && (
            <Button size="small" onClick={() => transition(record.id, 'start')}>
              Bắt đầu
            </Button>
          )}
          {record.status === 3 && (
            <Button size="small" type="primary" onClick={() => transition(record.id, 'complete')}>
              Hoàn thành
            </Button>
          )}
          {ACTIVE_STATUSES.includes(record.status) && (
            <Button size="small" danger onClick={() => transition(record.id, 'cancel')}>
              Hủy
            </Button>
          )}
        </Space>
      ),
    },
  ]

  const backlogCount = tasks.filter((task) => task.status === 1 || task.status === 5).length

  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Công việc
      </Typography.Title>

      <Card
        title="Đầu việc"
        extra={
          <Space>
            <Button onClick={() => setCreateOpen(true)}>+ Tạo công việc</Button>
            <Button
              type="primary"
              loading={previewing}
              disabled={backlogCount === 0}
              onClick={() => runPreview().catch(fail)}
            >
              Xếp lịch tự động ({backlogCount})
            </Button>
          </Space>
        }
      >
        <Table
          size="small"
          rowKey="id"
          columns={columns}
          dataSource={tasks}
          pagination={{ pageSize: 8, hideOnSinglePage: true }}
          locale={{ emptyText: 'Chưa có công việc. Tạo task đầu tiên để bắt đầu.' }}
        />
      </Card>

      <Card title="Lịch tuần này">
        <Row gutter={8}>
          {weekDays.map((day, index) => {
            const key = day.format('YYYY-MM-DD')
            const items = scheduledByDay.get(key) ?? []
            const isToday = day.isSame(dayjs(), 'day')
            return (
              <Col span={3} key={key} style={{ minWidth: 120 }}>
                <Card
                  size="small"
                  title={`${dayNames[index]} ${day.format('DD/MM')}`}
                  styles={{ header: { background: isToday ? '#EEEAFF' : undefined } }}
                >
                  <Space direction="vertical" size={8} style={{ width: '100%' }}>
                    {items.length === 0 && (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        Trống
                      </Typography.Text>
                    )}
                    {items.map((task) => (
                      <div
                        key={task.id}
                        style={{
                          borderLeft: `3px solid ${
                            TaskPriorityColor[task.priority] === 'default'
                              ? '#BFBFBF'
                              : TaskPriorityColor[task.priority]
                          }`,
                          paddingLeft: 8,
                        }}
                      >
                        <Typography.Text style={{ fontSize: 12 }} strong>
                          {dayjs(task.scheduledStart).format('HH:mm')}–
                          {dayjs(task.scheduledEnd).format('HH:mm')}
                        </Typography.Text>
                        <div>
                          <Typography.Text style={{ fontSize: 13 }}>{task.title}</Typography.Text>
                        </div>
                      </div>
                    ))}
                  </Space>
                </Card>
              </Col>
            )
          })}
        </Row>
      </Card>

      <Modal
        title="Tạo công việc"
        open={createOpen}
        onCancel={() => setCreateOpen(false)}
        onOk={() => submitCreate().catch(fail)}
        confirmLoading={creating}
        okText="Thêm vào Backlog"
        cancelText="Hủy"
        destroyOnClose
      >
        <Form form={taskForm} layout="vertical" preserve={false}>
          <Form.Item
            name="title"
            label="Tiêu đề"
            rules={[{ required: true, message: 'Nhập tiêu đề.' }]}
          >
            <Input maxLength={200} placeholder="VD: Hoàn thiện chương 3 báo cáo" />
          </Form.Item>
          <Form.Item name="description" label="Mô tả">
            <Input.TextArea rows={2} maxLength={2000} />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="priority" label="Ưu tiên" initialValue={2}>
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

      <Modal
        title="Xem trước lịch tuần"
        open={previewOpen}
        onCancel={() => setPreviewOpen(false)}
        okText="Áp dụng vào lịch"
        cancelText="Đóng"
        confirmLoading={applying}
        onOk={() => applyPreview().catch(fail)}
        width={640}
      >
        {preview && (
          <Space direction="vertical" size={16} style={{ width: '100%' }}>
            {preview.unassigned.length > 0 && (
              <Alert
                type="warning"
                showIcon
                message={`${preview.unassigned.length} công việc không xếp được: ${preview.unassigned
                  .map((id) => taskById.get(id)?.title ?? id)
                  .join(', ')}`}
              />
            )}
            <Table
              size="small"
              rowKey="taskId"
              pagination={false}
              dataSource={preview.assignments}
              locale={{ emptyText: 'Không có khoảng trống phù hợp trong 7 ngày tới.' }}
              columns={[
                {
                  title: 'Công việc',
                  dataIndex: 'taskId',
                  render: (value: string) => taskById.get(value)?.title ?? value,
                },
                {
                  title: 'Thời gian',
                  dataIndex: 'startMs',
                  render: (value: number, record) =>
                    `${dayjs(value).format('dddd HH:mm')} → ${dayjs(record.endMs).format('HH:mm')}`,
                },
              ]}
            />
          </Space>
        )}
      </Modal>
    </Space>
  )
}
