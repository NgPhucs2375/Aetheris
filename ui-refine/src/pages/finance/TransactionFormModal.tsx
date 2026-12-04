import { useEffect, useState } from 'react'
import {
  Alert,
  App as AntApp,
  Checkbox,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Radio,
  Row,
  Select,
  Switch,
  Typography,
} from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import {
  api,
  formatMoney,
  formatMoneyByCurrency,
  TransactionType,
  type CategoryDto,
  type CreateTransactionPayload,
  type TransactionDto,
  type TransactionTypeValue,
  type VaultDocumentDto,
  type WalletDto,
} from '../../api'

type RecurrenceUnit = 'daily' | 'weekly' | 'monthly' | 'yearly'

const RECURRENCE_UNIT_OPTIONS: { value: RecurrenceUnit; label: string }[] = [
  { value: 'daily', label: 'Ngày' },
  { value: 'weekly', label: 'Tuần' },
  { value: 'monthly', label: 'Tháng' },
  { value: 'yearly', label: 'Năm' },
]

interface TransactionFormModalProps {
  open: boolean
  editing: TransactionDto | null
  wallets: WalletDto[]
  categories: CategoryDto[]
  transactions: TransactionDto[]
  lockedMonth: string | null
  onCancel: () => void
  onSubmitted: () => Promise<void>
}

interface TransactionFormValues {
  type: TransactionTypeValue
  walletId: string
  categoryId: string
  amount: number
  date: Dayjs
  note?: string
  overrideReason?: string
  attachmentDocId?: string
  isRecurring: boolean
  recurrenceUnit?: RecurrenceUnit
  recurrenceInterval?: number
  nextDueDate?: Dayjs
  isAdjustment?: boolean
}

export function TransactionFormModal({
  open,
  editing,
  wallets,
  categories,
  transactions,
  lockedMonth,
  onCancel,
  onSubmitted,
}: TransactionFormModalProps) {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<TransactionFormValues>()
  const [documents, setDocuments] = useState<VaultDocumentDto[]>([])

  useEffect(() => {
    if (!open) return
    api
      .vault()
      .then(setDocuments)
      .catch(() => setDocuments([]))
  }, [open])

  useEffect(() => {
    if (!open) return
    form.resetFields()
    if (editing) {
      form.setFieldsValue({
        type: editing.type,
        walletId: editing.walletId,
        categoryId: editing.categoryId,
        amount: editing.amount,
        date: dayjs(editing.transactionDate),
        note: editing.note ?? undefined,
        attachmentDocId: editing.attachmentDocId ?? undefined,
        isRecurring: editing.isRecurring,
        recurrenceUnit: (editing.recurrenceUnit as RecurrenceUnit) ?? undefined,
        recurrenceInterval: editing.recurrenceInterval ?? 1,
        nextDueDate: editing.nextDueDate ? dayjs(editing.nextDueDate) : undefined,
        isAdjustment: editing.isAdjustment,
      })
    } else {
      form.setFieldsValue({
        type: TransactionType.Expense,
        date: dayjs(),
        isRecurring: false,
        recurrenceInterval: 1,
      } as Partial<TransactionFormValues>)
    }
  }, [open, editing, form])

  const watched = Form.useWatch([], form) as TransactionFormValues | undefined
  const selectedCategory = categories.find((category) => category.id === watched?.categoryId)
  const dateInLockedMonth =
    lockedMonth != null && (watched?.date ?? dayjs()).format('YYYY-MM') === lockedMonth

  let projection: { spent: number; projected: number; limit: number; exceeded: boolean } | null = null
  if (selectedCategory?.monthlyLimit && selectedCategory.monthlyLimit > 0) {
    const spent = transactions
      .filter(
        (transaction) =>
          transaction.type === TransactionType.Expense &&
          transaction.categoryId === selectedCategory.id &&
          transaction.id !== editing?.id,
      )
      .reduce((total, transaction) => total + transaction.amount, 0)
    const projected = spent + Number(watched?.amount ?? 0)
    if (projected >= selectedCategory.monthlyLimit * 0.75) {
      projection = {
        spent,
        projected,
        limit: selectedCategory.monthlyLimit,
        exceeded: projected >= selectedCategory.monthlyLimit,
      }
    }
  }

  const submit = async () => {
    const values = await form.validateFields()
    const noteParts = [
      values.note?.trim(),
      values.overrideReason?.trim()
        ? `Lý do vượt hạn mức: ${values.overrideReason.trim()}`
        : undefined,
    ].filter(Boolean)

    const recurring = values.isRecurring === true
    const payload: CreateTransactionPayload = {
      walletId: values.walletId,
      categoryId: values.categoryId,
      amount: values.amount,
      type: values.type,
      transactionDate: values.date.toISOString(),
      note: noteParts.length > 0 ? noteParts.join(' | ') : undefined,
      attachmentDocId: values.attachmentDocId || undefined,
      isRecurring: recurring,
      recurrenceUnit: recurring ? values.recurrenceUnit : undefined,
      recurrenceInterval: recurring ? values.recurrenceInterval ?? 1 : undefined,
      nextDueDate: recurring && values.nextDueDate ? values.nextDueDate.toISOString() : undefined,
      isAdjustment: values.isAdjustment === true,
    }

    try {
      if (editing) {
        await api.updateTransaction({ ...payload, id: editing.id })
        message.success('Đã cập nhật giao dịch và số dư ví.')
      } else {
        const result = await api.createTransaction(payload)
        if (result.budgetStatus === 3) {
          message.error('Đã ghi giao dịch. Danh mục đã vượt 100% hạn mức tháng!')
        } else if (result.budgetStatus === 2) {
          message.warning('Đã ghi giao dịch. Danh mục đã vượt ngưỡng cảnh báo 75%.')
        } else {
          message.success('Đã ghi giao dịch.')
        }
      }
      onCancel()
      await onSubmitted()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')
    }
  }

  const categoryOptions = (type: TransactionTypeValue) =>
    categories
      .filter((category) => category.type === type)
      .map((category) => ({ value: category.id, label: category.name }))

  const documentOptions = documents.map((doc) => ({ value: doc.id, label: doc.title }))
  if (
    editing?.attachmentDocId &&
    !documentOptions.some((option) => option.value === editing.attachmentDocId)
  ) {
    documentOptions.unshift({
      value: editing.attachmentDocId,
      label: editing.documentTitle ?? editing.attachmentDocId,
    })
  }

  return (
    <Modal
      title={editing ? 'Sửa giao dịch' : 'Thêm giao dịch'}
      open={open}
      onCancel={onCancel}
      onOk={() => submit()}
      okText={editing ? 'Cập nhật' : 'Ghi nhận'}
      cancelText="Hủy"
      width={540}
      forceRender
    >
      <Form form={form} layout="vertical">
        <Form.Item name="type" label="Loại giao dịch">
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
                  <Form.Item name="walletId" label="Ví" rules={[{ required: true, message: 'Chọn ví.' }]}>
                    <Select
                      placeholder="Chọn ví"
                      options={wallets
                        .filter((wallet) => !wallet.isArchived)
                        .map((wallet) => ({ value: wallet.id, label: wallet.name }))}
                    />
                  </Form.Item>
                  {(() => {
                    const wallet = wallets.find((item) => item.id === watched?.walletId)
                    if (!wallet) return null
                    return (
                      <Typography.Text
                        type="secondary"
                        style={{ fontSize: 12, display: 'block', marginTop: -14, marginBottom: 8 }}
                      >
                        Số dư: {formatMoneyByCurrency(wallet.balance, wallet.currency)}
                      </Typography.Text>
                    )
                  })()}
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

        <Form.Item name="attachmentDocId" label="Tài liệu đính kèm">
          <Select
            allowClear
            showSearch
            optionFilterProp="label"
            placeholder="Chọn tài liệu từ Kho tài liệu"
            options={documentOptions}
          />
        </Form.Item>

        <Form.Item name="isRecurring" label="Giao dịch định kỳ" valuePropName="checked">
          <Switch checkedChildren="Bật" unCheckedChildren="Tắt" />
        </Form.Item>

        {watched?.isRecurring && (
          <Row gutter={12}>
            <Col span={8}>
              <Form.Item
                name="recurrenceUnit"
                label="Chu kỳ"
                rules={[{ required: true, message: 'Chọn chu kỳ.' }]}
              >
                <Select placeholder="Chọn chu kỳ" options={RECURRENCE_UNIT_OPTIONS} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="recurrenceInterval" label="Lặp mỗi (lần)">
                <InputNumber min={1} max={60} precision={0} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item
                name="nextDueDate"
                label="Kỳ tiếp theo"
                tooltip="Để trống để hệ thống tự tính"
              >
                <DatePicker
                  style={{ width: '100%' }}
                  format="DD/MM/YYYY"
                  placeholder="Tự động"
                />
              </Form.Item>
            </Col>
          </Row>
        )}

        {dateInLockedMonth && (
          <>
            <Alert
              type="warning"
              showIcon
              style={{ marginBottom: 12 }}
              message={`Tháng ${lockedMonth} đã chốt sổ. Bật "Bút toán điều chỉnh" để ghi — giao dịch sẽ được đánh dấu riêng phục vụ đối chiếu.`}
            />
            <Form.Item name="isAdjustment" valuePropName="checked" style={{ marginBottom: 12 }}>
              <Checkbox>Bút toán điều chỉnh (ghi vào tháng đã chốt sổ)</Checkbox>            </Form.Item>
          </>
        )}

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
  )
}
