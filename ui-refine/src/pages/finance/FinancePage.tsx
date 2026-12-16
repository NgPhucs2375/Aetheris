import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { App as AntApp, Card, Col, DatePicker, Row, Space, Statistic, Tabs, Typography } from 'antd'
import {
  ArrowDownOutlined,
  ArrowUpOutlined,
} from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import dayjs from 'dayjs'
import {
  api,
  formatMoney,
  formatMoneyByCurrency,
  type CategoryDto,
  type LedgerMonthlySummaryDto,
  type TransactionDto,
  type WalletDto,
  type WalletOverviewDto,
} from '../../api'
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
  const [walletOverview, setWalletOverview] = useState<WalletOverviewDto | null>(null)
  const [ledgerSummary, setLedgerSummary] = useState<LedgerMonthlySummaryDto | null>(null)
  const [month, setMonth] = useState<Dayjs>(() => dayjs())
  const [loading, setLoading] = useState(true)
  const [lockedMonth, setLockedMonth] = useState<string | null>(null)

  const fail = useCallback(
    (reason: unknown) => message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
    [message],
  )

  const loadAll = async (selectedMonth: Dayjs) => {
    const [walletList, categoryList, transactionList, lockState, overview, summary] = await Promise.all([
      api.wallets(),
      api.categories(),
      api.transactions(selectedMonth.year(), selectedMonth.month() + 1),
      api.ledgerLockState(),
      api.walletOverview(selectedMonth.year(), selectedMonth.month() + 1),
      api.ledgerMonthlySummary(selectedMonth.year(), selectedMonth.month() + 1),
    ])
    setWallets(walletList)
    setCategories(categoryList)
    setTransactions(transactionList)
    setLockedMonth(lockState.lockedMonth)
    setWalletOverview(overview)
    setLedgerSummary(summary)
    setLoading(false)
  }

  useEffect(() => {
    let cancelled = false
    Promise.all([
      api.wallets(),
      api.categories(),
      api.transactions(month.year(), month.month() + 1),
      api.ledgerLockState(),
      api.walletOverview(month.year(), month.month() + 1),
      api.ledgerMonthlySummary(month.year(), month.month() + 1),
    ])
      .then(([walletList, categoryList, transactionList, lockState, overview, summary]) => {
        if (cancelled) return
        setWallets(walletList)
        setCategories(categoryList)
        setTransactions(transactionList)
        setLockedMonth(lockState.lockedMonth)
        setWalletOverview(overview)
        setLedgerSummary(summary)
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
  }, [month, fail])

  const refresh = async () => {
    await loadAll(month)
  }

  const balancesByCurrency = useMemo(
    () => walletOverview?.balancesByCurrency ?? [],
    [walletOverview],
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
            onChange={(value) => {
              if (!value) return
              setLoading(true)
              setMonth(value)
            }}
          />
        }
      />

      <Row gutter={16}>
        <Col xs={24} sm={12} md={8}>
          <Card>
            <Statistic
              title="Tổng thu (tháng)"
              value={formatMoney(ledgerSummary?.totalIncomeVnd ?? 0)}
              valueStyle={{ color: '#12B76A' }}
              prefix={iconBadge('rgba(18,183,106,0.12)', '#12B76A', <ArrowUpOutlined />)}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} md={8}>
          <Card>
            <Statistic
              title="Tổng chi (tháng)"
              value={formatMoney(ledgerSummary?.totalExpenseVnd ?? 0)}
              valueStyle={{ color: '#F04438' }}
              prefix={iconBadge('rgba(240,68,56,0.12)', '#F04438', <ArrowDownOutlined />)}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} md={8}>
          <Card>
            <Space direction="vertical" size={4}>
              <Typography.Text type="secondary">Số dư theo tiền tệ</Typography.Text>
              {balancesByCurrency.length === 0 ? (
                <Typography.Text strong>Chưa có ví hoạt động</Typography.Text>
              ) : (
                balancesByCurrency.map((balance) => (
                  <Typography.Text key={balance.currency} strong>
                    {formatMoneyByCurrency(balance.totalBalance, balance.currency)}
                  </Typography.Text>
                ))
              )}
            </Space>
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
                  <Col xs={24} md={12}>
                    <WalletsCard wallets={wallets} onRefresh={refresh} />
                  </Col>
                  <Col xs={24} md={12}>
                    <CategoriesCard
                      categories={categories}
                      year={month.year()}
                      month={month.month() + 1}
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
                <TemplatesCard
                  wallets={wallets}
                  categories={categories}
                  year={month.year()}
                  month={month.month() + 1}
                  onRefresh={refresh}
                />
                <TransactionsTab
                  wallets={wallets}
                  categories={categories}
                  transactions={transactions}
                  loading={loading}
                  lockedMonth={lockedMonth}
                  onRefresh={refresh}
                />
                <UpcomingBillsCard onRefresh={refresh} />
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
