import { useMemo, useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Checkbox,
  Input,
  Popconfirm,
  Select,
  Space,
  Table,
  Tag,
  Tooltip,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import {
  DeleteOutlined,
  EditOutlined,
  PaperClipOutlined,
  PlusOutlined,
  SyncOutlined,
} from '@ant-design/icons'
import dayjs from 'dayjs'
import {
  api,
  formatMoney,
  TransactionType,
  type CategoryDto,
  type TransactionDto,
  type TransactionTypeValue,
  type WalletDto,
} from '../../api'
import { TransactionFormModal } from './TransactionFormModal'

const RECURRENCE_UNIT_LABEL: Record<string, string> = {
  daily: 'Hàng ngày',
  weekly: 'Hàng tuần',
  monthly: 'Hàng tháng',
  yearly: 'Hàng năm',
}

interface TransactionsTabProps {
  wallets: WalletDto[]
  categories: CategoryDto[]
  transactions: TransactionDto[]
  loading: boolean
  lockedMonth: string | null
  onRefresh: () => Promise<void>
}

export function TransactionsTab({
  wallets,
  categories,
  transactions,
  loading,
  lockedMonth,
  onRefresh,
}: TransactionsTabProps) {
  const { message } = AntApp.useApp()
  const [search, setSearch] = useState('')
  const [typeFilter, setTypeFilter] = useState<TransactionTypeValue | undefined>()
  const [walletFilter, setWalletFilter] = useState<string | undefined>()
  const [categoryFilter, setCategoryFilter] = useState<string | undefined>()
  const [recurringOnly, setRecurringOnly] = useState(false)
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<TransactionDto | null>(null)

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const filtered = useMemo(() => {
    const keyword = search.trim().toLowerCase()
    return transactions.filter((transaction) => {
      if (typeFilter !== undefined && transaction.type !== typeFilter) return false
      if (walletFilter !== undefined && transaction.walletId !== walletFilter) return false
      if (categoryFilter !== undefined && transaction.categoryId !== categoryFilter) return false
      if (recurringOnly && !transaction.isRecurring) return false
      if (!keyword) return true
      return (
        transaction.categoryName.toLowerCase().includes(keyword) ||
        transaction.walletName.toLowerCase().includes(keyword) ||
        (transaction.note ?? '').toLowerCase().includes(keyword)
      )
    })
  }, [transactions, search, typeFilter, walletFilter, categoryFilter, recurringOnly])

  const remove = async (id: string) => {
    try {
      await api.deleteTransaction(id)
      message.success('Đã xóa giao dịch và hoàn lại số dư ví.')
      await onRefresh()
    } catch (reason) {
      fail(reason)
    }
  }

  const columns: TableColumnsType<TransactionDto> = [
    {
      title: 'Thời gian',
      dataIndex: 'transactionDate',
      width: 132,
      render: (value: string) => dayjs(value).format('DD/MM/YYYY HH:mm'),
    },
    {
      title: 'Danh mục',
      dataIndex: 'categoryName',
      render: (_: string, record) => (
        <Space size={8}>
          <span
            style={{
              display: 'inline-block',
              width: 9,
              height: 9,
              borderRadius: '50%',
              background: record.categoryColorHex ?? '#8C8C8C',
            }}
          />
          {record.categoryName}
        </Space>
      ),
    },
    { title: 'Ví', dataIndex: 'walletName', width: 120 },
    {
      title: 'Ghi chú',
      dataIndex: 'note',
      ellipsis: true,
      render: (_: unknown, record) =>
        record.isAdjustment ? (
          <Space size={6}>
            <Tag color="orange">Bút toán điều chỉnh</Tag>
            {record.note ?? ''}
          </Space>
        ) : (
          (record.note ?? '')
        ),
    },
    {
      title: 'Định kỳ',
      dataIndex: 'isRecurring',
      width: 132,
      render: (_: unknown, record) => {
        if (!record.isRecurring) {
          return <Typography.Text type="secondary">—</Typography.Text>
        }
        const interval = record.recurrenceInterval ?? 1
        return (
          <Tag icon={<SyncOutlined />} color="purple">
            {RECURRENCE_UNIT_LABEL[record.recurrenceUnit ?? ''] ?? 'Định kỳ'}
            {interval > 1 ? ` x${interval}` : ''}
          </Tag>
        )
      },
    },
    {
      title: 'Tài liệu',
      dataIndex: 'documentTitle',
      width: 180,
      render: (_: unknown, record) =>
        record.documentTitle ? (
          <Space size={4}>
            <PaperClipOutlined />
            <Typography.Text style={{ fontSize: 12 }}>{record.documentTitle}</Typography.Text>
          </Space>
        ) : (
          <Typography.Text type="secondary">—</Typography.Text>
        ),
    },
    {
      title: 'Số tiền',
      dataIndex: 'amount',
      align: 'right',
      width: 150,
      render: (value: number, record) => (
        <Typography.Text
          strong
          style={{ color: record.type === TransactionType.Income ? '#12B76A' : '#F04438' }}
        >
          {record.type === TransactionType.Income ? '+' : '-'}
          {formatMoney(value)}
        </Typography.Text>
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 84,
      render: (_: unknown, record) => {
        const rowLocked =
          lockedMonth != null && dayjs(record.transactionDate).format('YYYY-MM') === lockedMonth
        return (
          <Space size={2}>
            <Button
              type="text"
              size="small"
              icon={<EditOutlined />}
              onClick={() => {
                setEditing(record)
                setOpen(true)
              }}
            />
            {rowLocked ? (
              <Tooltip title={`Tháng ${lockedMonth} đã chốt sổ — không thể xóa.`}>
                <Button type="text" size="small" danger icon={<DeleteOutlined />} disabled />
              </Tooltip>
            ) : (
              <Popconfirm
                title="Xóa giao dịch?"
                description="Số dư ví sẽ được hoàn lại tương ứng."
                okText="Xóa"
                cancelText="Hủy"
                okButtonProps={{ danger: true }}
                onConfirm={() => remove(record.id)}
              >
                <Button type="text" size="small" danger icon={<DeleteOutlined />} />
              </Popconfirm>
            )}
          </Space>
        )
      },
    },
  ]

  return (
    <Card
      title="Sổ giao dịch"
      extra={
        <Button
          type="primary"
          icon={<PlusOutlined />}
          onClick={() => {
            setEditing(null)
            setOpen(true)
          }}
        >
          Thêm giao dịch
        </Button>
      }
    >
      <Space wrap size={8} style={{ marginBottom: 12 }}>
        <Select
          allowClear
          placeholder="Ví"
          style={{ width: 150 }}
          value={walletFilter}
          onChange={setWalletFilter}
          options={wallets.map((wallet) => ({ value: wallet.id, label: wallet.name }))}
        />
        <Select
          allowClear
          placeholder="Danh mục"
          style={{ width: 170 }}
          value={categoryFilter}
          onChange={setCategoryFilter}
          options={categories.map((category) => ({ value: category.id, label: category.name }))}
        />
        <Select
          allowClear
          placeholder="Loại"
          style={{ width: 110 }}
          value={typeFilter}
          onChange={setTypeFilter}
          options={[
            { value: TransactionType.Income, label: 'Thu' },
            { value: TransactionType.Expense, label: 'Chi' },
          ]}
        />
        <Checkbox checked={recurringOnly} onChange={(event) => setRecurringOnly(event.target.checked)}>
          Chỉ giao dịch định kỳ
        </Checkbox>
        <Input.Search
          allowClear
          placeholder="Tìm theo ghi chú, danh mục"
          style={{ width: 230 }}
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
      </Space>

      <Table
        size="small"
        rowKey="id"
        loading={loading}
        columns={columns}
        dataSource={filtered}
        pagination={{ pageSize: 10, hideOnSinglePage: true }}
        locale={{
          emptyText: (
            <Space direction="vertical" size={4}>
              <Typography.Text type="secondary">Chưa có giao dịch trong tháng.</Typography.Text>
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Thêm ví và danh mục, sau đó bấm "Thêm giao dịch" để bắt đầu.
              </Typography.Text>
            </Space>
          ),
        }}
      />

      <TransactionFormModal
        open={open}
        editing={editing}
        wallets={wallets}
        categories={categories}
        transactions={transactions}
        lockedMonth={lockedMonth}
        onCancel={() => setOpen(false)}
        onSubmitted={onRefresh}
      />
    </Card>
  )
}
