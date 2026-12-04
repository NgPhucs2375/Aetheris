import { useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Col,
  Dropdown,
  Empty,
  Input,
  Row,
  Select,
  Space,
  Statistic,
  Table,
  Tag,
  Typography,
  Upload,
} from 'antd'
import type { TableColumnsType, UploadProps } from 'antd'
import {
  DeleteOutlined,
  DownloadOutlined,
  EditOutlined,
  InboxOutlined,
  MoreOutlined,
  ReloadOutlined,
  SafetyCertificateOutlined,
} from '@ant-design/icons'
import {
  api,
  DocumentStatusColor,
  DocumentStatusLabel,
  formatBytes,
  type VaultDocumentDto,
} from '../api'
import { PageHeader } from '../components/PageHeader'
import { ImportModal } from './vault/ImportModal'
import { EditDocumentDialog, ExportDialog } from './vault/DocumentDialogs'

export function VaultPage() {
  const { message, modal } = AntApp.useApp()

  const [documents, setDocuments] = useState<VaultDocumentDto[]>([])
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState<number | undefined>()
  const [activeTags, setActiveTags] = useState<string[]>([])

  const [pendingFile, setPendingFile] = useState<File | null>(null)
  const [pendingTitle, setPendingTitle] = useState('')
  const [importOpen, setImportOpen] = useState(false)

  const [exportTarget, setExportTarget] = useState<VaultDocumentDto | null>(null)
  const [editTarget, setEditTarget] = useState<VaultDocumentDto | null>(null)

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const load = () => {
    api
      .vault()
      .then(setDocuments)
      .catch(fail)
  }

  useEffect(load, [])

  const allTags = useMemo(() => {
    const tags = new Set<string>()
    documents.forEach((document) => {
      ;(document.tags ?? '')
        .split(',')
        .map((tag) => tag.trim())
        .filter(Boolean)
        .forEach((tag) => tags.add(tag))
    })
    return [...tags].sort()
  }, [documents])

  const filtered = useMemo(() => {
    const keyword = search.trim().toLowerCase()
    return documents.filter((document) => {
      if (statusFilter !== undefined && document.status !== statusFilter) return false
      if (activeTags.length > 0) {
        const documentTags = (document.tags ?? '')
          .split(',')
          .map((tag) => tag.trim().toLowerCase())
        if (!activeTags.every((tag) => documentTags.includes(tag.toLowerCase()))) return false
      }
      if (!keyword) return true
      return (
        document.title.toLowerCase().includes(keyword) ||
        document.originalFileName.toLowerCase().includes(keyword) ||
        (document.tags ?? '').toLowerCase().includes(keyword)
      )
    })
  }, [documents, search, statusFilter, activeTags])

  const stats = useMemo(() => {
    const visible = documents.filter((document) => document.status !== 4)
    const original = visible.reduce((total, document) => total + document.originalSizeBytes, 0)
    const encrypted = visible.reduce((total, document) => total + document.encryptedSizeBytes, 0)
    const savings = original > 0 ? Math.round((1 - encrypted / original) * 100) : 0
    return { count: visible.length, original, encrypted, savings }
  }, [documents])

  const uploadProps: UploadProps = {
    multiple: false,
    showUploadList: false,
    beforeUpload: (file) => {
      setPendingFile(file as File)
      setPendingTitle(file.name.replace(/\.[^.]+$/, ''))
      setImportOpen(true)
      return Upload.LIST_IGNORE
    },
  }

  const handleAction = async (document: VaultDocumentDto, key: string) => {
    if (key === 'export') {
      setExportTarget(document)
      return
    }
    if (key === 'edit') {
      setEditTarget(document)
      return
    }
    if (key === 'archive') {
      modal.confirm({
        title: 'Lưu trữ tài liệu?',
        content: 'Tài liệu chuyển sang trạng thái Lưu trữ (Archived) và vẫn giải mã được.',
        okText: 'Lưu trữ',
        cancelText: 'Hủy',
        onOk: async () => {
          try {
            await api.archiveVault(document.id)
            message.success('Đã lưu trữ tài liệu.')
            load()
          } catch (reason) {
            fail(reason)
          }
        },
      })
      return
    }
    if (key === 'purge') {
      modal.confirm({
        title: 'Xóa vĩnh viễn tài liệu?',
        content:
          'File .vault trên ổ đĩa sẽ bị xóa. Hành động này không thể hoàn tác — hãy chắc chắn bạn đã sao lưu nếu cần.',
        okText: 'Xóa vĩnh viễn',
        okButtonProps: { danger: true },
        cancelText: 'Hủy',
        onOk: async () => {
          try {
            await api.purgeVault(document.id)
            message.success('Đã xóa vĩnh viễn tài liệu.')
            load()
          } catch (reason) {
            fail(reason)
          }
        },
      })
    }
  }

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
      title: '',
      key: 'actions',
      width: 60,
      render: (_: unknown, record) => (
        <Dropdown
          trigger={['click']}
          menu={{
            items: [
              { key: 'export', icon: <DownloadOutlined />, label: 'Giải mã & tải xuống' },
              { key: 'edit', icon: <EditOutlined />, label: 'Sửa thông tin' },
              ...(record.status === 2
                ? [{ key: 'archive', icon: <SafetyCertificateOutlined />, label: 'Lưu trữ' }]
                : []),
              ...(record.status !== 4
                ? [{ key: 'purge', icon: <DeleteOutlined />, label: 'Xóa vĩnh viễn', danger: true }]
                : []),
            ],
            onClick: ({ key }) => handleAction(record, key).catch(fail),
          }}
        >
          <Button type="text" size="small" icon={<MoreOutlined />} />
        </Dropdown>
      ),
    },
  ]

  return (
    <Space direction="vertical" size={20} style={{ width: '100%' }}>
      <PageHeader
        title="Kho tài liệu"
        subtitle="Nén Zstd + mã hóa AES-256-GCM trong Rust core, metadata lưu SQLite"
        extra={<Button icon={<ReloadOutlined />} onClick={load}>Làm mới</Button>}
      />

      <Row gutter={16}>
        <Col span={6}>
          <Card>
            <Statistic title="Tài liệu" value={stats.count} />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic title="Dung lượng gốc" value={formatBytes(stats.original)} />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic title="Sau nén + mã hóa" value={formatBytes(stats.encrypted)} />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic
              title="Tiết kiệm dung lượng"
              value={`${Math.max(0, stats.savings)}%`}
              valueStyle={{ color: '#12B76A' }}
            />
          </Card>
        </Col>
      </Row>

      <Row gutter={16}>
        <Col span={14}>
          <Card title="Thêm tài liệu">
            <Upload.Dragger {...uploadProps}>
              <p style={{ fontSize: 40, margin: 0, color: '#6C5CE7' }}>
                <InboxOutlined />
              </p>
              <p style={{ margin: '8px 0 2px' }}>Kéo thả file vào đây hoặc bấm để chọn</p>
              <p style={{ margin: 0, color: '#8C8C8C', fontSize: 12 }}>
                File gốc không được lưu dạng rõ — chỉ file .vault đã mã hóa.
              </p>
            </Upload.Dragger>
          </Card>
        </Col>
        <Col span={10}>
          <Card title="Bảo mật" styles={{ body: { minHeight: 140 } }}>
            <Space direction="vertical" size={10}>
              <Typography.Text>
                Khóa mã hóa được dẫn xuất từ mật khẩu chính bằng <b>Argon2id</b>; chỉ salt được lưu.
              </Typography.Text>
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Mỗi lần giải mã đều đối chiếu SHA-256 để phát hiện file bị hỏng hoặc can thiệp.
                Không có cách khôi phục nếu quên mật khẩu.
              </Typography.Text>
            </Space>
          </Card>
        </Col>
      </Row>

      <Card
        title={`Danh sách tài liệu (${filtered.length})`}
        extra={
          <Space wrap>
            <Input.Search
              allowClear
              placeholder="Tìm tiêu đề, tên file, tag"
              style={{ width: 240 }}
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: 140 }}
              value={statusFilter}
              onChange={setStatusFilter}
              options={Object.entries(DocumentStatusLabel).map(([value, label]) => ({
                value: Number(value),
                label,
              }))}
            />
          </Space>
        }
      >
        {allTags.length > 0 && (
          <Space wrap style={{ marginBottom: 12 }}>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              Lọc theo tag:
            </Typography.Text>
            {allTags.map((tag) => (
              <Tag.CheckableTag
                key={tag}
                checked={activeTags.includes(tag)}
                onChange={(checked: boolean) =>
                  setActiveTags((current) =>
                    checked ? [...current, tag] : current.filter((item) => item !== tag),
                  )
                }
              >
                {tag}
              </Tag.CheckableTag>
            ))}
          </Space>
        )}
        <Table
          size="small"
          rowKey="id"
          columns={columns}
          dataSource={filtered}
          pagination={{ pageSize: 10, hideOnSinglePage: true }}
          locale={{
            emptyText: (
              <Empty
                image={Empty.PRESENTED_IMAGE_SIMPLE}
                description="Chưa có tài liệu. Kéo thả file để mã hóa và lưu vào vault."
              />
            ),
          }}
        />
      </Card>

      <ImportModal
        open={importOpen}
        file={pendingFile}
        defaultTitle={pendingTitle}
        onClose={() => {
          setImportOpen(false)
          setPendingFile(null)
        }}
        onImported={load}
      />
      <ExportDialog target={exportTarget} onClose={() => setExportTarget(null)} />
      <EditDocumentDialog
        target={editTarget}
        onClose={() => setEditTarget(null)}
        onSaved={load}
      />
    </Space>
  )
}
