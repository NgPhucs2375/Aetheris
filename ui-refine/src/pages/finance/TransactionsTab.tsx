import { useMemo, useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Input,
  Popconfirm,
  Select,
  Space,
  Table,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined } from '@ant-design/icons'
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

interface TransactionsTabProps {
  wallets: WalletDto[]
  categories: CategoryDto[]
  transactions: TransactionDto[]
  loading: boolean
  onRefresh: () => Promise<void>
}

export function TransactionsTab({
  wallets,
  categories,
  transactions,
  loading,
  onRefresh,
}: TransactionsTabProps) {
  const { message } = AntApp.useApp()
  const [search, setSearch] = useState('')
  const [typeFilter, setTypeFilter] = useState<TransactionTypeValue | undefined>()
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<TransactionDto | null>(null)

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const filtered = useMemo(() => {
    const keyword = search.trim().toLowerCase()
    return transactions.filter((transaction) => {
      if (typeFilter !== undefined && transaction.type !== typeFilter) return false
      if (!keyword) return true
      return (
        transaction.categoryName.toLowerCase().includes(keyword) ||
        transaction.walletName.toLowerCase().includes(keyword) ||
        (transaction.note ?? '').toLowerCase().includes(keyword)
      )
    })
  }, [transactions, search, typeFilter])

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
    { title: 'Ví', dataIndex: 'walletName', width: 140 },
    { title: 'Ghi chú', dataIndex: 'note', ellipsis: true },
    {
      title: 'Số tiền',
      dataIndex: 'amount',
      align: 'right',
      width: 160,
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
      render: (_: unknown, record) => (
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
        </Space>
      ),
    },
  ]

  return (
    <Card
      title="Sổ giao dịch"
      extra={
        <Space>
          <Input.Search
            allowClear
            placeholder="Tìm theo danh mục, ví, ghi chú"
            style={{ width: 240 }}
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
          <Select
            allowClear
            placeholder="Loại"
            style={{ width: 120 }}
            value={typeFilter}
            onChange={setTypeFilter}
            options={[
              { value: TransactionType.Income, label: 'Thu nhập' },
              { value: TransactionType.Expense, label: 'Chi tiêu' },
            ]}
          />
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
        </Space>
      }
    >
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
        onCancel={() => setOpen(false)}
        onSubmitted={onRefresh}
      />
    </Card>
  )
}
