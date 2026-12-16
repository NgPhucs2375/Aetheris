import { useEffect, useState } from 'react'
import {
  App as AntApp,
  Alert,
  Button,
  Card,
  ColorPicker,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Progress,
  Radio,
  Space,
  Tag,
  Typography,
} from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined } from '@ant-design/icons'
import {
  api,
  formatMoney,
  TransactionType,
  type CategoryDto,
  type CategorySpendingDto,
  type TransactionTypeValue,
} from '../../api'

interface CategoriesCardProps {
  categories: CategoryDto[]
  year: number
  month: number
  onRefresh: () => Promise<void>
}

interface CategoryFormValues {
  name: string
  type: TransactionTypeValue
  monthlyLimit?: number
  colorHex?: string
}

export function CategoriesCard({ categories, year, month, onRefresh }: CategoriesCardProps) {
  const { message } = AntApp.useApp()
  const [spending, setSpending] = useState<CategorySpendingDto[]>([])
  const [spendingError, setSpendingError] = useState<string | null>(null)
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<CategoryDto | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<CategoryFormValues>()

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  useEffect(() => {
    api.categorySpending(year, month)
      .then((result) => {
        setSpending(result)
        setSpendingError(null)
      })
      .catch((reason: unknown) => {
        const text = reason instanceof Error ? reason.message : 'Không tải được số liệu danh mục.'
        setSpendingError(text)
        message.error(text)
      })
  }, [year, month, message])

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ type: TransactionType.Expense, colorHex: '#1D4ED8' })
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

  const spendingByCategory = new Map(spending.map((item) => [item.categoryId, item]))

  const remove = async (category: CategoryDto) => {
    try {
      await api.deleteCategory(category.id)
      message.success('Đã xóa danh mục.')
      await onRefresh()
    } catch (reason) {
      fail(reason)
    }
  }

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
      {spendingError && (
        <Alert
          type="error"
          showIcon
          message="Không tải được số liệu chi tiêu đã quy đổi sang VND"
          description={spendingError}
          style={{ marginBottom: 12 }}
        />
      )}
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
            const spent = category.type === TransactionType.Expense
              ? spendingError
                ? null
                : spendingByCategory.get(category.id)?.actualSpent ?? 0
              : null
            const limit = category.monthlyLimit
            const percent = limit && limit > 0 && spent !== null ? Math.round((spent / limit) * 100) : null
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
                    {spent !== null && limit ? (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        {formatMoney(spent)} / {formatMoney(limit)}
                      </Typography.Text>
                    ) : spent !== null ? (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        {formatMoney(spent)}
                      </Typography.Text>
                    ) : (
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        {spendingError && category.type === TransactionType.Expense
                          ? 'Không có số liệu'
                          : 'Không áp dụng hạn mức'}
                      </Typography.Text>
                    )}
                    <Button
                      type="text"
                      size="small"
                      aria-label={`Sửa danh mục ${category.name}`}
                      icon={<EditOutlined />}
                      onClick={() => openEdit(category)}
                    />
                    <Popconfirm
                      title={`Xóa danh mục "${category.name}"?`}
                      description="Chỉ danh mục chưa được dùng trong giao dịch hoặc mẫu mới xóa được."
                      okText="Xóa"
                      cancelText="Hủy"
                      okButtonProps={{ danger: true }}
                      onConfirm={() => remove(category)}
                    >
                      <Button
                        type="text"
                        size="small"
                        danger
                        aria-label={`Xóa danh mục ${category.name}`}
                        icon={<DeleteOutlined />}
                      />
                    </Popconfirm>
                  </Space>
                </Space>
                {percent !== null && (
                  <Progress
                    percent={Math.min(percent, 100)}
                    size="small"
                    showInfo={false}
                    status={percent >= 100 ? 'exception' : 'normal'}
                    strokeColor={
                      percent >= 100 ? '#F04438' : percent >= 75 ? '#F79009' : category.colorHex ?? '#1D4ED8'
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
