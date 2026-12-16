import { useEffect, useMemo, useState } from 'react'
import { Card, Empty, Space, Typography } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { api, formatMoney, TransactionType, type TransactionDto } from '../../api'

const W = 900
const H = 230
const PAD_L = 48
const PAD_R = 14
const PAD_T = 16
const PAD_B = 28
const DAYS = 30

interface CashFlowChartProps {
  month: Dayjs
}

interface DayPoint {
  label: string
  income: number
  expense: number
}

function compactMoney(value: number): string {
  if (value >= 1_000_000_000)
    return `${(value / 1_000_000_000).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tỷ`
  if (value >= 1_000_000)
    return `${(value / 1_000_000).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tr`
  if (value >= 1_000) return `${Math.round(value / 1_000)}k`
  return String(value)
}

export function CashFlowChart({ month }: CashFlowChartProps) {
  const [points, setPoints] = useState<DayPoint[]>([])

  useEffect(() => {
    let cancelled = false
    const end = month.isBefore(dayjs(), 'month') ? month.endOf('month') : dayjs()
    const start = end.subtract(DAYS - 1, 'day')
    const load = async () => {
      const monthTargets: Dayjs[] = [end]
      if (start.isBefore(end.startOf('month'))) monthTargets.push(start)
      const lists = await Promise.all(
        monthTargets.map((target) => api.transactions(target.year(), target.month() + 1)),
      )
      const byDay = new Map<string, DayPoint>()
      for (const transaction of lists.flat() as TransactionDto[]) {
        const day = dayjs(transaction.transactionDate)
        if (day.isBefore(start.startOf('day')) || day.isAfter(end.endOf('day'))) continue
        const key = day.format('YYYY-MM-DD')
        const entry = byDay.get(key) ?? {
          label: day.format('DD/MM'),
          income: 0,
          expense: 0,
        }
        if (transaction.type === TransactionType.Income) entry.income += transaction.amount
        else entry.expense += transaction.amount
        byDay.set(key, entry)
      }
      if (cancelled) return
      const result: DayPoint[] = []
      for (let index = 0; index < DAYS; index++) {
        const day = start.add(index, 'day')
        result.push(
          byDay.get(day.format('YYYY-MM-DD')) ?? {
            label: day.format('DD/MM'),
            income: 0,
            expense: 0,
          },
        )
      }
      setPoints(result)
    }
    load().catch(() => {
      if (!cancelled) setPoints([])
    })
    return () => {
      cancelled = true
    }
  }, [month])

  const { totalIncome, totalExpense, max } = useMemo(() => {
    const totalIncome = points.reduce((total, point) => total + point.income, 0)
    const totalExpense = points.reduce((total, point) => total + point.expense, 0)
    const max = Math.max(1, ...points.map((point) => Math.max(point.income, point.expense)))
    return { totalIncome, totalExpense, max }
  }, [points])

  const areaW = W - PAD_L - PAD_R
  const areaH = H - PAD_T - PAD_B
  const x = (index: number) => PAD_L + (index * areaW) / (DAYS - 1)
  const y = (value: number) => PAD_T + areaH - (value / max) * areaH

  const incomeLine = points.map((point, index) => `${x(index)},${y(point.income)}`).join(' ')
  const expenseLine = points.map((point, index) => `${x(index)},${y(point.expense)}`).join(' ')
  const gridFractions = [0, 0.5, 1]

  const hasData = totalIncome + totalExpense > 0

  const endLabel = (month.isBefore(dayjs(), 'month') ? month.endOf('month') : dayjs()).format(
    'DD/MM/YYYY',
  )

  return (
    <Card
      title={`Dòng tiền ${DAYS} ngày (đến ${endLabel})`}
      extra={
        <Space size={16} wrap>
          <Space size={6}>
            <span style={{ width: 10, height: 10, borderRadius: 3, background: '#12B76A' }} />
            <Typography.Text type="secondary">
              Thu: <Typography.Text strong>{formatMoney(totalIncome)}</Typography.Text>
            </Typography.Text>
          </Space>
          <Space size={6}>
            <span style={{ width: 10, height: 10, borderRadius: 3, background: '#F04438' }} />
            <Typography.Text type="secondary">
              Chi: <Typography.Text strong>{formatMoney(totalExpense)}</Typography.Text>
            </Typography.Text>
          </Space>
        </Space>
      }
    >
      {!hasData ? (
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description={`Không có giao dịch trong ${DAYS} ngày qua.`}
        />
      ) : (
        <svg viewBox={`0 0 ${W} ${H}`} style={{ width: '100%', height: 'auto', display: 'block' }}>
          {gridFractions.map((fraction) => {
            const value = max * fraction
            const lineY = y(value)
            return (
              <g key={fraction}>
                <line
                  x1={PAD_L}
                  x2={W - PAD_R}
                  y1={lineY}
                  y2={lineY}
                  stroke="#F0F0F5"
                  strokeWidth={1}
                />
                <text
                  x={PAD_L - 8}
                  y={lineY + 4}
                  textAnchor="end"
                  fontSize={11}
                  fill="#8C8C8C"
                >
                  {compactMoney(value)}
                </text>
              </g>
            )
          })}
          {[0, Math.floor((DAYS - 1) / 2), DAYS - 1].map((index) => (
            <text
              key={index}
              x={x(index)}
              y={H - 8}
              textAnchor={index === 0 ? 'start' : index === DAYS - 1 ? 'end' : 'middle'}
              fontSize={11}
              fill="#8C8C8C"
            >
              {points[index]?.label}
            </text>
          ))}
          <polyline
            points={incomeLine}
            fill="none"
            stroke="#12B76A"
            strokeWidth={2}
            strokeLinejoin="round"
            strokeLinecap="round"
          />
          <polyline
            points={expenseLine}
            fill="none"
            stroke="#F04438"
            strokeWidth={2}
            strokeLinejoin="round"
            strokeLinecap="round"
          />
          {points.map((point, index) => (
            <g key={index}>
              {point.income > 0 && (
                <circle cx={x(index)} cy={y(point.income)} r={3} fill="#12B76A">
                  <title>{`${point.label} — Thu ${formatMoney(point.income)}`}</title>
                </circle>
              )}
              {point.expense > 0 && (
                <circle cx={x(index)} cy={y(point.expense)} r={3} fill="#F04438">
                  <title>{`${point.label} — Chi ${formatMoney(point.expense)}`}</title>
                </circle>
              )}
            </g>
          ))}
        </svg>
      )}
    </Card>
  )
}
