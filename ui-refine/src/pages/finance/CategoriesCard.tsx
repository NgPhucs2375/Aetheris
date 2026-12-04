import { useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  ColorPicker,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Progress,
  Radio,
  Space,
  Tag,
  Typography,
} from 'antd'
import { EditOutlined, PlusOutlined } from '@ant-design/icons'
import {
  api,
  formatMoney,
  TransactionType,
  type CategoryDto,
  type TransactionDto,
  type TransactionTypeValue,
} from '../../api'

interface CategoriesCardProps {
  categories: CategoryDto[]
  transactions: TransactionDto[]
  onRefresh: () => Promise<void>
}

interface CategoryFormValues {
  name: string
  type: TransactionTypeValue
  monthlyLimit?: number
  colorHex?: string
}

export function CategoriesCard({ categories, transactions, onRefresh }: CategoriesCardProps) {
  const { message } = AntApp.useApp()
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<CategoryDto | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<CategoryFormValues>()

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ type: TransactionType.Expense, colorHex: '#6C5CE7' })
    setOpen(true)
  }

  const openEdit = (category: CategoryDto) => {
    setEditing(category)
    form.resetFields()
    form.setFieldsValue({
      name: category.name,
      type: category.type,
      monthlyLimit: category.monthlyLimit ?? undefined,
      colorHex: category.colorHex ?? undefined,
    })
    setOpen(true)
  }

  const submit = async () => {
    const values = await form.validateFields()
    setSaving(true)
    try {
      if (editing) {
        await api.updateCategory({
          id: editing.id,
          name: values.name.trim(),
          monthlyLimit:
            editing.type === TransactionType.Expense ? values.monthlyLimit : undefined,
          colorHex: values.colorHex?.trim() || undefined,
        })
        message.success('Đã cập nhật danh mục.')
      } else {
        await api.createCategory({
          name: values.name.trim(),
          type: values.type,
          monthlyLimit: values.type === TransactionType.Expense ? values.monthlyLimit : undefined,
          colorHex: values.colorHex?.trim() || undefined,
        })
        message.success('Đã thêm danh mục.')
      }
      setOpen(false)
      await onRefresh()
    } catch (reason) {
      fail(reason)
    } finally {
      setSaving(false)
    }
  }

  const spentByCategory = (categoryId: string) =>
    transactions
      .filter(
        (transaction) =>
          transaction.type === TransactionType.Expense && transaction.categoryId === categoryId,
      )
      .reduce((total, transaction) => total + transaction.amount, 0)

  return (
    <Card
      title="Danh mục"
      extra={
        <Button size="small" icon={<PlusOutlined />} onClick={openCreate}>
          Thêm danh mục
        </Button>
      }
      styles={{ body: { minHeight: 168 } }}
    >
      {categories.length === 0 ? (
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description="Chưa có danh mục. Tạo danh mục chi tiêu kèm hạn mức tháng."
        >
          <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
            Thêm danh mục
          </Button>
        </Empty>
      ) : (
        <Space direction="vertical" size={12} style={{ width: '100%' }}>
          {categories.map((category) => {
            const spent = spentByCategory(category.id)
            const limit = category.monthlyLimit
            const percent = limit && limit > 0 ? Math.round((spent / limit) * 100) : null
            return (
              <div key={category.id}>
                <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                  <Space>
                    <span
                      style={{
                        width: 10,
                        height: 10,
                        borderRadius: '50%',
                        background: category.colorHex ?? '#8C8C8C',
                        display: 'inline-block',
                      }}
                    />
                    <Typography.Text strong>{category.name}</Typography.Text>
                    <Tag color={category.type === TransactionType.Income ? 'green' : 'default'}>
                      {category.type === TransactionType.Income ? 'Thu' : 'Chi'}
                    </Tag>
                  </Space>
                  <Space size={8}>
                    {limit ? (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        {formatMoney(spent)} / {formatMoney(limit)}
                      </Typography.Text>
                    ) : (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        {formatMoney(spent)}
                      </Typography.Text>
                    )}
                    <Button
                      type="text"
                      size="small"
                      icon={<EditOutlined />}
                      onClick={() => openEdit(category)}
                    />
                  </Space>
                </Space>
                {percent !== null && (
                  <Progress
                    percent={Math.min(percent, 100)}
                    size="small"
                    showInfo={false}
                    status={percent >= 100 ? 'exception' : 'normal'}
                    strokeColor={
                      percent >= 100 ? '#F04438' : percent >= 75 ? '#F79009' : category.colorHex ?? '#6C5CE7'
                    }
                  />
                )}
              </div>
            )
          })}
        </Space>
      )}

      <Modal
        title={editing ? 'Sửa danh mục' : 'Thêm danh mục'}
        open={open}
        onCancel={() => setOpen(false)}
        onOk={() => submit().catch(fail)}
        confirmLoading={saving}
        okText="Lưu"
        cancelText="Hủy"
        forceRender
      >
        <Form form={form} layout="vertical">
          <Form.Item name="name" label="Tên danh mục" rules={[{ required: true, message: 'Nhập tên danh mục.' }]}>
            <Input placeholder="VD: Ăn uống, Học tập, Lương" maxLength={100} />
          </Form.Item>
          <Form.Item name="type" label="Loại" initialValue={TransactionType.Expense}>
            <Radio.Group disabled={editing !== null}>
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
          <Form.Item
            name="colorHex"
            label="Màu hiển thị"
            getValueFromEvent={(color) => color.toHexString()}
          >
            <ColorPicker showText format="hex" />
          </Form.Item>
        </Form>
      </Modal>
    </Card>
  )
}
