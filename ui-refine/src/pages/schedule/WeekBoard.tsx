import { useState } from 'react'
import { App as AntApp, Card, Col, Row, Space, Tag, Typography } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { api, TaskPriorityColor, TaskPriorityLabel, type TaskDto } from '../../api'

interface WeekBoardProps {
  tasks: TaskDto[]
  onReload: () => void
}

const dayNames = ['Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7', 'CN']
const HOURS = Array.from({ length: 24 }, (_, index) => index)

export function WeekBoard({ tasks, onReload }: WeekBoardProps) {
  const { message } = AntApp.useApp()
  const [dragOverKey, setDragOverKey] = useState<string | null>(null)

  const weekStart = dayjs().startOf('day').subtract((dayjs().day() + 6) % 7, 'day')
  const weekDays = Array.from({ length: 7 }, (_, index) => weekStart.add(index, 'day'))

  const byDay = new Map<string, TaskDto[]>()
  tasks
    .filter((task) => task.scheduledStart)
    .forEach((task) => {
      const key = dayjs(task.scheduledStart).format('YYYY-MM-DD')
      const list = byDay.get(key) ?? []
      list.push(task)
      byDay.set(key, list)
    })
  byDay.forEach((list) =>
    list.sort(
      (left, right) =>
        dayjs(left.scheduledStart!).valueOf() - dayjs(right.scheduledStart!).valueOf(),
    ),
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

  const dropOnDay = (event: React.DragEvent, day: Dayjs) => {
    event.preventDefault()
    setDragOverKey(null)
    const id = event.dataTransfer.getData('text/plain')
    if (!id) return
    void moveTask(id, day.hour(9).minute(0))
  }

  const dropOnHour = (event: React.DragEvent, day: Dayjs, hour: number) => {
    event.preventDefault()
    event.stopPropagation()
    setDragOverKey(null)
    const id = event.dataTransfer.getData('text/plain')
    if (!id) return
    void moveTask(id, day.hour(hour).minute(0))
  }

  const allowDrop = (event: React.DragEvent) => {
    event.preventDefault()
    event.dataTransfer.dropEffect = 'move'
  }

  return (
    <Row gutter={8}>
      {weekDays.map((day, index) => {
        const dayKey = day.format('YYYY-MM-DD')
        const items = byDay.get(dayKey) ?? []
        const isToday = day.isSame(dayjs(), 'day')
        const isDragOverDay = dragOverKey === dayKey
        return (
          <Col span={3} key={dayKey} style={{ minWidth: 118 }}>
            <Card
              size="small"
              title={`${dayNames[index]} ${day.format('DD/MM')}`}
              styles={{
                header: {
                  background: isToday ? '#EFEBFF' : undefined,
                  color: isToday ? '#4B3FBF' : undefined,
                },
                body: { minHeight: 96, padding: '10px 12px' },
              }}
              onDragOver={allowDrop}
              onDrop={(event) => dropOnDay(event, day)}
              onDragEnter={() => setDragOverKey(dayKey)}
              onDragLeave={(event) => {
                if (!event.currentTarget.contains(event.relatedTarget as Node)) {
                  setDragOverKey(null)
                }
              }}
              style={
                isDragOverDay
                  ? { borderColor: '#6C5CE7', boxShadow: '0 0 0 2px rgba(108, 92, 231, 0.2)' }
                  : undefined
              }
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
                    draggable
                    onDragStart={(event) => handleDragStart(event, task.id)}
                    style={{
                      borderLeft: '3px solid #6C5CE7',
                      paddingLeft: 8,
                      cursor: 'grab',
                    }}
                  >
                    <Typography.Text style={{ fontSize: 12, color: '#4B3FBF' }} strong>
                      {dayjs(task.scheduledStart).format('HH:mm')}–
                      {dayjs(task.scheduledEnd).format('HH:mm')}
                    </Typography.Text>
                    <div>
                      <Typography.Text style={{ fontSize: 13 }}>{task.title}</Typography.Text>
                    </div>
                    <Tag
                      color={TaskPriorityColor[task.priority]}
                      style={{ marginTop: 4, fontSize: 10, lineHeight: '16px' }}
                    >
                      {TaskPriorityLabel[task.priority]}
                    </Tag>
                  </div>
                ))}
              </Space>

              <div
                style={{
                  marginTop: 10,
                  paddingTop: 6,
                  borderTop: '1px dashed var(--pw-border)',
                }}
              >
                <Typography.Text type="secondary" style={{ fontSize: 11 }}>
                  Kéo thả vào giờ:
                </Typography.Text>
                <div
                  style={{
                    display: 'grid',
                    gridTemplateColumns: 'repeat(4, 1fr)',
                    gap: 2,
                    marginTop: 4,
                  }}
                >
                  {HOURS.map((hour) => {
                    const hourKey = `${dayKey}:${hour}`
                    const active = dragOverKey === hourKey
                    return (
                      <div
                        key={hour}
                        onDragOver={allowDrop}
                        onDrop={(event) => dropOnHour(event, day, hour)}
                        onDragEnter={() => setDragOverKey(hourKey)}
                        onDragLeave={(event) => {
                          if (!event.currentTarget.contains(event.relatedTarget as Node)) {
                            setDragOverKey(null)
                          }
                        }}
                        style={{
                          fontSize: 10,
                          textAlign: 'center',
                          padding: '1px 0',
                          border: '1px solid var(--pw-border)',
                          borderRadius: 4,
                          color: active ? '#4B3FBF' : '#6B6B7B',
                          background: active ? '#EFEBFF' : undefined,
                          cursor: 'default',
                        }}
                      >
                        {hour}h
                      </div>
                    )
                  })}
                </div>
              </div>
            </Card>
          </Col>
        )
      })}
    </Row>
  )
}
