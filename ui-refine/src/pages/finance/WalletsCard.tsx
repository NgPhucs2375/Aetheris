import { useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Col,
  Dropdown,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Space,
  Typography,
} from 'antd'
import { MoreOutlined, PlusOutlined } from '@ant-design/icons'
import { api, formatMoney, type WalletDto } from '../../api'

interface WalletsCardProps {
  wallets: WalletDto[]
  onRefresh: () => Promise<void>
}

interface WalletFormValues {
  name: string
  currency: string
  balance?: number
}

export function WalletsCard({ wallets, onRefresh }: WalletsCardProps) {
  const { message } = AntApp.useApp()
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<WalletDto | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<WalletFormValues>()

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
        await api.updateWallet(editing.id, values.name.trim(), values.currency.trim())
        message.success('Đã cập nhật ví.')
      } else {
        await api.createWallet(values.name.trim(), values.balance ?? 0, values.currency.trim())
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

  return (
    <Card
      title="Ví tiền"
      extra={
        <Button size="small" icon={<PlusOutlined />} onClick={openCreate}>
          Thêm ví
        </Button>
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
          {wallets.map((wallet) => (
            <Col span={12} key={wallet.id}>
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
                        background: wallet.isArchived ? '#F0F0F5' : '#EFEBFF',
                        color: wallet.isArchived ? '#8C8C8C' : '#4B3FBF',
                        display: 'flex',
                        alignItems: 'center',
                        justifyContent: 'center',
                        fontWeight: 600,
                      }}
                    >
                      {wallet.name.charAt(0).toUpperCase()}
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
                      ],
                      onClick: ({ key }) => {
                        if (key === 'edit') openEdit(wallet)
                        else toggleArchive(wallet).catch(fail)
                      },
                    }}
                  >
                    <Button type="text" size="small" icon={<MoreOutlined />} />
                  </Dropdown>
                </Space>
                <Typography.Title level={5} style={{ margin: '10px 0 0' }}>
                  {formatMoney(wallet.balance)}
                </Typography.Title>
              </Card>
            </Col>
          ))}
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
            <Input placeholder="VD: Tiền mặt, Vietcombank" maxLength={100} />
          </Form.Item>
          {!editing && (
            <Form.Item name="balance" label="Số dư ban đầu">
              <InputNumber style={{ width: '100%' }} min={0} step={10000} />
            </Form.Item>
          )}
          <Form.Item name="currency" label="Tiền tệ" rules={[{ required: true }]}>
            <Input maxLength={8} />
          </Form.Item>
        </Form>
      </Modal>
    </Card>
  )
}
