import { useMemo } from 'react'
import { Card, Col, Empty, Progress, Row, Space, Statistic, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import { formatMoney, TransactionType, type TransactionDto } from '../../api'

interface ReportsTabProps {
  transactions: TransactionDto[]
}

interface CategorySpend {
  name: string
  color: string
  total: number
}

export function ReportsTab({ transactions }: ReportsTabProps) {
  const income = transactions
    .filter((transaction) => transaction.type === TransactionType.Income)
    .reduce((total, transaction) => total + transaction.amount, 0)

  const expense = transactions
    .filter((transaction) => transaction.type === TransactionType.Expense)
    .reduce((total, transaction) => total + transaction.amount, 0)

  const byCategory = useMemo(() => {
    const map = new Map<string, CategorySpend>()
    transactions
      .filter((transaction) => transaction.type === TransactionType.Expense)
      .forEach((transaction) => {
        const entry = map.get(transaction.categoryId) ?? {
          name: transaction.categoryName,
          color: transaction.categoryColorHex ?? '#8C8C8C',
          total: 0,
        }
        entry.total += transaction.amount
        map.set(transaction.categoryId, entry)
      })
    return [...map.values()].sort((left, right) => right.total - left.total)
  }, [transactions])

  const weeks = useMemo(() => {
    const buckets = Array.from({ length: 5 }, () => ({ income: 0, expense: 0 }))
    transactions.forEach((transaction) => {
      const day = dayjs(transaction.transactionDate).date()
      const index = Math.min(4, Math.floor((day - 1) / 7))
      if (transaction.type === TransactionType.Income) {
        buckets[index].income += transaction.amount
      } else {
        buckets[index].expense += transaction.amount
      }
    })
    return buckets
  }, [transactions])

  const weekMax = Math.max(
    1,
    ...weeks.map((week) => Math.max(week.income, week.expense)),
  )

  const topExpenses = useMemo(
    () =>
      transactions
        .filter((transaction) => transaction.type === TransactionType.Expense)
        .sort((left, right) => right.amount - left.amount)
        .slice(0, 5),
    [transactions],
  )

  if (transactions.length === 0) {
    return (
      <Card>
        <Empty description="Chưa có dữ liệu báo cáo trong tháng. Ghi giao dịch để xem cơ cấu chi tiêu." />
      </Card>
    )
  }

  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Row gutter={16}>
        <Col span={8}>
          <Card>
            <Statistic title="Tổng thu" value={formatMoney(income)} valueStyle={{ color: '#12B76A' }} />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic title="Tổng chi" value={formatMoney(expense)} valueStyle={{ color: '#F04438' }} />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic
              title="Chênh lệch tháng"
              value={formatMoney(income - expense)}
              valueStyle={{ color: income - expense >= 0 ? '#12B76A' : '#F04438' }}
            />
          </Card>
        </Col>
      </Row>

      <Row gutter={16}>
        <Col span={14}>
          <Card title="Cơ cấu chi tiêu theo danh mục">
            <Space direction="vertical" size={16} style={{ width: '100%' }}>
              {byCategory.map((category) => {
                const percent = expense > 0 ? Math.round((category.total / expense) * 100) : 0
                return (
                  <div key={category.name}>
                    <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                      <Space size={8}>
                        <span
                          style={{
                            width: 9,
                            height: 9,
                            borderRadius: '50%',
                            background: category.color,
                            display: 'inline-block',
                          }}
                        />
                        <Typography.Text>{category.name}</Typography.Text>
                        <Tag>{percent}%</Tag>
                      </Space>
                      <Typography.Text type="secondary">{formatMoney(category.total)}</Typography.Text>
                    </Space>
                    <Progress
                      percent={percent}
                      size="small"
                      showInfo={false}
                      strokeColor={category.color}
                    />
                  </div>
                )
              })}
            </Space>
          </Card>
        </Col>
        <Col span={10}>
          <Card title="Top chi tiêu">
            <Space direction="vertical" size={12} style={{ width: '100%' }}>
              {topExpenses.map((transaction) => (
                <Space key={transaction.id} style={{ width: '100%', justifyContent: 'space-between' }}>
                  <Space direction="vertical" size={0}>
                    <Typography.Text>{transaction.categoryName}</Typography.Text>
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      {dayjs(transaction.transactionDate).format('DD/MM HH:mm')} ·{' '}
                      {transaction.walletName}
                    </Typography.Text>
                  </Space>
                  <Typography.Text strong style={{ color: '#F04438' }}>
                    {formatMoney(transaction.amount)}
                  </Typography.Text>
                </Space>
              ))}
            </Space>
          </Card>
        </Col>
      </Row>

      <Card title="Biến động thu/chi theo tuần">
        <div style={{ display: 'flex', gap: 28, alignItems: 'flex-end', padding: '8px 12px 0' }}>
          {weeks.map((week, index) => (
            <div key={index} style={{ flex: 1, textAlign: 'center' }}>
              <div
                style={{
                  display: 'flex',
                  alignItems: 'flex-end',
                  justifyContent: 'center',
                  gap: 8,
                  height: 140,
                }}
              >
                <div
                  title={`Thu ${formatMoney(week.income)}`}
                  style={{
                    width: 26,
                    height: `${Math.max(2, (week.income / weekMax) * 100)}%`,
                    background: '#12B76A',
                    borderRadius: 6,
                    opacity: 0.9,
                  }}
                />
                <div
                  title={`Chi ${formatMoney(week.expense)}`}
                  style={{
                    width: 26,
                    height: `${Math.max(2, (week.expense / weekMax) * 100)}%`,
                    background: '#F04438',
                    borderRadius: 6,
                    opacity: 0.9,
                  }}
                />
              </div>
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Tuần {index + 1}
              </Typography.Text>
            </div>
          ))}
        </div>
        <Space size={20} style={{ marginTop: 12 }}>
          <Space size={6}>
            <span style={{ width: 10, height: 10, borderRadius: 3, background: '#12B76A' }} />
            <Typography.Text type="secondary">Thu nhập</Typography.Text>
          </Space>
          <Space size={6}>
            <span style={{ width: 10, height: 10, borderRadius: 3, background: '#F04438' }} />
            <Typography.Text type="secondary">Chi tiêu</Typography.Text>
          </Space>
        </Space>
      </Card>
    </Space>
  )
}
