import { useRef, useState, type ComponentRef } from 'react'
import {
  Alert,
  App as AntApp,
  Button,
  Card,
  DatePicker,
  Flex,
  Input,
  InputNumber,
  Segmented,
  Select,
  Typography,
} from 'antd'
import { CheckOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import {
  api,
  formatMoneyByCurrency,
  TransactionType,
  type CategoryDto,
  type TransactionTypeValue,
  type WalletDto,
} from '../../api'

interface QuickEntryRowProps {
  wallets: WalletDto[]
  categories: CategoryDto[]
  lockedMonth: string | null
  onRefresh: () => Promise<void>
}

const moneyFormatter = (value?: number | string) =>
  new Intl.NumberFormat('vi-VN').format(Number(value ?? 0))

const moneyParser = (value?: string) => Number((value ?? '').replace(/[^\d-]/g, ''))

export function QuickEntryRow({ wallets, categories, lockedMonth, onRefresh }: QuickEntryRowProps) {
  const { message } = AntApp.useApp()
  const [type, setType] = useState<TransactionTypeValue>(TransactionType.Expense)
  const [date, setDate] = useState<Dayjs>(() => dayjs())
  const [walletId, setWalletId] = useState<string>()
  const [categoryId, setCategoryId] = useState<string>()
  const [amount, setAmount] = useState<number | null>(null)
  const [note, setNote] = useState('')
  const [saving, setSaving] = useState(false)
  const amountRef = useRef<ComponentRef<typeof InputNumber>>(null)

  const activeWallets = wallets.filter((wallet) => !wallet.isArchived)
  const typeCategories = categories.filter((category) => category.type === type)
  const effectiveWalletId =
    walletId && activeWallets.some((w) => w.id === walletId) ? walletId : activeWallets[0]?.id
  const effectiveCategoryId =
    categoryId && typeCategories.some((c) => c.id === categoryId)
      ? categoryId
      : typeCategories[0]?.id
  const wallet = wallets.find((candidate) => candidate.id === effectiveWalletId)

  const dateInLockedMonth =
    lockedMonth != null && date.format('YYYY-MM') === lockedMonth

  const switchType = (next: TransactionTypeValue) => {
    setType(next)
    const first = categories.find((category) => category.type === next)
    setCategoryId(first?.id)
  }

  const submit = async () => {
    if (dateInLockedMonth) {
      message.error(
        `Tháng ${date.format('MM/YYYY')} đã chốt sổ. Mở lại sổ ở tab Báo cáo để ghi tiếp.`,
      )
      return
    }
    if (!effectiveWalletId || !effectiveCategoryId) {
      message.warning('Chọn ví và danh mục trước.')
      return
    }
    if (!amount || amount <= 0) {
      message.warning('Nhập số tiền lớn hơn 0.')
      amountRef.current?.focus()
      return
    }
    setSaving(true)
    try {
      const result = await api.createTransaction({
        walletId: effectiveWalletId,
        categoryId: effectiveCategoryId,
        amount,
        type,
        transactionDate: date.toISOString(),
        note: note.trim() || undefined,
      })
      const currency = wallet?.currency ?? 'VND'
      if (result.budgetStatus === 3) {
        message.error(
          `Đã ghi. Danh mục vượt 100% hạn mức tháng! Số dư ví: ${formatMoneyByCurrency(
            result.walletBalance,
            currency,
          )}`,
        )
      } else if (result.budgetStatus === 2) {
        message.warning(
          `Đã ghi. Đã chạm ngưỡng cảnh báo 75% hạn mức. Số dư ví: ${formatMoneyByCurrency(
            result.walletBalance,
            currency,
          )}`,
        )
      } else {
        message.success(
          `Đã ghi ${formatMoneyByCurrency(amount, currency)}. Số dư ví: ${formatMoneyByCurrency(
            result.walletBalance,
            currency,
          )}`,
        )
      }
      setAmount(null)
      setNote('')
      await onRefresh()
      amountRef.current?.focus()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')
    } finally {
      setSaving(false)
    }
  }

  const disabled = activeWallets.length === 0 || categories.length === 0 || dateInLockedMonth

  return (
    <Card
      size="small"
      title="Nhập nhanh"
      extra={
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Nhập như Excel: gõ xong bấm Enter, dòng tự xóa để nhập tiếp
        </Typography.Text>
      }
    >
      {dateInLockedMonth && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 8 }}
          message={`Tháng ${date.format('MM/YYYY')} đã chốt sổ — nhập nhanh bị tắt. Mở lại sổ ở tab Báo cáo, hoặc đổi ngày sang tháng khác.`}
        />
      )}
      <Flex wrap gap={8} align="center">
        <Segmented
          value={type}
          onChange={(value) => switchType(value as TransactionTypeValue)}
          options={[
            { label: 'Chi tiêu', value: TransactionType.Expense },
            { label: 'Thu nhập', value: TransactionType.Income },
          ]}
          disabled={disabled || saving}
        />
        <DatePicker
          value={date}
          onChange={(value) => value && setDate(value)}
          allowClear={false}
          format="DD/MM/YYYY"
          style={{ width: 128 }}
          disabled={disabled || saving}
        />
        <Select
          value={effectiveWalletId}
          onChange={setWalletId}
          options={activeWallets.map((candidate) => ({
            value: candidate.id,
            label: candidate.name,
          }))}
          style={{ minWidth: 150 }}
          placeholder="Ví"
          disabled={disabled || saving}
        />
        <Select
          value={effectiveCategoryId}
          onChange={setCategoryId}
          options={typeCategories.map((category) => ({
            value: category.id,
            label: category.name,
          }))}
          style={{ minWidth: 130 }}
          placeholder="Danh mục"
          disabled={disabled || saving}
        />
        <InputNumber
          ref={amountRef}
          value={amount}
          onChange={setAmount}
          formatter={moneyFormatter}
          parser={moneyParser}
          min={0}
          precision={0}
          step={1000}
          controls={false}
          placeholder="Số tiền"
          style={{ width: 180 }}
          disabled={disabled || saving}
          onPressEnter={() => submit()}
        />
        <Input
          value={note}
          onChange={(event) => setNote(event.target.value)}
          placeholder="Ghi chú (tùy chọn)"
          style={{ flex: '1 1 160px', minWidth: 140 }}
          disabled={disabled || saving}
          onPressEnter={() => submit()}
        />
        <Button
          type="primary"
          icon={<CheckOutlined />}
          loading={saving}
          disabled={disabled}
          onClick={() => submit()}
        >
          Lưu
        </Button>
      </Flex>
    </Card>
  )
}
