import { Button, Card, Dropdown, Empty, Select, Space, Table, Tag, Typography } from 'antd'
import type { TableColumnsType } from 'antd'
import {
  DeleteOutlined,
  DownloadOutlined,
  EditOutlined,
  EyeOutlined,
  MoreOutlined,
  SafetyCertificateOutlined,
} from '@ant-design/icons'
import {
  DocumentStatusColor,
  DocumentStatusLabel,
  formatBytes,
  type VaultDocumentDto,
  type VaultSearchResultDto,
} from '../../api'
import { SearchResults } from './SearchResults'

interface DocumentTableProps {
  documents: VaultDocumentDto[]
  folderOptions: string[]
  tagOptions: string[]
  statusFilter: number | undefined
  onStatusFilter: (value: number | undefined) => void
  folderFilter: string | undefined
  onFolderFilter: (value: string | undefined) => void
  tagFilter: string | undefined
  onTagFilter: (value: string | undefined) => void
  ftsQuery: string
  ftsResults: VaultSearchResultDto[] | null
  ftsLoading: boolean
  onCloseSearch: () => void
  onPickResult: (id: string) => void
  highlightId: string | null
  onAction: (document: VaultDocumentDto, key: string) => void
}

export function DocumentTable({
  documents,
  folderOptions,
  tagOptions,
  statusFilter,
  onStatusFilter,
  folderFilter,
  onFolderFilter,
  tagFilter,
  onTagFilter,
  ftsQuery,
  ftsResults,
  ftsLoading,
  onCloseSearch,
  onPickResult,
  highlightId,
  onAction,
}: DocumentTableProps) {
  const columns: TableColumnsType<VaultDocumentDto> = [
    {
      title: 'Tài liệu',
      dataIndex: 'title',
      render: (_: string, record) => (
        <Space direction="vertical" size={0}>
          <Typography.Text strong>{record.title}</Typography.Text>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            {record.originalFileName}
          </Typography.Text>
        </Space>
      ),
    },
    {
      title: 'Thư mục',
      dataIndex: 'folder',
      width: 110,
      render: (value: string | null) =>
        value ? (
          <Tag color="purple">{value}</Tag>
        ) : (
          <Typography.Text type="secondary">—</Typography.Text>
        ),
    },
    {
      title: 'Dung lượng',
      dataIndex: 'originalSizeBytes',
      width: 180,
      render: (_: number, record) => (
        <Typography.Text type="secondary">
          {formatBytes(record.originalSizeBytes)} → {formatBytes(record.encryptedSizeBytes)}
        </Typography.Text>
      ),
    },
    {
      title: 'Tags',
      dataIndex: 'tags',
      render: (value: string | null) =>
        value
          ? value
              .split(',')
              .map((tag) => tag.trim())
              .filter(Boolean)
              .map((tag) => <Tag key={tag}>{tag}</Tag>)
          : '—',
    },
    {
      title: 'Trạng thái',
      dataIndex: 'status',
      width: 110,
      render: (value: number) => (
        <Tag color={DocumentStatusColor[value]}>{DocumentStatusLabel[value]}</Tag>
      ),
    },
    {
      title: 'Ngày tạo',
      dataIndex: 'createdAt',
      width: 110,
      render: (value: string) => new Date(value).toLocaleDateString('vi-VN'),
    },
    {
      title: 'Phiên bản',
      dataIndex: 'version',
      width: 90,
      render: (value: number) => <Tag color="blue">v{value}</Tag>,
    },
    {
      title: '',
      key: 'actions',
      width: 60,
      render: (_: unknown, record) => (
        <Dropdown
          trigger={['click']}
          menu={{
            items: [
              { key: 'preview', icon: <EyeOutlined />, label: 'Xem trước' },
              { key: 'export', icon: <DownloadOutlined />, label: 'Giải mã & tải xuống' },
              { key: 'edit', icon: <EditOutlined />, label: 'Sửa thông tin' },
              ...(record.status === 2
                ? [{ key: 'archive', icon: <SafetyCertificateOutlined />, label: 'Lưu trữ' }]
                : []),
              ...(record.status !== 4
                ? [{ key: 'purge', icon: <DeleteOutlined />, label: 'Xóa vĩnh viễn', danger: true }]
                : []),
            ],
            onClick: ({ key }) => onAction(record, key),
          }}
        >
          <Button
            type="text"
            size="small"
            icon={<MoreOutlined />}
            aria-label={`Tùy chọn tài liệu ${record.title}`}
          />
        </Dropdown>
      ),
    },
  ]

  return (
    <Card
      title={`Danh sách tài liệu (${documents.length})`}
      extra={
        <Space wrap>
          <Select
            allowClear
            placeholder="Thư mục"
            style={{ width: 140 }}
            value={folderFilter}
            onChange={onFolderFilter}
            options={folderOptions.map((folder) => ({ value: folder, label: folder }))}
          />
          <Select
            allowClear
            placeholder="Trạng thái"
            style={{ width: 140 }}
            value={statusFilter}
            onChange={onStatusFilter}
            options={Object.entries(DocumentStatusLabel).map(([value, label]) => ({
              value: Number(value),
              label,
            }))}
          />
          <Select
            allowClear
            placeholder="Nhãn"
            style={{ width: 140 }}
            value={tagFilter}
            onChange={onTagFilter}
            options={tagOptions.map((tag) => ({ value: tag, label: tag }))}
          />
        </Space>
      }
    >
      {ftsQuery.trim() !== '' && (
        <SearchResults
          query={ftsQuery}
          results={ftsResults ?? []}
          loading={ftsLoading}
          onClose={onCloseSearch}
          onPick={onPickResult}
        />
      )}
      <Table
        size="small"
        rowKey="id"
        columns={columns}
        dataSource={documents}
        pagination={{ pageSize: 10, hideOnSinglePage: true }}
        onRow={(record) => ({
          id: `vault-row-${record.id}`,
          style:
            record.id === highlightId
              ? { backgroundColor: '#EFEDFF', transition: 'background-color 0.4s' }
              : undefined,
        })}
        locale={{
          emptyText: (
            <Empty
              image={Empty.PRESENTED_IMAGE_SIMPLE}
              description="Chưa có tài liệu. Chọn file để mã hóa và lưu vào vault."
            />
          ),
        }}
      />
    </Card>
  )
}
