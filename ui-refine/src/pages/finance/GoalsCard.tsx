import { useCallback, useEffect, useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Col,
  DatePicker,
  Empty,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Progress,
  Radio,
  Row,
  Space,
  Typography,
} from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { api, formatMoney, type GoalDto, type GoalPayload } from '../../api'

interface GoalFormValues {
  name: string
  targetAmount: number
  currentAmount?: number
  deadline?: Dayjs
}

interface GoalContributionFormValues {
  amount: number
  direction: 'add' | 'withdraw'
}

const moneyFormatter = (value?: number | string) =>
  `${value ?? ''}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')
const moneyParser = (value?: string) => Number(value?.replace(/\./g, '') ?? 0)

export function GoalsCard() {
  const { message } = AntApp.useApp()
  const [goals, setGoals] = useState<GoalDto[]>([])
  const [loading, setLoading] = useState(true)
  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<GoalDto | null>(null)
  const [moneyGoal, setMoneyGoal] = useState<GoalDto | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<GoalFormValues>()
  const [moneyForm] = Form.useForm<GoalContributionFormValues>()

  const fail = useCallback(
    (reason: unknown) => message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
    [message],
  )

  const load = useCallback(async () => {
    setGoals(await api.goals())
  }, [])

  useEffect(() => {
    api
      .goals()
      .then(setGoals)
      .catch(fail)
      .finally(() => setLoading(false))
  }, [fail])

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    setFormOpen(true)
  }

  const openEdit = (goal: GoalDto) => {
    setEditing(goal)
    form.resetFields()
    form.setFieldsValue({
      name: goal.name,
      targetAmount: goal.targetAmount,
      deadline: goal.deadline ? dayjs(goal.deadline) : undefined,
    })
    setFormOpen(true)
  }

  const openMoney = (goal: GoalDto) => {
    moneyForm.resetFields()
    moneyForm.setFieldsValue({ amount: 0, direction: 'add' })
    setMoneyGoal(goal)
  }

  const submitGoal = async () => {
    const values = await form.validateFields()
    const payload: GoalPayload = {
      name: values.name.trim(),
      targetAmount: values.targetAmount,
      currentAmount: editing ? editing.currentAmount : values.currentAmount ?? 0,
      deadline: values.deadline ? values.deadline.toISOString() : undefined,
    }
    setSaving(true)
    try {
      if (editing) {
        await api.updateGoal(editing.id, payload)
        message.success('Đã cập nhật mục tiêu.')
      } else {
        await api.createGoal(payload)
        message.success('Đã tạo mục tiêu.')
      }
      setFormOpen(false)
      await load()
    } catch (reason) {
      fail(reason)
    } finally {
      setSaving(false)
    }
  }

  const submitMoney = async () => {
    if (!moneyGoal) return
    const values = await moneyForm.validateFields()
    setSaving(true)
    try {
      await api.contributeGoal(
        moneyGoal.id,
        values.direction === 'withdraw' ? -values.amount : values.amount,
      )
      message.success(values.direction === 'withdraw' ? 'Đã rút khỏi mục tiêu.' : 'Đã ghi nhận khoản góp.')
      setMoneyGoal(null)
      await load()
    } catch (reason) {
      fail(reason)
    } finally {
      setSaving(false)
    }
  }

  const remove = async (goal: GoalDto) => {
    try {
      await api.deleteGoal(goal.id)
      message.success('Đã xóa mục tiêu.')
      await load()
    } catch (reason) {
      fail(reason)
    }
  }

  return (
    <Card
      title="Mục tiêu tiết kiệm"
      extra={
        <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
          Tạo mục tiêu
        </Button>
      }
    >
      {goals.length === 0 ? (
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description="Chưa có mục tiêu tiết kiệm nào. Tạo mục tiêu để theo dõi tiến độ tích lũy."
        >
          <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
            Tạo mục tiêu
          </Button>
        </Empty>
      ) : (
        <Row gutter={[16, 16]}>
          {goals.map((goal) => {
            const percent =
              goal.targetAmount > 0
                ? Math.min(100, Math.round((goal.currentAmount / goal.targetAmount) * 100))
                : 0
            const done = goal.currentAmount >= goal.targetAmount
            const overdue =
              goal.deadline !== null &&
              !done &&
              dayjs(goal.deadline).isBefore(dayjs().startOf('day'), 'day')
            return (
              <Col xs={24} sm={12} key={goal.id}>
                <Card size="small" loading={loading} styles={{ body: { padding: 14 } }}>
                  <Space direction="vertical" size={10} style={{ width: '100%' }}>
                    <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                      <Typography.Text strong ellipsis style={{ maxWidth: 260 }}>
                        {goal.name}
                      </Typography.Text>
                      <Space size={2}>
                        <Button
                          type="text"
                          size="small"
                          icon={<EditOutlined />}
                          aria-label={`Sửa mục tiêu ${goal.name}`}
                          onClick={() => openEdit(goal)}
                        />
                        <Popconfirm
                          title="Xóa mục tiêu?"
                          okText="Xóa"
                          cancelText="Hủy"
                          okButtonProps={{ danger: true }}
                          onConfirm={() => remove(goal)}
                        >
                          <Button
                            type="text"
                            size="small"
                            danger
                            icon={<DeleteOutlined />}
                            aria-label={`Xóa mục tiêu ${goal.name}`}
                          />
                        </Popconfirm>
                      </Space>
                    </Space>
                    <Progress
                      percent={percent}
                      status={done ? 'success' : 'active'}
                      format={() =>
                        `${formatMoney(goal.currentAmount)} / ${formatMoney(goal.targetAmount)}`
                      }
                    />
                    <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                      {goal.deadline ? (
                        <Typography.Text
                          type={overdue ? 'danger' : 'secondary'}
                          style={{ fontSize: 12 }}
                        >
                          Hạn: {dayjs(goal.deadline).format('DD/MM/YYYY')}
                          {overdue ? ' (đã quá hạn)' : ''}
                        </Typography.Text>
                      ) : (
                        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                          Không đặt hạn
                        </Typography.Text>
                      )}
                      <Button size="small" onClick={() => openMoney(goal)}>
                        Góp / rút tiền
                      </Button>
                    </Space>
                  </Space>
                </Card>
              </Col>
            )
          })}
        </Row>
      )}

      <Modal
        title={editing ? 'Sửa mục tiêu' : 'Tạo mục tiêu'}
        open={formOpen}
        onCancel={() => setFormOpen(false)}
        onOk={() => submitGoal().catch(fail)}
        confirmLoading={saving}
        okText="Lưu"
        cancelText="Hủy"
        forceRender
      >
        <Form form={form} layout="vertical">
          <Form.Item
            name="name"
            label="Tên mục tiêu"
            rules={[{ required: true, message: 'Nhập tên mục tiêu.' }]}
          >
            <Input placeholder="VD: Mua laptop mới" maxLength={200} />
          </Form.Item>
          <Form.Item
            name="targetAmount"
            label="Số tiền mục tiêu"
            rules={[{ required: true, message: 'Nhập số tiền mục tiêu.' }]}
          >
            <InputNumber
              style={{ width: '100%' }}
              min={1}
              step={1000000}
              formatter={moneyFormatter}
              parser={moneyParser}
            />
          </Form.Item>
          {!editing && (
            <Form.Item name="currentAmount" label="Đã tích lũy (để trống = 0)">
              <InputNumber
                style={{ width: '100%' }}
                min={0}
                step={100000}
                formatter={moneyFormatter}
                parser={moneyParser}
              />
            </Form.Item>
          )}
          <Form.Item name="deadline" label="Hạn hoàn thành">
            <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title="Góp hoặc rút khỏi mục tiêu"
        open={moneyGoal !== null}
        onCancel={() => setMoneyGoal(null)}
        onOk={() => submitMoney().catch(fail)}
        confirmLoading={saving}
        okText="Lưu"
        cancelText="Hủy"
        forceRender
      >
        <Form form={moneyForm} layout="vertical">
          <Typography.Paragraph type="secondary" style={{ marginBottom: 12 }}>
            Mục tiêu: {moneyGoal?.name ?? ''}. Thao tác này cập nhật tiến độ mục tiêu, không tạo giao dịch và không thay đổi số dư ví.
          </Typography.Paragraph>
          <Form.Item
            name="direction"
            label="Thao tác"
            rules={[{ required: true }]}
          >
            <Radio.Group>
              <Radio.Button value="add">Góp thêm</Radio.Button>
              <Radio.Button value="withdraw">Rút lại</Radio.Button>
            </Radio.Group>
          </Form.Item>
          <Form.Item
            name="amount"
            label="Số tiền"
            rules={[{ required: true, message: 'Nhập số tiền.' }]}
          >
            <InputNumber
              style={{ width: '100%' }}
              min={1}
              step={100000}
              formatter={moneyFormatter}
              parser={moneyParser}
            />
          </Form.Item>
        </Form>
      </Modal>
    </Card>
  )
}
