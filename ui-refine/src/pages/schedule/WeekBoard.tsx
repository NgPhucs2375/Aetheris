import { useState } from 'react'
import { App as AntApp, Typography } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { api, TaskPriorityLabel, type TaskDto } from '../../api'

interface WeekBoardProps {
  tasks: TaskDto[]
  onReload: () => void
  onPickSlot: (startIso: string) => void
}

const dayNames = ['Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7', 'Chủ nhật']
const HOURS = Array.from({ length: 17 }, (_, index) => index + 6)

const PRIORITY_HEX: Record<number, string> = {
  1: '#8c8c8c',
  2: '#1677ff',
  3: '#fa8c16',
  4: '#f5222d',
}

export function WeekBoard({ tasks, onReload, onPickSlot }: WeekBoardProps) {
  const { message } = AntApp.useApp()
  const [dragOverKey, setDragOverKey] = useState<string | null>(null)

  const weekStart = dayjs().startOf('day').subtract((dayjs().day() + 6) % 7, 'day')
  const weekDays = Array.from({ length: 7 }, (_, index) => weekStart.add(index, 'day'))

  const byCell = new Map<string, Map<number, TaskDto[]>>()
  weekDays.forEach((day) => byCell.set(day.format('YYYY-MM-DD'), new Map()))
  tasks
    .filter((task) => task.scheduledStart)
    .forEach((task) => {
      const start = dayjs(task.scheduledStart)
      const dayMap = byCell.get(start.format('YYYY-MM-DD'))
      if (!dayMap) return
      const hour = start.hour()
      const list = dayMap.get(hour) ?? []
      list.push(task)
      dayMap.set(hour, list)
    })
  byCell.forEach((dayMap) =>
    dayMap.forEach((list) =>
      list.sort(
        (left, right) => dayjs(left.scheduledStart!).valueOf() - dayjs(right.scheduledStart!).valueOf(),
      ),
    ),
  )

  const backlog = tasks.filter(
    (task) => !task.scheduledStart && task.status !== 4 && task.status !== 6,
  )

  const handleDragStart = (event: React.DragEvent, taskId: string) => {
    event.dataTransfer.setData('text/plain', taskId)
    event.dataTransfer.effectAllowed = 'move'
  }

  const moveTask = async (id: string, newStart: Dayjs) => {
    const task = tasks.find((item) => item.id === id)
    if (!task) return
    let duration = 0
    if (task.scheduledStart && task.scheduledEnd) {
      duration = dayjs(task.scheduledEnd).diff(dayjs(task.scheduledStart), 'minute')
    }
    if (duration <= 0) duration = task.estimatedMinutes || 30
    const newEnd = newStart.add(duration, 'minute')
    try {
      await api.updateTask({
        id: task.id,
        title: task.title,
        description: task.description ?? undefined,
        priority: task.priority,
        estimatedMinutes: task.estimatedMinutes,
        dueDate: task.dueDate ?? undefined,
        tags: task.tags ?? undefined,
        parentId: task.parentId ?? undefined,
        documentId: task.documentId ?? undefined,
        remindMinutesBefore: task.remindMinutesBefore ?? undefined,
        scheduledStart: newStart.toISOString(),
        scheduledEnd: newEnd.toISOString(),
      })
      message.success(`Đã dời lịch "${task.title}".`)
      onReload()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không dời được lịch công việc.')
    }
  }

  const dropOnCell = (event: React.DragEvent, day: Dayjs, hour: number) => {
    event.preventDefault()
    setDragOverKey(null)
    const id = event.dataTransfer.getData('text/plain')
    if (!id) return
    void moveTask(id, day.hour(hour).minute(0))
  }

  const allowDrop = (event: React.DragEvent) => {
    event.preventDefault()
    event.dataTransfer.dropEffect = 'move'
  }

  const renderChip = (task: TaskDto) => {
    const start = dayjs(task.scheduledStart!)
    const end = dayjs(task.scheduledEnd)
    return (
      <div
        key={task.id}
        draggable
        onDragStart={(event) => handleDragStart(event, task.id)}
        onClick={(event) => event.stopPropagation()}
        title={`${task.title} — ${start.format('HH:mm')}–${end.format('HH:mm')} (${TaskPriorityLabel[task.priority]})`}
        style={{
          display: 'flex',
          alignItems: 'center',
          gap: 6,
          background: '#EFF6FF',
          borderRadius: 4,
          padding: '2px 6px',
          fontSize: 11,
          lineHeight: '16px',
          color: '#1E3A8A',
          cursor: 'grab',
          overflow: 'hidden',
          whiteSpace: 'nowrap',
        }}
      >
        <span
          style={{
            width: 6,
            height: 6,
            borderRadius: '50%',
            background: PRIORITY_HEX[task.priority] ?? '#8c8c8c',
            flexShrink: 0,
          }}
        />
        <span style={{ fontWeight: 600, color: '#1D4ED8', flexShrink: 0 }}>
          {start.format('HH:mm')}
        </span>
        <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>{task.title}</span>
      </div>
    )
  }

  return (
    <div>
      <div style={{ display: 'flex', alignItems: 'stretch' }}>
        <div style={{ width: 52, flexShrink: 0 }} />
        {weekDays.map((day) => {
          const isToday = day.isSame(dayjs(), 'day')
          return (
            <div
              key={day.format('YYYY-MM-DD')}
              style={{
                flex: '1 1 0',
                minWidth: 104,
                textAlign: 'center',
                padding: '6px 4px',
                borderRadius: 6,
                background: isToday ? '#EFF6FF' : undefined,
              }}
            >
              <Typography.Text
                strong
                style={{ fontSize: 12, color: isToday ? '#1E40AF' : undefined }}
              >
                {dayNames[day.day() === 0 ? 6 : day.day() - 1]} {day.format('DD/MM')}
              </Typography.Text>
            </div>
          )
        })}
      </div>

      <div style={{ maxHeight: 520, overflowY: 'auto', marginTop: 4 }}>
        {HOURS.map((hour) => (
          <div key={hour} style={{ display: 'flex', alignItems: 'stretch' }}>
            <div
              style={{
                width: 52,
                flexShrink: 0,
                fontSize: 11,
                color: '#8C8C9E',
                textAlign: 'right',
                paddingRight: 8,
                paddingTop: 4,
              }}
            >
              {`${String(hour).padStart(2, '0')}:00`}
            </div>
            {weekDays.map((day) => {
              const dayKey = day.format('YYYY-MM-DD')
              const items = byCell.get(dayKey)?.get(hour) ?? []
              const cellKey = `${dayKey}:${hour}`
              const active = dragOverKey === cellKey
              return (
                <div
                  key={cellKey}
                  onClick={() => onPickSlot(day.hour(hour).minute(0).toISOString())}
                  onDragOver={allowDrop}
                  onDrop={(event) => dropOnCell(event, day, hour)}
                  onDragEnter={() => setDragOverKey(cellKey)}
                  onDragLeave={(event) => {
                    if (!event.currentTarget.contains(event.relatedTarget as Node)) {
                      setDragOverKey(null)
                    }
                  }}
                  title="Bấm để tạo công việc vào giờ này, hoặc kéo thả công việc vào đây"
                  style={{
                    flex: '1 1 0',
                    minWidth: 104,
                    minHeight: 42,
                    border: '1px solid var(--pw-border)',
                    borderTop: 'none',
                    borderLeft: 'none',
                    padding: '3px 4px',
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 2,
                    background: active ? '#EFF6FF' : undefined,
                    boxShadow: active ? 'inset 0 0 0 2px rgba(29, 78, 216, 0.35)' : undefined,
                    cursor: 'pointer',
                  }}
                >
                  {items.map((task) => renderChip(task))}
                </div>
              )
            })}
          </div>
        ))}
      </div>

      <div
        style={{
          marginTop: 12,
          padding: '10px 12px',
          border: '1px dashed var(--pw-border)',
          borderRadius: 8,
        }}
      >
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Backlog — kéo thả vào ô giờ để xếp lịch (giữ nguyên thời lượng ước tính):
        </Typography.Text>
        <div
          style={{
            display: 'flex',
            flexWrap: 'wrap',
            gap: 6,
            marginTop: 6,
            minHeight: 24,
          }}
        >
          {backlog.length === 0 && (
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              Không có công việc nào đang chờ.
            </Typography.Text>
          )}
          {backlog.map((task) => (
            <div
              key={task.id}
              draggable
              onDragStart={(event) => handleDragStart(event, task.id)}
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                gap: 6,
                background: '#FFFFFF',
                border: '1px solid var(--pw-border)',
                borderRadius: 6,
                padding: '3px 10px',
                fontSize: 12,
                cursor: 'grab',
              }}
            >
              <span
                style={{
                  width: 6,
                  height: 6,
                  borderRadius: '50%',
                  background: PRIORITY_HEX[task.priority] ?? '#8c8c8c',
                  flexShrink: 0,
                }}
              />
              {task.title}
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}
