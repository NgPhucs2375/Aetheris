import { useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Alert,
  Button,
  Card,
  Form,
  Input,
  Modal,
  Select,
  Space,
  Table,
  Tag,
  Typography,
  Upload,
} from 'antd'
import type { TableColumnsType, UploadProps } from 'antd'
import {
  api,
  downloadBase64,
  DocumentStatusColor,
  DocumentStatusLabel,
  fileToBase64,
  formatBytes,
  type VaultDocumentDto,
} from '../api'

export function VaultPage() {
  const { message } = AntApp.useApp()

  const [documents, setDocuments] = useState<VaultDocumentDto[]>([])
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState<number | undefined>()

  const [pendingFile, setPendingFile] = useState<File | null>(null)
  const [pendingTitle, setPendingTitle] = useState('')
  const [importOpen, setImportOpen] = useState(false)
  const [importing, setImporting] = useState(false)
  const [importForm] = Form.useForm<{ title?: string; tags?: string; password: string }>()

  const [exportTarget, setExportTarget] = useState<VaultDocumentDto | null>(null)
  const [exporting, setExporting] = useState(false)
  const [exportForm] = Form.useForm<{ password: string }>()

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const load = () => {
    api
      .vault()
      .then(setDocuments)
      .catch(fail)
  }

  useEffect(load, [])

  const filtered = useMemo(() => {
    const keyword = search.trim().toLowerCase()
    return documents.filter((document) => {
      if (statusFilter !== undefined && document.status !== statusFilter) return false
      if (!keyword) return true
      return (
        document.title.toLowerCase().includes(keyword) ||
        document.originalFileName.toLowerCase().includes(keyword) ||
        (document.tags ?? '').toLowerCase().includes(keyword)
      )
    })
  }, [documents, search, statusFilter])

  const openImport = (file: File) => {
    setPendingFile(file)
    setPendingTitle(file.name.replace(/\.[^.]+$/, ''))
    setImportOpen(true)
  }

  const uploadProps: UploadProps = {
    multiple: false,
    showUploadList: false,
    beforeUpload: (file) => {
      openImport(file as File)
      return Upload.LIST_IGNORE
    },
  }

  const submitImport = async () => {
    if (!pendingFile) return
    const values = await importForm.validateFields()
    setImporting(true)
    try {
      const contentBase64 = await fileToBase64(pendingFile)
      await api.importVault({
        fileName: pendingFile.name,
        contentBase64,
        password: values.password,
        title: values.title?.trim() || undefined,
        tags: values.tags?.trim() || undefined,
      })
      message.success('Đã nén Zstd + mã hóa AES-256-GCM và lưu vào vault.')
      setImportOpen(false)
      setPendingFile(null)
      importForm.resetFields()
      load()
    } catch (reason) {
      fail(reason)
    } finally {
      setImporting(false)
    }
  }

  const submitExport = async () => {
    if (!exportTarget) return
    const values = await exportForm.validateFields()
    setExporting(true)
    try {
      const result = await api.exportVault(exportTarget.id, values.password)
      downloadBase64(result.contentBase64, result.fileName)
      message.success('Đã giải mã và tải tài liệu về máy.')
      setExportTarget(null)
      exportForm.resetFields()
    } catch (reason) {
      fail(reason)
    } finally {
      setExporting(false)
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
      width: 170,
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
      width: 120,
      render: (value: string) => new Date(value).toLocaleDateString('vi-VN'),
    },
    {
      title: '',
      key: 'actions',
      width: 90,
      render: (_: unknown, record) => (
        <Button size="small" onClick={() => setExportTarget(record)}>
          Xuất
        </Button>
      ),
    },
  ]

  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Kho tài liệu
      </Typography.Title>

      <Alert
        type="info"
        showIcon
        message="Mỗi file được nén Zstd và mã hóa AES-256-GCM trong Rust core trước khi ghi .vault. Mật khẩu chính không được lưu — chỉ lưu salt Argon2id để dẫn xuất khóa."
      />

      <Card title="Thêm tài liệu">
        <Upload.Dragger {...uploadProps}>
          <p style={{ fontSize: 32, margin: 0 }}>⬆</p>
          <p style={{ margin: 0 }}>Kéo thả file vào đây hoặc bấm để chọn</p>
          <p style={{ margin: 0, color: '#8C8C8C' }}>
            File gốc không được lưu dạng rõ — chỉ file .vault đã mã hóa.
          </p>
        </Upload.Dragger>
      </Card>

      <Card
        title={`Tài liệu (${filtered.length})`}
        extra={
          <Space>
            <Input.Search
              allowClear
              placeholder="Tìm theo tiêu đề, tên file, tag"
              style={{ width: 260 }}
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: 150 }}
              value={statusFilter}
              onChange={setStatusFilter}
              options={Object.entries(DocumentStatusLabel).map(([value, label]) => ({
                value: Number(value),
                label,
              }))}
            />
            <Button onClick={load}>Làm mới</Button>
          </Space>
        }
      >
        <Table
          size="small"
          rowKey="id"
          columns={columns}
          dataSource={filtered}
          pagination={{ pageSize: 10, hideOnSinglePage: true }}
          locale={{ emptyText: 'Chưa có tài liệu.' }}
        />
      </Card>

      <Modal
        title="Mã hóa và nhập tài liệu"
        open={importOpen}
        onCancel={() => {
          setImportOpen(false)
          setPendingFile(null)
        }}
        onOk={() => submitImport().catch(fail)}
        confirmLoading={importing}
        okText="Mã hóa & lưu"
        cancelText="Hủy"
        destroyOnClose
      >
        <Typography.Paragraph type="secondary">
          File: {pendingFile?.name} ({pendingFile ? formatBytes(pendingFile.size) : '—'})
        </Typography.Paragraph>
        <Form
          form={importForm}
          layout="vertical"
          preserve={false}
          initialValues={{ title: pendingTitle }}
        >
          <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, message: 'Nhập tiêu đề.' }]}>
            <Input maxLength={200} />
          </Form.Item>
          <Form.Item name="tags" label="Tags (cách nhau bởi dấu phẩy)">
            <Input placeholder="hop-dong, hoc-tap" maxLength={500} />
          </Form.Item>
          <Form.Item
            name="password"
            label="Mật khẩu chính"
            rules={[
              { required: true, message: 'Nhập mật khẩu chính.' },
              { min: 8, message: 'Tối thiểu 8 ký tự.' },
            ]}
          >
            <Input.Password placeholder="Dùng để dẫn xuất khóa AES-256" />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={`Giải mã "${exportTarget?.title ?? ''}"`}
        open={exportTarget !== null}
        onCancel={() => setExportTarget(null)}
        onOk={() => submitExport().catch(fail)}
        confirmLoading={exporting}
        okText="Giải mã & tải xuống"
        cancelText="Hủy"
        destroyOnClose
      >
        <Form form={exportForm} layout="vertical" preserve={false}>
          <Form.Item
            name="password"
            label="Mật khẩu chính"
            rules={[{ required: true, message: 'Nhập mật khẩu chính.' }]}
          >
            <Input.Password />
          </Form.Item>
        </Form>
      </Modal>
    </Space>
  )
}
