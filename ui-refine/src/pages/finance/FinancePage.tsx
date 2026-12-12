import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { App as AntApp, Card, Col, DatePicker, Row, Space, Statistic, Tabs, Typography } from 'antd'
import {
  ArrowDownOutlined,
  ArrowUpOutlined,
  WalletOutlined,
} from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import dayjs from 'dayjs'
import { api, TransactionType, type CategoryDto, type TransactionDto, type WalletDto } from '../../api'
import { PageHeader } from '../../components/PageHeader'
import { WalletsCard } from './WalletsCard'
import { CategoriesCard } from './CategoriesCard'
import { QuickEntryRow } from './QuickEntryRow'
import { TemplatesCard } from './TemplatesCard'
import { TransactionsTab } from './TransactionsTab'
import { ReportsTab } from './ReportsTab'
import { GoalsCard } from './GoalsCard'
import { UpcomingBillsCard } from './UpcomingBillsCard'

export function FinancePage() {
  const { message } = AntApp.useApp()
  const [wallets, setWallets] = useState<WalletDto[]>([])
  const [categories, setCategories] = useState<CategoryDto[]>([])
  const [transactions, setTransactions] = useState<TransactionDto[]>([])
  const [month, setMonth] = useState<Dayjs>(() => dayjs())
  const [loading, setLoading] = useState(true)
  const [lockedMonth, setLockedMonth] = useState<string | null>(null)

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const loadAll = async (selectedMonth: Dayjs) => {
    const [walletList, categoryList, transactionList, lockState] = await Promise.all([
      api.wallets(),
      api.categories(),
      api.transactions(selectedMonth.year(), selectedMonth.month() + 1),
      api.ledgerLockState(),
    ])
    setWallets(walletList)
    setCategories(categoryList)
    setTransactions(transactionList)
    setLockedMonth(lockState.lockedMonth)
    setLoading(false)
  }

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    Promise.all([
      api.wallets(),
      api.categories(),
      api.transactions(month.year(), month.month() + 1),
      api.ledgerLockState(),
    ])
      .then(([walletList, categoryList, transactionList, lockState]) => {
        if (cancelled) return
        setWallets(walletList)
        setCategories(categoryList)
        setTransactions(transactionList)
        setLockedMonth(lockState.lockedMonth)
      })
      .catch((reason) => {
        if (!cancelled) fail(reason)
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [month])

  const refresh = async () => {
    await loadAll(month)
  }

  const income = useMemo(
    () =>
      transactions
        .filter((transaction) => transaction.type === TransactionType.Income)
        .reduce((total, transaction) => total + transaction.amount, 0),
    [transactions],
  )

  const expense = useMemo(
    () =>
      transactions
        .filter((transaction) => transaction.type === TransactionType.Expense)
        .reduce((total, transaction) => total + transaction.amount, 0),
    [transactions],
  )

  const balance = useMemo(
    () =>
      wallets
        .filter((wallet) => !wallet.isArchived)
        .reduce((total, wallet) => total + wallet.balance, 0),
    [wallets],
  )

  const iconBadge = (background: string, color: string, icon: ReactNode) => (
    <span
      style={{
        display: 'inline-flex',
        width: 34,
        height: 34,
        borderRadius: 10,
        background,
        color,
        alignItems: 'center',
        justifyContent: 'center',
        fontSize: 16,
        marginRight: 10,
      }}
    >
      {icon}
    </span>
  )

  return (
    <Space direction="vertical" size={20} style={{ width: '100%' }}>
      <PageHeader
        title="Tài chính"
        subtitle="Quản lý ví, danh mục, giao dịch và báo cáo dòng tiền"
        extra={
          <DatePicker
            picker="month"
            allowClear={false}
            value={month}
            onChange={(value) => value && setMonth(value)}
          />
        }
      />

      <Row gutter={16}>
        <Col span={8}>
          <Card>
            <Statistic
              title="Tổng thu (tháng)"
              value={`${new Intl.NumberFormat('vi-VN').format(income)} ₫`}
              valueStyle={{ color: '#12B76A' }}
              prefix={iconBadge('rgba(18,183,106,0.12)', '#12B76A', <ArrowUpOutlined />)}
            />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic
              title="Tổng chi (tháng)"
              value={`${new Intl.NumberFormat('vi-VN').format(expense)} ₫`}
              valueStyle={{ color: '#F04438' }}
              prefix={iconBadge('rgba(240,68,56,0.12)', '#F04438', <ArrowDownOutlined />)}
            />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic
              title="Số dư các ví"
              value={`${new Intl.NumberFormat('vi-VN').format(balance)} ₫`}
              prefix={iconBadge('rgba(11,165,236,0.12)', '#0BA5EC', <WalletOutlined />)}
            />
          </Card>
        </Col>
      </Row>

      <Tabs
        defaultActiveKey="ledger"
        items={[
          {
            key: 'ledger',
            label: 'Sổ giao dịch',
            children: (
              <Space direction="vertical" size={16} style={{ width: '100%' }}>
                <Row gutter={16}>
                  <Col span={12}>
                    <WalletsCard wallets={wallets} onRefresh={refresh} />
                  </Col>
                  <Col span={12}>
                    <CategoriesCard
                      categories={categories}
                      transactions={transactions}
                      onRefresh={refresh}
                    />
                  </Col>
                </Row>
                <QuickEntryRow
                  wallets={wallets}
                  categories={categories}
                  lockedMonth={lockedMonth}
                  onRefresh={refresh}
                />
                <TemplatesCard wallets={wallets} categories={categories} onRefresh={refresh} />
                <TransactionsTab
                  wallets={wallets}
                  categories={categories}
                  transactions={transactions}
                  loading={loading}
                  lockedMonth={lockedMonth}
                  onRefresh={refresh}
                />
                <UpcomingBillsCard />
              </Space>
            ),
          },
          {
            key: 'goals',
            label: 'Mục tiêu',
            children: <GoalsCard />,
          },
          {
            key: 'reports',
            label: 'Báo cáo',
            children: (
              <ReportsTab
                transactions={transactions}
                categories={categories}
                month={month}
                onRefresh={refresh}
              />
            ),
          },
        ]}
      />

      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        Mọi giao dịch cập nhật số dư ví trong cùng một transaction SQLite; trạng thái ngân sách
        được tính lại sau mỗi lần ghi.
      </Typography.Text>
    </Space>
  )
}
