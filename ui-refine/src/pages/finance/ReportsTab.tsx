import { useEffect, useMemo, useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  Col,
  Empty,
  Row,
  Space,
  Statistic,
  Tag,
  Typography,
  Upload,
} from 'antd'
import { DownloadOutlined, FileExcelOutlined, UploadOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import {
  api,
  downloadBase64,
  formatMoney,
  TransactionType,
  type CategoryDto,
  type TransactionDto,
} from '../../api'
import { CashFlowChart } from './CashFlowChart'
import { exportTransactionsCsv, importTransactionsCsv } from './CsvImportExport'
import { LedgerLockCard } from './LedgerLockCard'

const DONUT_SIZE = 170
const DONUT_RADIUS = 62
const DONUT_STROKE = 22
const DONUT_CIRCUMFERENCE = 2 * Math.PI * DONUT_RADIUS

interface ReportsTabProps {
  transactions: TransactionDto[]
  categories: CategoryDto[]
  month: Dayjs
  onRefresh: () => Promise<void>
}

interface CategorySpend {
  id: string
  name: string
  color: string
  total: number
}

interface MonthBucket {
  label: string
  income: number
  expense: number
}

export function ReportsTab({ transactions, categories, month, onRefresh }: ReportsTabProps) {
  const { message } = AntApp.useApp()
  const [history, setHistory] = useState<MonthBucket[]>([])
  const [importing, setImporting] = useState(false)
  const [exportingExcel, setExportingExcel] = useState(false)

  useEffect(() => {
    let cancelled = false
    const load = async () => {
      const buckets: MonthBucket[] = []
      for (let offset = 5; offset >= 0; offset--) {
        const target = month.subtract(offset, 'month')
        const list = await api.transactions(target.year(), target.month() + 1)
        buckets.push({
          label: target.format('MM/YYYY'),
          income: list
            .filter((transaction) => transaction.type === TransactionType.Income)
            .reduce((total, transaction) => total + transaction.amount, 0),
          expense: list
            .filter((transaction) => transaction.type === TransactionType.Expense)
            .reduce((total, transaction) => total + transaction.amount, 0),
        })
      }
      if (!cancelled) setHistory(buckets)
    }
    load().catch(() => {
      if (!cancelled) setHistory([])
    })
    return () => {
      cancelled = true
    }
  }, [month])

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
          id: transaction.categoryId,
          name: transaction.categoryName,
          color: transaction.categoryColorHex ?? '#8C8C8C',
          total: 0,
        }
        entry.total += transaction.amount
        map.set(transaction.categoryId, entry)
      })
    return [...map.values()].sort((left, right) => right.total - left.total)
  }, [transactions])

  const limitMap = useMemo(
    () => new Map(categories.map((category) => [category.id, category.monthlyLimit])),
    [categories],
  )

  const maxTop = Math.max(1, ...byCategory.map((category) => category.total))

  const historyMax = Math.max(
    1,
    ...history.map((bucket) => Math.max(bucket.income, bucket.expense)),
  )

  const handleExportExcel = async () => {
    setExportingExcel(true)
    try {
      const result = await api.exportTransactionsExcel(month.year(), month.month() + 1)
      downloadBase64(result.base64, result.fileName)
      message.success(`Đã xuất ${result.fileName}.`)
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không xuất được Excel.')
    } finally {
      setExportingExcel(false)
    }
  }

  const handleImport = async (file: File) => {
    setImporting(true)
    try {
      const result = await importTransactionsCsv(file)
      await onRefresh()
      if (result.failed > 0) {
        message.warning(
          `Đã nhập ${result.imported}/${result.total} giao dịch. ${result.failed} dòng bị lỗi.`,
        )
      } else {
        message.success(`Đã nhập ${result.imported}/${result.total} giao dịch.`)
      }
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không đọc được tệp CSV.')
    } finally {
      setImporting(false)
    }
    return false
  }

  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <LedgerLockCard onChanged={onRefresh} />

      <Card size="small">
        <Space wrap size={12}>
          <Typography.Text type="secondary">
            Dữ liệu tháng: xuất/nhập CSV (cột Ngày, Ghi chú, Số tiền, Loại, Danh mục, Ví).
          </Typography.Text>
          <Button
            icon={<DownloadOutlined />}
            disabled={transactions.length === 0}
            onClick={() => exportTransactionsCsv(transactions)}
          >
            Xuất CSV
          </Button>
          <Button
            icon={<FileExcelOutlined />}
            loading={exportingExcel}
            disabled={transactions.length === 0}
            onClick={() => handleExportExcel()}
          >
            Xuất Excel
          </Button>
          <Upload accept=".csv" showUploadList={false} beforeUpload={handleImport}>
            <Button icon={<UploadOutlined />} loading={importing}>
              Nhập CSV
            </Button>
          </Upload>
        </Space>
      </Card>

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

      <CashFlowChart month={month} />

      <Row gutter={16}>
        <Col span={14}>
          <Card title="Cơ cấu chi tiêu theo danh mục">
            {expense <= 0 ? (
              <Empty
                image={Empty.PRESENTED_IMAGE_SIMPLE}
                description="Không có chi tiêu trong tháng."
              />
            ) : (
              <Space direction="vertical" size={16} style={{ width: '100%', alignItems: 'center' }}>
                <div style={{ position: 'relative', width: DONUT_SIZE, height: DONUT_SIZE }}>
                  <svg
                    width={DONUT_SIZE}
                    height={DONUT_SIZE}
                    viewBox={`0 0 ${DONUT_SIZE} ${DONUT_SIZE}`}
                  >
                    <circle
                      cx={DONUT_SIZE / 2}
                      cy={DONUT_SIZE / 2}
                      r={DONUT_RADIUS}
                      fill="none"
                      stroke="#F0F0F5"
                      strokeWidth={DONUT_STROKE}
                    />
                    {(() => {
                      let accumulated = 0
                      return byCategory.map((category) => {
                        const fraction = category.total / expense
                        const length = Math.max(0.5, fraction * DONUT_CIRCUMFERENCE - 1)
                        const offset = accumulated * DONUT_CIRCUMFERENCE
                        accumulated += fraction
                        return (
                          <circle
                            key={category.name}
                            cx={DONUT_SIZE / 2}
                            cy={DONUT_SIZE / 2}
                            r={DONUT_RADIUS}
                            fill="none"
                            stroke={category.color}
                            strokeWidth={DONUT_STROKE}
                            strokeDasharray={`${length} ${DONUT_CIRCUMFERENCE - length}`}
                            strokeDashoffset={-offset}
                            transform={`rotate(-90 ${DONUT_SIZE / 2} ${DONUT_SIZE / 2})`}
                          />
                        )
                      })
                    })()}
                  </svg>
                  <div
                    style={{
                      position: 'absolute',
                      inset: 0,
                      display: 'flex',
                      flexDirection: 'column',
                      alignItems: 'center',
                      justifyContent: 'center',
                      pointerEvents: 'none',
                    }}
                  >
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      Tổng chi
                    </Typography.Text>
                    <Typography.Text strong>{formatMoney(expense)}</Typography.Text>
                  </div>
                </div>
                <Space direction="vertical" size={8} style={{ width: '100%' }}>
                  {byCategory.map((category) => (
                    <Space
                      key={category.name}
                      style={{ width: '100%', justifyContent: 'space-between' }}
                    >
                      <Space size={8}>
                        <span
                          style={{
                            width: 10,
                            height: 10,
                            borderRadius: '50%',
                            background: category.color,
                            display: 'inline-block',
                          }}
                        />
                        <Typography.Text>{category.name}</Typography.Text>
                        <Tag>{Math.round((category.total / expense) * 100)}%</Tag>
                      </Space>
                      <Typography.Text type="secondary">
                        {formatMoney(category.total)}
                      </Typography.Text>
                    </Space>
                  ))}
                </Space>
              </Space>
            )}
          </Card>
        </Col>
        <Col span={10}>
          <Card title="Top danh mục chi">
            {byCategory.length === 0 ? (
              <Empty
                image={Empty.PRESENTED_IMAGE_SIMPLE}
                description="Chưa có chi tiêu trong tháng."
              />
            ) : (
              <Space direction="vertical" size={16} style={{ width: '100%' }}>
                {byCategory.slice(0, 6).map((category) => {
                  const percent = Math.round((category.total / expense) * 100)
                  const limit = limitMap.get(category.id)
                  const exceeded = limit != null && category.total >= limit
                  const nearLimit =
                    limit != null && !exceeded && category.total >= limit * 0.75
                  return (
                    <div key={category.id}>
                      <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                        <Space size={8}>
                          <span
                            style={{
                              width: 10,
                              height: 10,
                              borderRadius: '50%',
                              background: category.color,
                              display: 'inline-block',
                            }}
                          />
                          <Typography.Text>{category.name}</Typography.Text>
                          <Tag>{percent}%</Tag>
                        </Space>
                        <Typography.Text strong>{formatMoney(category.total)}</Typography.Text>
                      </Space>
                      <div
                        style={{
                          height: 8,
                          background: '#F0F0F5',
                          borderRadius: 4,
                          marginTop: 6,
                          overflow: 'hidden',
                        }}
                      >
                        <div
                          style={{
                            width: `${Math.max(4, (category.total / maxTop) * 100)}%`,
                            height: '100%',
                            background: category.color,
                            borderRadius: 4,
                          }}
                        />
                      </div>
                      {limit != null && (
                        <Typography.Text
                          style={{
                            fontSize: 12,
                            color: exceeded ? '#F04438' : nearLimit ? '#F79009' : undefined,
                          }}
                        >
                          Hạn mức tháng: {formatMoney(limit)}
                        </Typography.Text>
                      )}
                    </div>
                  )
                })}
              </Space>
            )}
          </Card>
        </Col>
      </Row>

      <Card title="Thu chi 6 tháng gần nhất">
        {history.length === 0 ? (
          <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Chưa có dữ liệu 6 tháng." />
        ) : (
          <div style={{ display: 'flex', gap: 24, alignItems: 'flex-end', padding: '8px 12px 0' }}>
            {history.map((bucket, index) => (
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
                    title={`Thu ${formatMoney(bucket.income)}`}
                    style={{
                      width: 26,
                      height: `${Math.max(2, (bucket.income / historyMax) * 100)}%`,
                      background: '#12B76A',
                      borderRadius: 6,
                      opacity: 0.9,
                    }}
                  />
                  <div
                    title={`Chi ${formatMoney(bucket.expense)}`}
                    style={{
                      width: 26,
                      height: `${Math.max(2, (bucket.expense / historyMax) * 100)}%`,
                      background: '#F04438',
                      borderRadius: 6,
                      opacity: 0.9,
                    }}
                  />
                </div>
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  {bucket.label}
                </Typography.Text>
              </div>
            ))}
          </div>
        )}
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
