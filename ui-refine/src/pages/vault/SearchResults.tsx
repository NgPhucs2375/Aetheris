import { Button, Empty, List, Spin, Tag, Typography } from 'antd'
import { CloseOutlined, FolderOutlined } from '@ant-design/icons'
import { DocumentStatusColor, DocumentStatusLabel, type VaultSearchResultDto } from '../../api'

interface SearchResultsProps {
  query: string
  results: VaultSearchResultDto[]
  loading: boolean
  onClose: () => void
  onPick: (id: string) => void
}

export function SearchResults({ query, results, loading, onClose, onPick }: SearchResultsProps) {
  if (loading) {
    return (
      <div style={{ textAlign: 'center', padding: 24 }}>
        <Spin />
        <Typography.Paragraph type="secondary" style={{ marginTop: 8, marginBottom: 0 }}>
          Đang tìm toàn văn "{query.trim()}"…
        </Typography.Paragraph>
      </div>
    )
  }

  if (results.length === 0) {
    return (
      <Empty
        image={Empty.PRESENTED_IMAGE_SIMPLE}
        description={`Không tìm thấy tài liệu khớp "${query.trim()}".`}
        style={{ marginBottom: 16 }}
      >
        <Button size="small" icon={<CloseOutlined />} onClick={onClose}>
          Đóng tìm kiếm
        </Button>
      </Empty>
    )
  }

  return (
    <List
      bordered
      size="small"
      dataSource={results}
      style={{ marginBottom: 16 }}
      header={
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography.Text strong>Kết quả tìm kiếm ({results.length})</Typography.Text>
          <Button size="small" icon={<CloseOutlined />} onClick={onClose}>
            Đóng tìm kiếm
          </Button>
        </div>
      }
      renderItem={(item) => (
        <List.Item style={{ cursor: 'pointer' }} onClick={() => onPick(item.id)}>
          <div style={{ width: '100%' }}>
            <Tag color={DocumentStatusColor[item.status]}>{DocumentStatusLabel[item.status]}</Tag>
            <Typography.Text strong>{item.title}</Typography.Text>
            {item.folder && (
              <Tag icon={<FolderOutlined />} style={{ marginLeft: 8 }}>
                {item.folder}
              </Tag>
            )}
            {(item.tags ?? '')
              .split(',')
              .map((tag) => tag.trim())
              .filter(Boolean)
              .map((tag) => (
                <Tag key={tag}>{tag}</Tag>
              ))}
            {item.snippet && (
              <Typography.Paragraph
                type="secondary"
                ellipsis={{ rows: 2 }}
                style={{ marginTop: 4, marginBottom: 0, fontSize: 12 }}
              >
                {item.snippet}
              </Typography.Paragraph>
            )}
          </div>
        </List.Item>
      )}
    />
  )
}
