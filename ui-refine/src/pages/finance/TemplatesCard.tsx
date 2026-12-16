import { useCallback, useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Alert,
  Button,
  Card,
  Col,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Radio,
  Row,
  Select,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { DeleteOutlined, EditOutlined, PlayCircleOutlined, PlusOutlined } from '@ant-design/icons'
import {
  api,
  formatMoney,
  TransactionType,
  type CategoryDto,
  type LedgerTemplateDto,
  type PendingTemplateDto,
  type TransactionTypeValue,
  type WalletDto,
} from '../../api'

interface TemplatesCardProps {
  wallets: WalletDto[]
  categories: CategoryDto[]
  year: number
  month: number
  onRefresh: () => Promise<void>
}

interface TemplateFormValues {
  name: string
  type: TransactionTypeValue
  walletId: string
  categoryId: string
  amount: number
  dayOfMonth: number
  note?: string
}

export function TemplatesCard({ wallets, categories, year, month, onRefresh }: TemplatesCardProps) {
  const { message, modal } = AntApp.useApp()
  const [templates, setTemplates] = useState<LedgerTemplateDto[]>([])
  const [pendingTemplates, setPendingTemplates] = useState<PendingTemplateDto[]>([])
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<LedgerTemplateDto | null>(null)
  const [applying, setApplying] = useState<string | null>(null)
  const [batchApplying, setBatchApplying] = useState(false)
  const [form] = Form.useForm<TemplateFormValues>()

  const fail = useCallback(
    (reason: unknown) => message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
    [message],
  )

  const loadTemplates = useCallback(() => {
    api
      .templates()
      .then(setTemplates)
      .catch(fail)
  }, [fail])

  const loadPending = useCallback(
    () => api.pendingTemplates(year, month).then(setPendingTemplates).catch(fail),
    [year, month, fail],
  )

  useEffect(() => {
    loadTemplates()
  }, [loadTemplates])

  useEffect(() => {
    loadPending()
  }, [loadPending])

  const watched = Form.useWatch([], form) as TemplateFormValues | undefined
  const categoryOptions = useMemo(
    () =>
      categories
        .filter((category) => category.type === (watched?.type ?? TransactionType.Expense))
        .map((category) => ({ value: category.id, label: category.name })),
    [categories, watched?.type],
  )

  const openForm = (template: LedgerTemplateDto | null) => {
    setEditing(template)
    setOpen(true)
    form.resetFields()
    if (template) {
      form.setFieldsValue({
        name: template.name,
        type: template.type,
        walletId: template.walletId,
        categoryId: template.categoryId,
        amount: template.amount,
        dayOfMonth: template.dayOfMonth,
        note: template.note ?? undefined,
      })
    } else {
      form.setFieldsValue({
        type: TransactionType.Expense,
        dayOfMonth: 5,
      } as Partial<TemplateFormValues>)
    }
  }

  const submit = async () => {
    const values = await form.validateFields()
    const payload = {
      name: values.name.trim(),
      type: values.type,
      walletId: values.walletId,
      categoryId: values.categoryId,
      amount: values.amount,
      dayOfMonth: values.dayOfMonth,
      note: values.note?.trim() || undefined,
    }
    try {
      if (editing) {
        await api.updateTemplate(editing.id, payload)
        message.success('Đã cập nhật mẫu thu chi.')
      } else {
        await api.createTemplate(payload)
        message.success('Đã tạo mẫu thu chi.')
      }
      setOpen(false)
      loadTemplates()
    } catch (reason) {
      fail(reason)
    }
  }

  const remove = async (id: string) => {
    try {
      await api.deleteTemplate(id)
      message.success('Đã xóa mẫu.')
      loadTemplates()
    } catch (reason) {
      fail(reason)
    }
  }

  const apply = async (template: LedgerTemplateDto) => {
    setApplying(template.id)
    try {
      const result = await api.applyTemplate(template.id)
      message.success(
        `Đã áp dụng mẫu "${template.name}". Số dư ví: ${formatMoney(result.walletBalance)}`,
      )
      await onRefresh()
    } catch (reason) {
      fail(reason)
    } finally {
      setApplying(null)
    }
  }

  const applyPending = () => {
    if (pendingTemplates.length === 0) return
    modal.confirm({
      title: `Áp dụng ${pendingTemplates.length} mẫu chưa ghi?`,
      content: `Các mẫu sẽ tạo giao dịch trong ${String(month).padStart(2, '0')}/${year}. Quá trình ghi tuần tự; nếu gặp lỗi, các mẫu trước thời điểm lỗi vẫn đã được ghi.`,
      okText: 'Áp dụng các mẫu',
      cancelText: 'Hủy',
      onOk: async () => {
        setBatchApplying(true)
        try {
          const count = await api.applyTemplateBatch(
            pendingTemplates.map((template) => template.id),
            year,
            month,
          )
          message.success(`Đã ghi ${count} giao dịch từ mẫu.`)
          await Promise.all([loadPending(), onRefresh()])
        } catch (reason) {
          fail(reason)
          await loadPending()
          throw reason
        } finally {
          setBatchApplying(false)
        }
      },
    })
  }

  const columns: TableColumnsType<LedgerTemplateDto> = [
    { title: 'Mẫu', dataIndex: 'name', ellipsis: true },
    {
      title: 'Loại',
      dataIndex: 'type',
      width: 92,
      render: (value: TransactionTypeValue) => (
        <Tag color={value === TransactionType.Income ? 'green' : 'red'}>
          {value === TransactionType.Income ? 'Thu' : 'Chi'}
        </Tag>
      ),
    },
    { title: 'Ví', dataIndex: 'walletName', width: 130 },
    { title: 'Danh mục', dataIndex: 'categoryName', width: 130 },
    {
      title: 'Số tiền',
      dataIndex: 'amount',
      align: 'right',
      width: 130,
      render: (value: number) => <Typography.Text strong>{formatMoney(value)}</Typography.Text>,
    },
    {
      title: 'Ngày ghi',
      dataIndex: 'dayOfMonth',
      width: 96,
      render: (value: number) => `Mùng ${value}`,
    },
    {
      title: '',
      key: 'actions',
      width: 140,
      render: (_: unknown, record) => (
        <Space size={2}>
          <Button
            size="small"
            icon={<PlayCircleOutlined />}
            loading={applying === record.id}
            onClick={() => apply(record)}
          >
            Áp dụng
          </Button>
          <Button
            type="text"
            size="small"
            icon={<EditOutlined />}
            aria-label={`Sửa mẫu ${record.name}`}
            onClick={() => openForm(record)}
          />
          <Popconfirm
            title="Xóa mẫu?"
            okText="Xóa"
            cancelText="Hủy"
            okButtonProps={{ danger: true }}
            onConfirm={() => remove(record.id)}
          >
            <Button
              type="text"
              size="small"
              danger
              icon={<DeleteOutlined />}
              aria-label={`Xóa mẫu ${record.name}`}
            />
          </Popconfirm>
        </Space>
      ),
    },
  ]

  return (
    <Card
      size="small"
      title="Mẫu thu chi"
      extra={
        <Button type="primary" size="small" icon={<PlusOutlined />} onClick={() => openForm(null)}>
          Tạo mẫu
        </Button>
      }
    >
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        Thiết kế mẫu thu/chi sẵn (như Excel), bấm "Áp dụng" để ghi ngay một giao dịch vào tháng này.
      </Typography.Text>
      <Alert
        style={{ marginTop: 12 }}
        type={pendingTemplates.length > 0 ? 'warning' : 'success'}
        showIcon
        message={
          pendingTemplates.length > 0
            ? `${pendingTemplates.length} mẫu chưa ghi trong ${String(month).padStart(2, '0')}/${year}`
            : `Đã kiểm tra mẫu cho ${String(month).padStart(2, '0')}/${year}`
        }
        description={
          pendingTemplates.length > 0
            ? pendingTemplates.map((item) => `${item.name} · ${item.walletName} · ${formatMoney(item.amount)} · ${new Date(item.expectedDate).toLocaleDateString('vi-VN')}`).join(' | ')
            : 'Không còn mẫu nào cần áp dụng trong kỳ này.'
        }
        action={
          pendingTemplates.length > 0 ? (
            <Button size="small" type="primary" loading={batchApplying} onClick={applyPending}>
              Xem xét & ghi
            </Button>
          ) : undefined
        }
      />
      <Table
        style={{ marginTop: 8 }}
        size="small"
        rowKey="id"
        columns={columns}
        dataSource={templates}
        pagination={false}
        locale={{ emptyText: 'Chưa có mẫu. Tạo mẫu đầu tiên để áp dụng nhanh mỗi tháng.' }}
      />

      <Modal
        title={editing ? 'Sửa mẫu thu chi' : 'Tạo mẫu thu chi'}
        open={open}
        onCancel={() => setOpen(false)}
        onOk={() => submit()}
        okText={editing ? 'Lưu' : 'Tạo mẫu'}
        cancelText="Hủy"
        forceRender
      >
        <Form form={form} layout="vertical">
          <Form.Item
            name="name"
            label="Tên mẫu"
            rules={[{ required: true, message: 'Nhập tên mẫu.' }]}
          >
            <Input maxLength={200} placeholder="VD: Tiền nhà hàng tháng" />
          </Form.Item>
          <Form.Item name="type" label="Loại giao dịch">
            <Radio.Group>
              <Radio.Button value={TransactionType.Expense}>Chi tiêu</Radio.Button>
              <Radio.Button value={TransactionType.Income}>Thu nhập</Radio.Button>
            </Radio.Group>
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item
                name="walletId"
                label="Ví"
                rules={[{ required: true, message: 'Chọn ví.' }]}
              >
                <Select
                  placeholder="Chọn ví"
                  options={wallets
                    .filter((wallet) => !wallet.isArchived)
                    .map((wallet) => ({ value: wallet.id, label: wallet.name }))}
                />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item
                name="categoryId"
                label="Danh mục"
                rules={[{ required: true, message: 'Chọn danh mục.' }]}
              >
                <Select placeholder="Chọn danh mục" options={categoryOptions} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item
                name="amount"
                label="Số tiền"
                rules={[{ required: true, message: 'Nhập số tiền.' }]}
              >
                <InputNumber<number>
                  style={{ width: '100%' }}
                  min={1}
                  step={10000}
                  formatter={(value) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}
                  parser={(value) => Number(value?.replace(/\./g, '') ?? 0)}
                />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item
                name="dayOfMonth"
                label="Ngày ghi trong tháng"
                tooltip="1–28 để tránh các tháng thiếu ngày"
                rules={[{ required: true, message: 'Chọn ngày ghi.' }]}
              >
                <InputNumber style={{ width: '100%' }} min={1} max={28} precision={0} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="note" label="Ghi chú">
            <Input.TextArea rows={2} maxLength={1000} placeholder="VD: Chuyển khoản chủ nhà" />
          </Form.Item>
        </Form>
      </Modal>
    </Card>
  )
}
