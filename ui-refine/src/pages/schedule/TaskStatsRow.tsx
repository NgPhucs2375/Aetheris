import { Card, Col, Row, Space, Statistic, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import type { TaskDto } from '../../api'

interface TaskStatsRowProps {
  tasks: TaskDto[]
}

export function TaskStatsRow({ tasks }: TaskStatsRowProps) {
  const total = tasks.length
  const completed = tasks.filter((task) => task.status === 4).length
  const completionRate = total === 0 ? 0 : Math.round((completed / total) * 100)

  const weekStart = dayjs().startOf('day').subtract((dayjs().day() + 6) % 7, 'day')
  const weekEnd = weekStart.add(7, 'day')
  const weekMinutes = tasks.reduce((sum, task) => {
    if (!task.scheduledStart || !task.scheduledEnd) return sum
    const start = dayjs(task.scheduledStart)
    if (start.isBefore(weekStart) || !start.isBefore(weekEnd)) return sum
    return sum + dayjs(task.scheduledEnd).diff(start, 'minute')
  }, 0)

  const minutesByTag = new Map<string, number>()
  tasks.forEach((task) => {
    (task.tags ?? '')
      .split(',')
      .map((tag) => tag.trim())
      .filter(Boolean)
      .forEach((tag) => {
        minutesByTag.set(tag, (minutesByTag.get(tag) ?? 0) + task.estimatedMinutes)
      })
  })
  const topTags = [...minutesByTag.entries()]
    .sort((left, right) => right[1] - left[1])
    .slice(0, 3)

  return (
    <Row gutter={12}>
      <Col flex="1">
        <Card size="small">
          <Statistic title="Tỷ lệ hoàn thành" value={completionRate} suffix="%" />
        </Card>
      </Col>
      <Col flex="1">
        <Card size="small">
          <Statistic title="Giờ đã xếp tuần này" value={weekMinutes / 60} precision={1} suffix="giờ" />
        </Card>
      </Col>
      <Col flex="1">
        <Card size="small" title="Thời lượng theo nhãn">
          {topTags.length === 0 ? (
            <Typography.Text type="secondary">Chưa có nhãn.</Typography.Text>
          ) : (
            <Space wrap size={[4, 8]}>
              {topTags.map(([tag, minutes]) => (
                <Tag key={tag} color="purple">
                  {tag}: {minutes} phút
                </Tag>
              ))}
            </Space>
          )}
        </Card>
      </Col>
    </Row>
  )
}
