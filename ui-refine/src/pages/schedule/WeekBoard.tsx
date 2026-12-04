import { Card, Col, Row, Space, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import { TaskPriorityColor, TaskPriorityLabel, type TaskDto } from '../../api'

interface WeekBoardProps {
  tasks: TaskDto[]
}

const dayNames = ['Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7', 'CN']

export function WeekBoard({ tasks }: WeekBoardProps) {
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

  return (
    <Row gutter={8}>
      {weekDays.map((day, index) => {
        const key = day.format('YYYY-MM-DD')
        const items = byDay.get(key) ?? []
        const isToday = day.isSame(dayjs(), 'day')
        return (
          <Col span={3} key={key} style={{ minWidth: 118 }}>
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
                      borderLeft: '3px solid #6C5CE7',
                      paddingLeft: 8,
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
            </Card>
          </Col>
        )
      })}
    </Row>
  )
}
