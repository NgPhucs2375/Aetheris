import { useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Col,
  DatePicker,
  Dropdown,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
  Typography,
} from 'antd'
import { MoreOutlined, PlusOutlined } from '@ant-design/icons'
import {
  api,
  CURRENCY_OPTIONS,
  formatMoneyByCurrency,
  type WalletDto,
} from '../../api'
import dayjs, { type Dayjs } from 'dayjs'
import { findBankBrand } from './bankBrands'

interface WalletsCardProps {
  wallets: WalletDto[]
  onRefresh: () => Promise<void>
}

interface WalletFormValues {
  name: string
  currency: string
  balance?: number
}

interface TransferFormValues {
  sourceWalletId: string
  destinationWalletId: string
  amount: number
  exchangeRate?: number
  transactionDate?: Dayjs
  note?: string
}

interface AdjustmentFormValues {
  walletId: string
  actualBalance: number
  note?: string
}

const inputFormatter = (value: number | undefined) =>
  `${new Intl.NumberFormat('vi-VN').format(value ?? 0)}`

const inputParser = (display: string | undefined) =>
  Number(display?.replace(/\./g, '').replace(/,/g, '.') ?? 0)

export function WalletsCard({ wallets, onRefresh }: WalletsCardProps) {
  const { message, modal } = AntApp.useApp()
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<WalletDto | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<WalletFormValues>()
  const [action, setAction] = useState<'transfer' | 'adjust' | null>(null)
  const [transferForm] = Form.useForm<TransferFormValues>()
  const [adjustmentForm] = Form.useForm<AdjustmentFormValues>()
  const sourceWalletId = Form.useWatch('sourceWalletId', transferForm)
  const selectedSource = wallets.find((wallet) => wallet.id === sourceWalletId)
  const watchedCurrency = Form.useWatch('currency', form) ?? 'VND'

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ currency: 'VND', balance: 0 })
    setOpen(true)
  }

  const openEdit = (wallet: WalletDto) => {
    setEditing(wallet)
    form.resetFields()
    form.setFieldsValue({ name: wallet.name, currency: wallet.currency })
    setOpen(true)
  }

  const submit = async () => {
    const values = await form.validateFields()
    setSaving(true)
    try {
      if (editing) {
        await api.updateWallet(editing.id, values.name.trim(), values.currency)
        message.success('Đã cập nhật ví.')
      } else {
        await api.createWallet(values.name.trim(), values.balance ?? 0, values.currency)
        message.success('Đã thêm ví.')
      }
      setOpen(false)
      await onRefresh()
    } catch (reason) {
      fail(reason)
    } finally {
      setSaving(false)
    }
  }

  const toggleArchive = async (wallet: WalletDto) => {
    try {
      await api.archiveWallet(wallet.id, !wallet.isArchived)
      message.success(wallet.isArchived ? 'Đã khôi phục ví.' : 'Đã lưu trữ ví.')
      await onRefresh()
    } catch (reason) {
      fail(reason)
    }
  }

  const confirmDelete = (wallet: WalletDto) => {
    modal.confirm({
      title: `Xóa ví "${wallet.name}"?`,
      content:
        'Chỉ xóa được ví chưa có giao dịch nào. Ví đã dùng để ghi thu chi thì hãy chọn "Lưu trữ" để ẩn đi.',
      okText: 'Xóa',
      okButtonProps: { danger: true },
      cancelText: 'Hủy',
      onOk: async () => {
        try {
          await api.deleteWallet(wallet.id)
          message.success('Đã xóa ví.')
          await onRefresh()
        } catch (reason) {
          fail(reason)
          throw reason
        }
      },
    })
  }

  const openAction = (nextAction: 'transfer' | 'adjust') => {
    setAction(nextAction)
    transferForm.resetFields()
    adjustmentForm.resetFields()
    const activeWallets = wallets.filter((wallet) => !wallet.isArchived)
    if (nextAction === 'transfer') {
      transferForm.setFieldsValue({
        sourceWalletId: activeWallets[0]?.id,
        destinationWalletId: activeWallets[1]?.id,
        transactionDate: dayjs(),
      })
    } else {
      adjustmentForm.setFieldsValue({
        walletId: activeWallets[0]?.id,
        actualBalance: activeWallets[0]?.balance ?? 0,
      })
    }
  }

  const submitAction = async () => {
    setSaving(true)
    try {
      if (action === 'transfer') {
        const values = await transferForm.validateFields()
        await api.transferBetweenWallets({
          sourceWalletId: values.sourceWalletId,
          destinationWalletId: values.destinationWalletId,
          amount: values.amount,
          exchangeRate: values.exchangeRate,
          transactionDate: values.transactionDate?.toISOString(),
          note: values.note?.trim() || undefined,
        })
        message.success('Đã ghi nhận chuyển tiền giữa hai ví.')
      } else if (action === 'adjust') {
        const values = await adjustmentForm.validateFields()
        await api.adjustWalletBalance(
          values.walletId,
          values.actualBalance,
          values.note?.trim() || undefined,
        )
        message.success('Đã đối soát số dư ví.')
      }
      setAction(null)
      await onRefresh()
    } catch (reason) {
      fail(reason)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Card
      title="Ví tiền"
      extra={
        <Space wrap>
          <Button size="small" onClick={() => openAction('transfer')}>
            Chuyển tiền
          </Button>
          <Button size="small" onClick={() => openAction('adjust')}>
            Đối soát
          </Button>
          <Button size="small" icon={<PlusOutlined />} onClick={openCreate}>
            Thêm ví
          </Button>
        </Space>
      }
      styles={{ body: { minHeight: 168 } }}
    >
      {wallets.length === 0 ? (
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description="Chưa có ví nào. Thêm ví để bắt đầu ghi thu chi."
        >
          <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
            Thêm ví đầu tiên
          </Button>
        </Empty>
      ) : (
        <Row gutter={[12, 12]}>
          {wallets.map((wallet) => {
            const brand = findBankBrand(wallet.name)
            const avatarText = brand ? brand.short : wallet.name.charAt(0).toUpperCase()
            const avatarBackground = wallet.isArchived
              ? '#F0F0F5'
              : (brand?.background ?? '#EFF6FF')
            const avatarColor = wallet.isArchived ? '#8C8C8C' : (brand?.color ?? '#1E40AF')
            return (
              <Col xs={24} sm={12} key={wallet.id}>
                <Card
                  size="small"
                  styles={{ body: { padding: 14 } }}
                  style={{ borderColor: wallet.isArchived ? '#F0F0F5' : undefined }}
                >
                  <Space style={{ width: '100%', justifyContent: 'space-between' }} align="start">
                    <Space align="center" size={10}>
                      <div
                        style={{
                          width: 32,
                          height: 32,
                          borderRadius: 10,
                          background: avatarBackground,
                          color: avatarColor,
                          display: 'flex',
                          alignItems: 'center',
                          justifyContent: 'center',
                          fontWeight: 700,
                          fontSize: brand ? 11 : 14,
                        }}
                        title={brand ? wallet.name : undefined}
                      >
                        {avatarText}
                      </div>
                      <Space direction="vertical" size={0}>
                        <Typography.Text strong>{wallet.name}</Typography.Text>
                        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                          {wallet.currency}
                          {wallet.isArchived ? ' · Đã lưu trữ' : ''}
                        </Typography.Text>
                      </Space>
                    </Space>
                    <Dropdown
                      trigger={['click']}
                      menu={{
                        items: [
                          { key: 'edit', label: 'Sửa ví' },
                          {
                            key: 'archive',
                            label: wallet.isArchived ? 'Khôi phục' : 'Lưu trữ',
                          },
                          { key: 'delete', label: 'Xóa ví', danger: true },
                        ],
                        onClick: ({ key }) => {
                          if (key === 'edit') openEdit(wallet)
                          else if (key === 'delete') confirmDelete(wallet)
                          else toggleArchive(wallet).catch(fail)
                        },
                      }}
                    >
                      <Button
                        type="text"
                        size="small"
                        icon={<MoreOutlined />}
                        aria-label={`Tùy chọn ví ${wallet.name}`}
                      />
                    </Dropdown>
                  </Space>
                  <Typography.Title level={5} style={{ margin: '10px 0 0' }}>
                    {formatMoneyByCurrency(wallet.balance, wallet.currency)}
                  </Typography.Title>
                </Card>
              </Col>
            )
          })}
        </Row>
      )}

      <Modal
        title={editing ? 'Sửa ví' : 'Thêm ví'}
        open={open}
        onCancel={() => setOpen(false)}
        onOk={() => submit().catch(fail)}
        confirmLoading={saving}
        okText="Lưu"
        cancelText="Hủy"
        forceRender
      >
        <Form form={form} layout="vertical">
          <Form.Item name="name" label="Tên ví" rules={[{ required: true, message: 'Nhập tên ví.' }]}>
            <Input placeholder="VD: Tiền mặt, ACB, Vietcombank" maxLength={100} />
          </Form.Item>
          <Form.Item name="currency" label="Tiền tệ" rules={[{ required: true }]}>
            <Select options={CURRENCY_OPTIONS} showSearch optionFilterProp="label" />
          </Form.Item>
          {!editing && (
            <Form.Item
              name="balance"
              label={`Số dư ban đầu (${watchedCurrency})`}
            >
              <InputNumber
                style={{ width: '100%' }}
                min={0}
                step={watchedCurrency === 'VND' ? 10000 : 1}
                precision={watchedCurrency === 'VND' ? 0 : 2}
                formatter={inputFormatter}
                parser={inputParser}
              />
            </Form.Item>
          )}
        </Form>
      </Modal>
      <Modal
        title={action === 'transfer' ? 'Chuyển tiền giữa các ví' : 'Đối soát số dư ví'}
        open={action !== null}
        onCancel={() => !saving && setAction(null)}
        onOk={() => submitAction()}
        confirmLoading={saving}
        okText={action === 'transfer' ? 'Ghi nhận chuyển tiền' : 'Lưu điều chỉnh'}
        cancelText="Hủy"
        forceRender
      >
        {action === 'transfer' ? (
          <Form form={transferForm} layout="vertical">
            <Form.Item name="sourceWalletId" label="Ví nguồn" rules={[{ required: true }]}>
              <Select
                options={wallets.filter((wallet) => !wallet.isArchived).map((wallet) => ({
                  value: wallet.id,
                  label: `${wallet.name} · ${wallet.currency}`,
                }))}
              />
            </Form.Item>
            <Form.Item
              name="destinationWalletId"
              label="Ví nhận"
              rules={[
                { required: true, message: 'Chọn ví nhận.' },
                ({ getFieldValue }) => ({
                  validator(_, value: string | undefined) {
                    if (!value || value !== getFieldValue('sourceWalletId')) return Promise.resolve()
                    return Promise.reject(new Error('Ví nhận phải khác ví nguồn.'))
                  },
                }),
              ]}
            >
              <Select
                options={wallets.filter((wallet) => !wallet.isArchived).map((wallet) => ({
                  value: wallet.id,
                  label: `${wallet.name} · ${wallet.currency}`,
                }))}
              />
            </Form.Item>
            <Form.Item name="amount" label={`Số tiền (${selectedSource?.currency ?? 'VND'})`} rules={[{ required: true }]}>
              <InputNumber style={{ width: '100%' }} min={0.01} precision={2} />
            </Form.Item>
            <Form.Item
              noStyle
              shouldUpdate={(previous, current) =>
                previous.destinationWalletId !== current.destinationWalletId ||
                previous.sourceWalletId !== current.sourceWalletId
              }
            >
              {({ getFieldValue }) => {
                const destination = wallets.find((wallet) => wallet.id === getFieldValue('destinationWalletId'))
                const source = wallets.find((wallet) => wallet.id === getFieldValue('sourceWalletId'))
                return source && destination && source.currency !== destination.currency ? (
                  <Form.Item
                    name="exchangeRate"
                    label={`Tỷ giá (${source.currency} → ${destination.currency})`}
                    rules={[{ required: true, message: 'Nhập tỷ giá quy đổi.' }]}
                  >
                    <InputNumber style={{ width: '100%' }} min={0.000001} precision={6} />
                  </Form.Item>
                ) : null
              }}
            </Form.Item>
            <Form.Item name="transactionDate" label="Ngày ghi nhận">
              <DatePicker style={{ width: '100%' }} />
            </Form.Item>
            <Form.Item name="note" label="Ghi chú">
              <Input maxLength={500} />
            </Form.Item>
          </Form>
        ) : (
          <Form form={adjustmentForm} layout="vertical">
            <Form.Item name="walletId" label="Ví" rules={[{ required: true }]}>
              <Select
                options={wallets.filter((wallet) => !wallet.isArchived).map((wallet) => ({
                  value: wallet.id,
                  label: `${wallet.name} · ${wallet.currency}`,
                }))}
                onChange={(id: string) => {
                  const wallet = wallets.find((item) => item.id === id)
                  if (wallet) adjustmentForm.setFieldValue('actualBalance', wallet.balance)
                }}
              />
            </Form.Item>
            <Form.Item name="actualBalance" label="Số dư thực tế" rules={[{ required: true }]}>
              <InputNumber style={{ width: '100%' }} min={0} precision={2} />
            </Form.Item>
            <Form.Item name="note" label="Ghi chú đối soát">
              <Input maxLength={500} placeholder="VD: Đối chiếu sao kê ngày hôm nay" />
            </Form.Item>
            <Typography.Text type="secondary">
              Chênh lệch được ghi thành giao dịch điều chỉnh để giữ lịch sử sổ cái.
            </Typography.Text>
          </Form>
        )}
      </Modal>
    </Card>
  )
}
