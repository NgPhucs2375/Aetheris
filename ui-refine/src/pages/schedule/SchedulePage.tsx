import { useCallback, useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Col,
  Input,
  Popconfirm,
  Progress,
  Row,
  Segmented,
  Select,
  Space,
  Statistic,
  Table,
  Tag,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import {
  DeleteOutlined,
  EditOutlined,
  PlusOutlined,
  ThunderboltOutlined,
} from '@ant-design/icons'
import dayjs from 'dayjs'
import {
  api,
  TaskPriorityColor,
  TaskPriorityLabel,
  TaskStatusColor,
  TaskStatusLabel,
  type DailyTimeBlockingDto,
  type ScheduleOverviewDto,
  type SchedulePreviewDto,
  type TaskTagStatDto,
  type TaskDto,
} from '../../api'
import { PageHeader } from '../../components/PageHeader'
import { TaskFormModal } from './TaskFormModal'
import { PreviewModal } from './PreviewModal'
import { WeekBoard } from './WeekBoard'
import { MonthCalendarView } from './MonthCalendarView'
import { TaskStatsRow } from './TaskStatsRow'
import { TaskTitleCell } from './TaskTitleCell'

const ACTIVE_STATUSES = [1, 2, 3, 5]

type ViewKey = 'Bảng' | 'Tuần' | 'Tháng'

export function SchedulePage() {
  const { message } = AntApp.useApp()

  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [overview, setOverview] = useState<ScheduleOverviewDto | null>(null)
  const [dailyTime, setDailyTime] = useState<DailyTimeBlockingDto | null>(null)
  const [tagStats, setTagStats] = useState<TaskTagStatDto[]>([])
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState<number | undefined>()
  const [tagFilter, setTagFilter] = useState<string | undefined>()

  const [view, setView] = useState<ViewKey>('Bảng')

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<TaskDto | null>(null)
  const [presetDueDate, setPresetDueDate] = useState<string | null>(null)
  const [presetScheduleStart, setPresetScheduleStart] = useState<string | null>(null)

  const [preview, setPreview] = useState<SchedulePreviewDto | null>(null)
  const [previewing, setPreviewing] = useState(false)

  const fail = useCallback(
    (reason: unknown) => message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
    [message],
  )

  const load = useCallback(() => {
    const now = new Date()
    Promise.all([
      api.tasks(),
      api.scheduleOverview(),
      api.dailyTimeBlocking(now.toISOString()),
      api.taskTags(),
    ])
      .then(([taskList, scheduleSummary, timeBlocking, tags]) => {
        setTasks(taskList)
        setOverview(scheduleSummary)
        setDailyTime(timeBlocking)
        setTagStats(tags)
      })
      .catch(fail)
  }, [fail])

  useEffect(() => {
    load()
  }, [load])

  const backlogCount = tasks.filter((task) => task.status === 1 || task.status === 5).length

  const counts = useMemo(() => {
    const map = new Map<number, number>()
    tasks.forEach((task) => map.set(task.status, (map.get(task.status) ?? 0) + 1))
    return map
  }, [tasks])

  const filtered = useMemo(() => {
    const keyword = search.trim().toLowerCase()
    return tasks.filter((task) => {
      if (statusFilter !== undefined && task.status !== statusFilter) return false
      if (tagFilter && !(task.tags ?? '').split(',').map((tag) => tag.trim()).includes(tagFilter)) return false
      if (!keyword) return true
      return (
        task.title.toLowerCase().includes(keyword) ||
        (task.description ?? '').toLowerCase().includes(keyword)
      )
    })
  }, [tasks, search, statusFilter, tagFilter])

  const transition = async (id: string, action: string, successText: string) => {
    try {
      await api.transitionTask(id, action)
      message.success(successText)
      load()
    } catch (reason) {
      fail(reason)
    }
  }

  const remove = async (id: string) => {
    try {
      await api.deleteTask(id)
      message.success('Đã xóa công việc.')
      load()
    } catch (reason) {
      fail(reason)
    }
  }

  const runPreview = () => {
    setPreviewing(true)
    return api
      .previewSchedule()
      .then(setPreview)
      .catch(fail)
      .finally(() => setPreviewing(false))
  }

  const openCreate = (dueDate: string | null = null, scheduleStart: string | null = null) => {
    setEditing(null)
    setPresetDueDate(dueDate)
    setPresetScheduleStart(scheduleStart)
    setFormOpen(true)
  }

  const closeForm = () => {
    setFormOpen(false)
    setPresetDueDate(null)
    setPresetScheduleStart(null)
  }

  const columns: TableColumnsType<TaskDto> = [
    {
      title: 'Công việc',
      dataIndex: 'title',
      render: (_: string, record) => <TaskTitleCell task={record} />,
    },
    {
      title: 'Ưu tiên',
      dataIndex: 'priority',
      width: 108,
      render: (value: number) => (
        <Tag color={TaskPriorityColor[value]}>{TaskPriorityLabel[value]}</Tag>
      ),
    },
    {
      title: 'Thời lượng',
      dataIndex: 'estimatedMinutes',
      width: 96,
      render: (value: number) => `${value} phút`,
    },
    {
      title: 'Hạn chót',
      dataIndex: 'dueDate',
      width: 128,
      render: (value: string | null) => {
        if (!value) return '—'
        const overdue = dayjs(value).isBefore(dayjs())
        return (
          <Typography.Text type={overdue ? 'danger' : undefined}>
            {dayjs(value).format('DD/MM HH:mm')}
          </Typography.Text>
        )
      },
    },
    {
      title: 'Lịch',
      dataIndex: 'scheduledStart',
      width: 168,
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
      width: 122,
      render: (value: number) => (
        <Tag color={TaskStatusColor[value]}>{TaskStatusLabel[value]}</Tag>
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 200,
      render: (_: unknown, record) => (
        <Space size={4}>
          {record.status !== 4 && record.status !== 6 && (
            <Button
              type="text"
              size="small"
              icon={<EditOutlined />}
              aria-label={`Sửa công việc ${record.title}`}
              onClick={() => {
                setEditing(record)
                setPresetDueDate(null)
                setPresetScheduleStart(null)
                setFormOpen(true)
              }}
            />
          )}
          {record.status === 2 && (
            <Button size="small" onClick={() => transition(record.id, 'start', 'Đã bắt đầu công việc.')}>
              Bắt đầu
            </Button>
          )}
          {record.status === 3 && (
            <Button
              size="small"
              type="primary"
              onClick={() => transition(record.id, 'complete', 'Đã hoàn thành công việc.')}
            >
              Hoàn thành
            </Button>
          )}
          {ACTIVE_STATUSES.includes(record.status) && (
            <Button
              size="small"
              danger
              onClick={() => transition(record.id, 'cancel', 'Đã hủy công việc.')}
            >
              Hủy
            </Button>
          )}
          <Popconfirm
            title="Xóa công việc?"
            description="Công việc sẽ bị xóa khỏi hệ thống."
            okText="Xóa"
            cancelText="Hủy"
            okButtonProps={{ danger: true }}
            onConfirm={() => remove(record.id)}
          >
            <Button
              type="text"
              size="small"
              danger
              icon={<DeleteOutlined />}
              aria-label={`Xóa công việc ${record.title}`}
            />
          </Popconfirm>
        </Space>
      ),
    },
  ]

  return (
    <Space direction="vertical" size={20} style={{ width: '100%' }}>
      <PageHeader
        title="Công việc"
        subtitle="Backlog, chuyển trạng thái theo FSM và xếp lịch tự động bằng Rust solver"
        extra={
          <Space wrap>
            <Segmented
              value={view}
              onChange={(value) => setView(value as ViewKey)}
              options={[
                { label: 'Bảng', value: 'Bảng' },
                { label: 'Tuần', value: 'Tuần' },
                { label: 'Tháng', value: 'Tháng' },
              ]}
            />
            <Button type="primary" icon={<PlusOutlined />} onClick={() => openCreate()}>
              Tạo công việc
            </Button>
            <Button
              icon={<ThunderboltOutlined />}
              loading={previewing}
              disabled={backlogCount === 0}
              onClick={() => runPreview().catch(fail)}
            >
              Xếp lịch tự động ({backlogCount})
            </Button>
          </Space>
        }
      />

      <Space wrap size={8}>
        {[1, 2, 3, 5, 4].map((status) => (
          <Tag key={status} color={TaskStatusColor[status]}>
            {TaskStatusLabel[status]}: {counts.get(status) ?? 0}
          </Tag>
        ))}
      </Space>

      {dailyTime && overview && (
        <Card title="Năng lực & tải công việc hôm nay">
          <Row gutter={[16, 16]}>
            <Col xs={12} sm={8} md={6}>
              <Statistic title="Đã xếp lịch" value={`${dailyTime.scheduledMinutes} phút`} />
            </Col>
            <Col xs={12} sm={8} md={6}>
              <Statistic title="Thời gian trống" value={`${dailyTime.freeMinutes} phút`} />
            </Col>
            <Col xs={12} sm={8} md={6}>
              <Statistic title="Đến hạn hôm nay" value={overview.dueTodayCount} />
            </Col>
            <Col xs={12} sm={8} md={6}>
              <Statistic title="Ước tính còn lại" value={`${overview.totalEstimatedMinutesRemaining} phút`} />
            </Col>
          </Row>
          <Progress
            style={{ marginTop: 16 }}
            percent={Math.round(dailyTime.utilizationPercent)}
            status={dailyTime.utilizationPercent >= 90 ? 'exception' : 'active'}
            format={(percent) => `Tải lịch ${percent}% · ${dailyTime.completedMinutes} phút hoàn thành`}
          />
        </Card>
      )}

      <TaskStatsRow tasks={tasks} />

      {view === 'Bảng' && (
        <Card
          title="Đầu việc"
          extra={
            <Space>
              <Input.Search
                allowClear
                placeholder="Tìm công việc"
                style={{ width: 220 }}
                value={search}
                onChange={(event) => setSearch(event.target.value)}
              />
              <Select
                allowClear
                placeholder="Trạng thái"
                style={{ width: 140 }}
                value={statusFilter}
                onChange={setStatusFilter}
                options={Object.entries(TaskStatusLabel).map(([value, label]) => ({
                  value: Number(value),
                  label,
                }))}
              />
              <Select
                allowClear
                placeholder="Nhãn"
                style={{ width: 140 }}
                value={tagFilter}
                onChange={setTagFilter}
                options={tagStats.map((tag) => ({
                  value: tag.tag,
                  label: `${tag.tag} (${tag.activeCount}/${tag.taskCount})`,
                }))}
              />
            </Space>
          }
        >
          <Table
            size="small"
            rowKey="id"
            columns={columns}
            dataSource={filtered}
            scroll={{ x: 900 }}
            pagination={{ pageSize: 8, hideOnSinglePage: true }}
            locale={{
              emptyText:
                'Chưa có công việc. Tạo task với thời lượng và độ ưu tiên, rồi chạy "Xếp lịch tự động".',
            }}
          />
        </Card>
      )}

      {view === 'Tuần' && (
        <Card title="Lịch tuần này">
          <WeekBoard tasks={tasks} onReload={load} onPickSlot={(iso) => openCreate(null, iso)} />
        </Card>
      )}

      {view === 'Tháng' && (
        <Card title="Lịch tháng">
          <MonthCalendarView tasks={tasks} onPickDate={openCreate} />
        </Card>
      )}

      <TaskFormModal
        open={formOpen}
        editing={editing}
        tasks={tasks}
        presetDueDate={presetDueDate}
        presetScheduleStart={presetScheduleStart}
        onClose={closeForm}
        onSaved={load}
      />
      <PreviewModal
        preview={preview}
        tasks={tasks}
        onClose={() => setPreview(null)}
        onApplied={load}
      />
    </Space>
  )
}
