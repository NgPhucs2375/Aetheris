import { Space, Tag, Typography } from 'antd'
import { BellOutlined, PaperClipOutlined, SubnodeOutlined } from '@ant-design/icons'
import type { TaskDto } from '../../api'

interface TaskTitleCellProps {
  task: TaskDto
}

export function TaskTitleCell({ task }: TaskTitleCellProps) {
  const tags = (task.tags ?? '')
    .split(',')
    .map((tag) => tag.trim())
    .filter(Boolean)
  const hasMeta =
    tags.length > 0 || task.remindMinutesBefore != null || task.documentId != null

  return (
    <Space direction="vertical" size={2}>
      <Space size={4} style={{ marginInlineStart: task.parentId ? 8 : 0 }}>
        {task.parentId && (
          <>
            <SubnodeOutlined style={{ color: '#1D4ED8' }} />
            <Tag color="purple" style={{ marginInlineEnd: 0 }}>
              Việc con
            </Tag>
          </>
        )}
        <Typography.Text strong>{task.title}</Typography.Text>
      </Space>
      {task.description && (
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          {task.description}
        </Typography.Text>
      )}
      {hasMeta && (
        <Space size={4} wrap>
          {tags.map((tag) => (
            <Tag key={tag} color="geekblue">
              {tag}
            </Tag>
          ))}
          {task.remindMinutesBefore != null && (
            <Tag icon={<BellOutlined />} color="gold">
              Nhắc {task.remindMinutesBefore} phút trước
            </Tag>
          )}
          {task.documentId && (
            <Tag icon={<PaperClipOutlined />}>{task.documentTitle ?? 'Tài liệu'}</Tag>
          )}
        </Space>
      )}
    </Space>
  )
}
