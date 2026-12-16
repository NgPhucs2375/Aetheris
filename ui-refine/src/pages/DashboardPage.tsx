import { useEffect, useMemo, useState } from 'react'
import { Alert, Button, Card, Col, Empty, Progress, Row, Skeleton, Space, Statistic, Tag, Typography } from 'antd'
import {
  ArrowDownOutlined,
  ArrowUpOutlined,
  CalendarOutlined,
  FileProtectOutlined,
  WalletOutlined,
} from '@ant-design/icons'
import dayjs from 'dayjs'
import { api, formatMoney, type DashboardFocusDto, type DashboardSummaryDto, type TaskDto, type TransactionDto, type UpcomingBillDto, TransactionType, TaskStatusColor, TaskStatusLabel } from '../api'
import { PageHeader } from '../components/PageHeader'
import type { PageKey } from '../App'

interface DashboardPageProps {
  onNavigate: (page: PageKey) => void
}

export function DashboardPage({ onNavigate }: DashboardPageProps) {
  const [summary, setSummary] = useState<DashboardSummaryDto | null>(null)
  const [focus, setFocus] = useState<DashboardFocusDto | null>(null)
  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [transactions, setTransactions] = useState<TransactionDto[]>([])
  const [bills, setBills] = useState<UpcomingBillDto[]>([])
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const now = dayjs()
    Promise.all([
      api.dashboard(),
      api.dashboardFocus(),
      api.tasks(),
      api.transactions(now.year(), now.month() + 1),
      api.upcomingBills(14),
    ])
      .then(([summaryData, focusData, taskData, transactionData, billData]) => {
        setSummary(summaryData)
        setFocus(focusData)
        setTasks(taskData)
        setTransactions(transactionData)
        setBills(billData)
      })
      .catch((reason: unknown) =>
        setError(reason instanceof Error ? reason.message : 'Không tải được tổng quan.'),
      )
  }, [])

  const alerts = (summary?.budgetAlerts ?? []).filter((alert) => alert.status >= 2)
  const upcoming = useMemo(
    () =>
      tasks
        .filter((task) => task.scheduledStart && (task.status === 2 || task.status === 3))
        .sort((left, right) => dayjs(left.scheduledStart!).valueOf() - dayjs(right.scheduledStart!).valueOf())
        .slice(0, 4),
    [tasks],
  )
  const attention = useMemo(
    () => tasks.filter((task) => task.status === 5 || task.status === 1).slice(0, 4),
    [tasks],
  )

  if (!summary && !error) {
    return (
      <Space direction="vertical" size={20} style={{ width: '100%' }}>
        <PageHeader
          title="Tổng quan"
          subtitle="Toàn cảnh tài chính, kho tài liệu và lịch làm việc của bạn"
        />
        <Card>
          <Skeleton active paragraph={{ rows: 8 }} />
        </Card>
      </Space>
    )
  }

  return (
    <Space direction="vertical" size={20} style={{ width: '100%' }}>
      <PageHeader
        title="Tổng quan"
        subtitle="Toàn cảnh tài chính, kho tài liệu và lịch làm việc của bạn"
      />

      {error && <Alert type="error" showIcon message={error} />}

      <Row gutter={16}>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Space align="center" size={14}>
              <div style={iconBox('#E9F9F1', '#12B76A')}>
                <ArrowUpOutlined />
              </div>
              <Statistic
                title="Thu nhập tháng"
                value={formatMoney(summary?.monthIncome ?? 0)}
                valueStyle={{ color: '#12B76A', fontSize: 20 }}
              />
            </Space>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Space align="center" size={14}>
              <div style={iconBox('#FEECEB', '#F04438')}>
                <ArrowDownOutlined />
              </div>
              <Statistic
                title="Chi tiêu tháng"
                value={formatMoney(summary?.monthExpense ?? 0)}
                valueStyle={{ color: '#F04438', fontSize: 20 }}
              />
            </Space>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Space align="center" size={14}>
              <div style={iconBox('#EFF6FF', '#1D4ED8')}>
                <WalletOutlined />
              </div>
              <Statistic
                title="Tổng số dư (quy VND)"
                value={formatMoney(summary?.walletTotalVnd ?? 0)}
                valueStyle={{ fontSize: 20 }}
              />
            </Space>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Row gutter={12} wrap={false}>
              <Col flex="auto">
                <Space size={8} align="center">
                  <div style={smallIconBox('#EFF6FF', '#1D4ED8')}>
                    <FileProtectOutlined />
                  </div>
                  <div>
                    <div style={{ fontSize: 12, color: 'rgba(0,0,0,0.45)', whiteSpace: 'nowrap' }}>Tài liệu</div>
                    <div style={{ fontSize: 18, fontWeight: 600, lineHeight: '26px' }}>
                      {summary?.vaultCount ?? 0}
                    </div>
                  </div>
                </Space>
              </Col>
              <Col flex="auto">
                <Space size={8} align="center">
                  <div style={smallIconBox('#FFF4E5', '#F79009')}>
                    <CalendarOutlined />
                  </div>
                  <div>
                    <div style={{ fontSize: 12, color: 'rgba(0,0,0,0.45)', whiteSpace: 'nowrap' }}>Việc đã xếp</div>
                    <div style={{ fontSize: 18, fontWeight: 600, lineHeight: '26px' }}>
                      {summary?.activeTaskCount ?? 0}
                    </div>
                  </div>
                </Space>
              </Col>
            </Row>
          </Card>
        </Col>
      </Row>

      <Row gutter={16}>
        <Col xs={24} lg={14}>
          <Card
            title="Cảnh báo ngân sách tháng này"
            extra={
              <Button type="link" size="small" onClick={() => onNavigate('finance')}>
                Xem tài chính
              </Button>
            }
            styles={{ body: { minHeight: 180 } }}
          >
            {alerts.length === 0 ? (
              <Empty
                image={Empty.PRESENTED_IMAGE_SIMPLE}
                description="Tất cả danh mục đang trong ngưỡng an toàn (< 75% hạn mức)."
              />
            ) : (
              <Space direction="vertical" size={14} style={{ width: '100%' }}>
                {alerts.map((alert) => {
                  const percent = alert.limit > 0 ? Math.round((alert.spent / alert.limit) * 100) : 0
                  return (
                    <div key={alert.categoryId}>
                      <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                        <Space>
                          <Typography.Text strong>{alert.name}</Typography.Text>
                          <Tag color={alert.status === 3 ? 'error' : 'warning'}>
                            {alert.status === 3 ? 'Vượt hạn mức' : 'Cảnh báo 75%'}
                          </Tag>
                        </Space>
                        <Typography.Text type="secondary">
                          {formatMoney(alert.spent)} / {formatMoney(alert.limit)}
                        </Typography.Text>
                      </Space>
                      <Progress
                        percent={Math.min(percent, 100)}
                        status={alert.status === 3 ? 'exception' : 'active'}
                        strokeColor={alert.status === 3 ? '#F04438' : '#F79009'}
                        size="small"
                      />
                    </div>
                  )
                })}
              </Space>
            )}
          </Card>
        </Col>
        <Col xs={24} lg={10}>
          <Card
            title="Tuần này"
            extra={
              <Button type="link" size="small" onClick={() => onNavigate('schedule')}>
                Xem lịch
              </Button>
            }
            styles={{ body: { minHeight: 180 } }}
          >
            {upcoming.length === 0 ? (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Chưa có việc nào được xếp lịch." />
            ) : (
              <Space direction="vertical" size={12} style={{ width: '100%' }}>
                {upcoming.map((task) => (
                  <Space key={task.id} style={{ width: '100%', justifyContent: 'space-between' }}>
                    <Space>
                      <span style={{ color: '#1D4ED8', fontWeight: 600 }}>
                        {dayjs(task.scheduledStart).format('HH:mm')}
                      </span>
                      <Typography.Text>{task.title}</Typography.Text>
                    </Space>
                    <Tag color={TaskStatusColor[task.status]}>{TaskStatusLabel[task.status]}</Tag>
                  </Space>
                ))}
              </Space>
            )}
          </Card>
        </Col>
      </Row>

      <Row gutter={16}>
        <Col xs={24} lg={14}>
          <Card
            title="Giao dịch gần đây"
            extra={
              <Button type="link" size="small" onClick={() => onNavigate('finance')}>
                Xem sổ giao dịch
              </Button>
            }
          >
            {transactions.length === 0 ? (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Chưa có giao dịch trong tháng." />
            ) : (
              <Space direction="vertical" size={12} style={{ width: '100%' }}>
                {transactions.slice(0, 5).map((transaction) => (
                  <Space key={transaction.id} style={{ width: '100%', justifyContent: 'space-between' }}>
                    <Space>
                      <span
                        style={{
                          width: 8,
                          height: 8,
                          borderRadius: '50%',
                          background: transaction.categoryColorHex ?? '#8C8C8C',
                        }}
                      />
                      <Typography.Text>{transaction.categoryName}</Typography.Text>
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        {transaction.walletName} · {dayjs(transaction.transactionDate).format('DD/MM HH:mm')}
                      </Typography.Text>
                    </Space>
                    <Typography.Text
                      strong
                      style={{
                        color:
                          transaction.type === TransactionType.Income ? '#12B76A' : '#F04438',
                      }}
                    >
                      {transaction.type === TransactionType.Income ? '+' : '-'}
                      {formatMoney(transaction.amount)}
                    </Typography.Text>
                  </Space>
                ))}
              </Space>
            )}
          </Card>
        </Col>
        <Col xs={24} lg={10}>
          <Card
            title="Việc cần chú ý"
            extra={
              <Button type="link" size="small" onClick={() => onNavigate('schedule')}>
                Xem công việc
              </Button>
            }
          >
            {attention.length === 0 ? (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có việc tồn đọng." />
            ) : (
              <Space direction="vertical" size={12} style={{ width: '100%' }}>
                {attention.map((task) => (
                  <Space key={task.id} style={{ width: '100%', justifyContent: 'space-between' }}>
                    <Space>
                      <Typography.Text>{task.title}</Typography.Text>
                      <Tag color={TaskStatusColor[task.status]}>{TaskStatusLabel[task.status]}</Tag>
                    </Space>
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      {task.dueDate ? `Hạn ${dayjs(task.dueDate).format('DD/MM')}` : '—'}
                    </Typography.Text>
                  </Space>
                ))}
              </Space>
            )}
          </Card>
        </Col>
      </Row>
      <Row gutter={16}>
        <Col span={24}>
          <Card
            title="Sắp đến hạn"
            extra={
              <Button type="link" size="small" onClick={() => onNavigate('finance')}>
                Xem Tài chính →
              </Button>
            }
          >
            {bills.length === 0 ? (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có khoản sắp đến hạn." />
            ) : (
              <Row gutter={16}>
                {bills.slice(0, 3).map((bill) => {
                  const left = Math.max(
                    dayjs(bill.dueDate).startOf('day').diff(dayjs().startOf('day'), 'day'),
                    0,
                  )
                  const urgent = left <= 3
                  return (
                    <Col xs={24} sm={12} md={8} key={bill.transactionId}>
                      <Space direction="vertical" size={2}>
                        <Space size={8}>
                          <span
                            style={{
                              width: 8,
                              height: 8,
                              borderRadius: '50%',
                              background: bill.categoryColorHex ?? '#8C8C8C',
                              flexShrink: 0,
                            }}
                          />
                          <Typography.Text strong>{bill.note ?? bill.categoryName}</Typography.Text>
                        </Space>
                        <Typography.Text style={{ fontSize: 13 }}>
                          {formatMoney(bill.amount)}
                          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                            {' '}
                            · {bill.walletName}
                          </Typography.Text>
                        </Typography.Text>
                        <Typography.Text
                          style={{ fontSize: 12, color: urgent ? '#F04438' : undefined }}
                          type={urgent ? undefined : 'secondary'}
                        >
                          {left > 0 ? `còn ${left} ngày` : 'hôm nay'}
                        </Typography.Text>
                      </Space>
                    </Col>
                  )
                })}
              </Row>
            )}
          </Card>
        </Col>
      </Row>
      {focus && focus.nearCompletedGoals.length > 0 && (
        <Card
          title="Mục tiêu gần hoàn thành"
          extra={
            <Button type="link" size="small" onClick={() => onNavigate('finance')}>
              Xem mục tiêu
            </Button>
          }
        >
          <Row gutter={[16, 16]}>
            {focus.nearCompletedGoals.map((goal) => (
              <Col xs={24} sm={12} md={8} key={goal.id}>
                <Space direction="vertical" size={6} style={{ width: '100%' }}>
                  <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                    <Typography.Text strong>{goal.name}</Typography.Text>
                    <Typography.Text type="secondary">
                      {formatMoney(goal.currentAmount)} / {formatMoney(goal.targetAmount)}
                    </Typography.Text>
                  </Space>
                  <Progress percent={Math.round(goal.progressPercent)} status="active" />
                </Space>
              </Col>
            ))}
          </Row>
        </Card>
      )}
    </Space>
  )
}

function smallIconBox(background: string, color: string) {
  return { ...iconBox(background, color), width: 32, height: 32, borderRadius: 10, fontSize: 15 }
}

function iconBox(background: string, color: string) {
  return {
    width: 40,
    height: 40,
    borderRadius: 12,
    background,
    color,
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    fontSize: 18,
    flexShrink: 0,
  } as const
}
