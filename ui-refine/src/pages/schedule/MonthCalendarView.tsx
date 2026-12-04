import { Calendar, ConfigProvider, Typography } from 'antd'
import viVN from 'antd/locale/vi_VN'
import dayjs, { type Dayjs } from 'dayjs'
import { TaskPriorityColor, type TaskDto } from '../../api'

interface MonthCalendarViewProps {
  tasks: TaskDto[]
  onPickDate: (date: string) => void
}

const DOT_COLORS: Record<string, string> = {
  default: '#8c8c8c',
  blue: '#1677ff',
  orange: '#fa8c16',
  red: '#f5222d',
}

export function MonthCalendarView({ tasks, onPickDate }: MonthCalendarViewProps) {
  const byDate = new Map<string, TaskDto[]>()
  tasks.forEach((task) => {
    const keys = new Set<string>()
    if (task.scheduledStart) keys.add(dayjs(task.scheduledStart).format('YYYY-MM-DD'))
    if (task.dueDate) keys.add(dayjs(task.dueDate).format('YYYY-MM-DD'))
    keys.forEach((key) => {
      const list = byDate.get(key) ?? []
      list.push(task)
      byDate.set(key, list)
    })
  })
  byDate.forEach((list) =>
    list.sort(
      (left, right) =>
        (left.scheduledStart ? dayjs(left.scheduledStart).valueOf() : 0) -
        (right.scheduledStart ? dayjs(right.scheduledStart).valueOf() : 0),
    ),
  )

  const cellRender = (current: Dayjs) => {
    const items = byDate.get(current.format('YYYY-MM-DD')) ?? []
    if (items.length === 0) return null
    const shown = items.slice(0, 2)
    const extra = items.length - shown.length
    return (
      <div style={{ marginTop: 2, display: 'flex', flexDirection: 'column', gap: 2 }}>
        {shown.map((task) => (
          <div
            key={task.id}
            style={{
              display: 'flex',
              alignItems: 'center',
              gap: 4,
              overflow: 'hidden',
              whiteSpace: 'nowrap',
              background: '#EFF6FF',
              borderRadius: 4,
              padding: '1px 5px',
            }}
            title={`${task.title}${task.scheduledStart ? ` — ${dayjs(task.scheduledStart).format('HH:mm')}` : ''}`}
          >
            <span
              style={{
                width: 6,
                height: 6,
                borderRadius: '50%',
                flexShrink: 0,
                background: DOT_COLORS[TaskPriorityColor[task.priority]] ?? '#8c8c8c',
              }}
            />
            {task.scheduledStart && (
              <span style={{ fontSize: 10, color: '#1D4ED8', fontWeight: 600, flexShrink: 0 }}>
                {dayjs(task.scheduledStart).format('HH:mm')}
              </span>
            )}
            <Typography.Text style={{ fontSize: 11 }} ellipsis>
              {task.title}
            </Typography.Text>
          </div>
        ))}
        {extra > 0 && (
          <Typography.Text type="secondary" style={{ fontSize: 11 }}>
            +{extra} công việc
          </Typography.Text>
        )}
      </div>
    )
  }

  return (
    <ConfigProvider locale={viVN}>
      <Calendar cellRender={cellRender} onSelect={(date) => onPickDate(date.format('YYYY-MM-DD'))} />
    </ConfigProvider>
  )
}
