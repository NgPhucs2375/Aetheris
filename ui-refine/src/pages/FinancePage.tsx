import { useCallback, useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Alert,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Radio,
  Row,
  Select,
  Space,
  Statistic,
  Table,
  Tag,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import {
  api,
  formatMoney,
  TransactionType,
  type CategoryDto,
  type CreateTransactionPayload,
  type TransactionDto,
  type TransactionTypeValue,
  type WalletDto,
} from '../api'

interface TransactionFormValues {
  type: TransactionTypeValue
  walletId: string
  categoryId: string
  amount: number
  date: Dayjs
  note?: string
  overrideReason?: string
}

export function FinancePage() {
  const { message } = AntApp.useApp()

  const [wallets, setWallets] = useState<WalletDto[]>([])
  const [categories, setCategories] = useState<CategoryDto[]>([])
  const [transactions, setTransactions] = useState<TransactionDto[]>([])
  const [month, setMonth] = useState<Dayjs>(() => dayjs())

  const [walletOpen, setWalletOpen] = useState(false)
  const [walletForm] = Form.useForm<{ name: string; balance: number; currency: string }>()

  const [categoryOpen, setCategoryOpen] = useState(false)
  const [categoryForm] = Form.useForm<{
    name: string
    type: TransactionTypeValue
    monthlyLimit?: number
    colorHex?: string
  }>()

  const [transactionOpen, setTransactionOpen] = useState(false)
  const [transactionSaving, setTransactionSaving] = useState(false)
  const [transactionForm] = Form.useForm<TransactionFormValues>()

  const fail = useCallback(
    (reason: unknown) => message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
    [message],
  )

  const loadAll = useCallback(async (selectedMonth: Dayjs) => {
    const [walletList, categoryList, transactionList] = await Promise.all([
      api.wallets(),
      api.categories(),
      api.transactions(selectedMonth.year(), selectedMonth.month() + 1),
    ])
    setWallets(walletList)
    setCategories(categoryList)
    setTransactions(transactionList)
  }, [])

  useEffect(() => {
    let cancelled = false
    Promise.all([
      api.wallets(),
      api.categories(),
      api.transactions(month.year(), month.month() + 1),
    ])
      .then(([walletList, categoryList, transactionList]) => {
        if (cancelled) return
        setWallets(walletList)
        setCategories(categoryList)
        setTransactions(transactionList)
      })
      .catch((reason) => {
        if (!cancelled) fail(reason)
      })
    return () => {
      cancelled = true
    }
  }, [month, fail])

  const watched = Form.useWatch([], transactionForm) as TransactionFormValues | undefined
  const selectedCategory = categories.find((category) => category.id === watched?.categoryId)
  const projection = useMemo(() => {
    if (!selectedCategory || selectedCategory.monthlyLimit == null || selectedCategory.monthlyLimit <= 0) {
      return null
    }
    const spent = transactions
      .filter(
        (transaction) =>
          transaction.type === TransactionType.Expense &&
          transaction.categoryId === selectedCategory.id,
      )
      .reduce((total, transaction) => total + transaction.amount, 0)
    const amount = Number(watched?.amount ?? 0)
    const projected = spent + amount
    if (projected < selectedCategory.monthlyLimit * 0.75) {
      return null
    }
    return {
      spent,
      projected,
      limit: selectedCategory.monthlyLimit,
      exceeded: projected >= selectedCategory.monthlyLimit,
    }
  }, [selectedCategory, transactions, watched?.amount])

  const income = transactions
    .filter((transaction) => transaction.type === TransactionType.Income)
    .reduce((total, transaction) => total + transaction.amount, 0)
  const expense = transactions
    .filter((transaction) => transaction.type === TransactionType.Expense)
    .reduce((total, transaction) => total + transaction.amount, 0)
  const totalBalance = wallets
    .filter((wallet) => !wallet.isArchived)
    .reduce((total, wallet) => total + wallet.balance, 0)

  const categoryOptions = (type: TransactionTypeValue) =>
    categories
      .filter((category) => category.type === type)
      .map((category) => ({ value: category.id, label: category.name }))

  const submitWallet = async () => {
    const values = await walletForm.validateFields()
    await api.createWallet(values.name.trim(), values.balance ?? 0, values.currency?.trim() || 'VND')
    message.success('Đã thêm ví.')
    setWalletOpen(false)
    walletForm.resetFields()
    await loadAll(month)
  }

  const submitCategory = async () => {
    const values = await categoryForm.validateFields()
    await api.createCategory({
      name: values.name.trim(),
      type: values.type,
      monthlyLimit: values.type === TransactionType.Expense ? values.monthlyLimit : undefined,
      colorHex: values.colorHex?.trim() || undefined,
    })
    message.success('Đã thêm danh mục.')
    setCategoryOpen(false)
    categoryForm.resetFields()
    await loadAll(month)
  }

  const submitTransaction = async () => {
    const values = await transactionForm.validateFields()
    setTransactionSaving(true)
    try {
      const noteParts = [values.note?.trim(), values.overrideReason?.trim()
        ? `Lý do vượt hạn mức: ${values.overrideReason.trim()}`
        : undefined].filter(Boolean)

      const payload: CreateTransactionPayload = {
        walletId: values.walletId,
        categoryId: values.categoryId,
        amount: values.amount,
        type: values.type,
        transactionDate: values.date.toISOString(),
        note: noteParts.length > 0 ? noteParts.join(' | ') : undefined,
      }

      const result = await api.createTransaction(payload)
      if (result.budgetStatus === 3) {
        message.error('Giao dịch đã ghi. Danh mục đã vượt 100% hạn mức tháng!')
      } else if (result.budgetStatus === 2) {
        message.warning('Giao dịch đã ghi. Danh mục đã vượt ngưỡng cảnh báo 75%.')
      } else {
        message.success('Đã ghi giao dịch.')
      }
      setTransactionOpen(false)
      transactionForm.resetFields()
      await loadAll(month)
    } catch (reason) {
      fail(reason)
    } finally {
      setTransactionSaving(false)
    }
  }

  const transactionColumns: TableColumnsType<TransactionDto> = [
    {
      title: 'Thời gian',
      dataIndex: 'transactionDate',
      width: 150,
      render: (value: string) => dayjs(value).format('DD/MM/YYYY HH:mm'),
    },
    {
      title: 'Danh mục',
      dataIndex: 'categoryName',
      render: (_: string, record) => (
        <Space>
          <span
            style={{
              display: 'inline-block',
              width: 10,
              height: 10,
              borderRadius: '50%',
              background: record.categoryColorHex ?? '#8C8C8C',
            }}
          />
          {record.categoryName}
        </Space>
      ),
    },
    { title: 'Ví', dataIndex: 'walletName' },
    { title: 'Ghi chú', dataIndex: 'note', ellipsis: true },
    {
      title: 'Số tiền',
      dataIndex: 'amount',
      align: 'right',
      render: (value: number, record) => (
        <Typography.Text
          strong
          style={{ color: record.type === TransactionType.Income ? '#1F9D55' : '#D64545' }}
        >
          {record.type === TransactionType.Income ? '+' : '-'}
          {formatMoney(value)}
        </Typography.Text>
      ),
    },
  ]

  return (
    <Space direction="vertical" size={24} style={{ width: '100%' }}>
      <Typography.Title level={3} style={{ margin: 0 }}>
        Tài chính
      </Typography.Title>

      <Row gutter={16}>
        <Col span={8}>
          <Card>
            <Statistic title="Tổng thu (tháng)" value={formatMoney(income)} valueStyle={{ color: '#1F9D55' }} />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic title="Tổng chi (tháng)" value={formatMoney(expense)} valueStyle={{ color: '#D64545' }} />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic title="Số dư các ví" value={formatMoney(totalBalance)} />
          </Card>
        </Col>
      </Row>

      <Row gutter={16}>
        <Col span={12}>
          <Card
            title="Ví tiền"
            extra={
              <Button size="small" onClick={() => setWalletOpen(true)}>
                Thêm ví
              </Button>
            }
          >
            <Space direction="vertical" style={{ width: '100%' }} size={8}>
              {wallets.length === 0 && <Typography.Text type="secondary">Chưa có ví.</Typography.Text>}
              {wallets.map((wallet) => (
                <Space key={wallet.id} style={{ width: '100%', justifyContent: 'space-between' }}>
                  <Space>
                    <Typography.Text strong>{wallet.name}</Typography.Text>
                    {wallet.isArchived && <Tag>Đã lưu trữ</Tag>}
                  </Space>
                  <Typography.Text>{formatMoney(wallet.balance)}</Typography.Text>
                </Space>
              ))}
            </Space>
          </Card>
        </Col>
        <Col span={12}>
          <Card
            title="Danh mục"
            extra={
              <Button size="small" onClick={() => setCategoryOpen(true)}>
                Thêm danh mục
              </Button>
            }
          >
            <Space direction="vertical" style={{ width: '100%' }} size={8}>
              {categories.length === 0 && (
                <Typography.Text type="secondary">Chưa có danh mục.</Typography.Text>
              )}
              {categories.map((category) => (
                <Space key={category.id} style={{ width: '100%', justifyContent: 'space-between' }}>
                  <Space>
                    <Tag color={category.colorHex ?? 'default'}>{category.name}</Tag>
                    <Typography.Text type="secondary">
                      {category.type === TransactionType.Income ? 'Thu nhập' : 'Chi tiêu'}
                    </Typography.Text>
                  </Space>
                  {category.monthlyLimit != null && (
                    <Typography.Text type="secondary">
                      Hạn mức {formatMoney(category.monthlyLimit)}
                    </Typography.Text>
                  )}
                </Space>
              ))}
            </Space>
          </Card>
        </Col>
      </Row>

      <Card
        title="Giao dịch"
        extra={
          <Space>
            <DatePicker
              picker="month"
              allowClear={false}
              value={month}
              onChange={(value) => value && setMonth(value)}
            />
            <Button
              type="primary"
              onClick={() => {
                transactionForm.resetFields()
                transactionForm.setFieldsValue({
                  type: TransactionType.Expense,
                  date: dayjs(),
                })
                setTransactionOpen(true)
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
          columns={transactionColumns}
          dataSource={transactions}
          pagination={{ pageSize: 10, hideOnSinglePage: true }}
          locale={{ emptyText: 'Chưa có giao dịch trong tháng.' }}
        />
      </Card>

      <Modal
        title="Thêm ví"
        open={walletOpen}
        onCancel={() => setWalletOpen(false)}
        onOk={() => submitWallet().catch(fail)}
        okText="Lưu"
        cancelText="Hủy"
        destroyOnClose
      >
        <Form form={walletForm} layout="vertical" preserve={false}>
          <Form.Item name="name" label="Tên ví" rules={[{ required: true, message: 'Nhập tên ví.' }]}>
            <Input placeholder="VD: Tiền mặt, Vietcombank" maxLength={100} />
          </Form.Item>
          <Form.Item name="balance" label="Số dư ban đầu" initialValue={0}>
            <InputNumber style={{ width: '100%' }} min={0} step={10000} />
          </Form.Item>
          <Form.Item name="currency" label="Tiền tệ" initialValue="VND">
            <Input maxLength={8} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title="Thêm danh mục"
        open={categoryOpen}
        onCancel={() => setCategoryOpen(false)}
        onOk={() => submitCategory().catch(fail)}
        okText="Lưu"
        cancelText="Hủy"
        destroyOnClose
      >
        <Form form={categoryForm} layout="vertical" preserve={false}>
          <Form.Item name="name" label="Tên danh mục" rules={[{ required: true, message: 'Nhập tên danh mục.' }]}>
            <Input placeholder="VD: Ăn uống, Học tập, Lương" maxLength={100} />
          </Form.Item>
          <Form.Item name="type" label="Loại" initialValue={TransactionType.Expense}>
            <Radio.Group>
              <Radio.Button value={TransactionType.Expense}>Chi tiêu</Radio.Button>
              <Radio.Button value={TransactionType.Income}>Thu nhập</Radio.Button>
            </Radio.Group>
          </Form.Item>
          <Form.Item noStyle shouldUpdate>
            {({ getFieldValue }) =>
              getFieldValue('type') === TransactionType.Expense ? (
                <Form.Item name="monthlyLimit" label="Hạn mức tháng (để trống nếu không giới hạn)">
                  <InputNumber style={{ width: '100%' }} min={0} step={100000} />
                </Form.Item>
              ) : null
            }
          </Form.Item>
          <Form.Item name="colorHex" label="Màu hiển thị">
            <Input placeholder="#1D4ED8" maxLength={9} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title="Thêm giao dịch"
        open={transactionOpen}
        onCancel={() => setTransactionOpen(false)}
        onOk={() => submitTransaction().catch(fail)}
        confirmLoading={transactionSaving}
        okText="Ghi nhận"
        cancelText="Hủy"
        destroyOnClose
        width={520}
      >
        <Form form={transactionForm} layout="vertical" preserve={false}>
          <Form.Item name="type" label="Loại giao dịch" initialValue={TransactionType.Expense}>
            <Radio.Group>
              <Radio.Button value={TransactionType.Expense}>Chi tiêu</Radio.Button>
              <Radio.Button value={TransactionType.Income}>Thu nhập</Radio.Button>
            </Radio.Group>
          </Form.Item>
          <Form.Item noStyle shouldUpdate>
            {({ getFieldValue }) => {
              const type = (getFieldValue('type') ?? TransactionType.Expense) as TransactionTypeValue
              return (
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
                      <Select placeholder="Chọn danh mục" options={categoryOptions(type)} />
                    </Form.Item>
                  </Col>
                </Row>
              )
            }}
          </Form.Item>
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
              <Form.Item name="date" label="Thời điểm" rules={[{ required: true }]}>
                <DatePicker showTime style={{ width: '100%' }} format="DD/MM/YYYY HH:mm" />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="note" label="Ghi chú">
            <Input.TextArea rows={2} maxLength={1000} placeholder="VD: Ăn trưa" />
          </Form.Item>

          {projection && (
            <Alert
              type={projection.exceeded ? 'error' : 'warning'}
              showIcon
              style={{ marginBottom: 16 }}
              message={
                projection.exceeded
                  ? `Vượt hạn mức: ${formatMoney(projection.projected)} / ${formatMoney(projection.limit)} — cần nhập lý do.`
                  : `Chạm ngưỡng 75%: ${formatMoney(projection.projected)} / ${formatMoney(projection.limit)}.`
              }
            />
          )}

          {projection?.exceeded && (
            <Form.Item
              name="overrideReason"
              label="Lý do vượt hạn mức"
              rules={[{ required: true, message: 'Nhập lý do khi vượt hạn mức.' }]}
            >
              <Input.TextArea rows={2} maxLength={300} placeholder="VD: Mua thuốc cho gia đình" />
            </Form.Item>
          )}
        </Form>
      </Modal>
    </Space>
  )
}
