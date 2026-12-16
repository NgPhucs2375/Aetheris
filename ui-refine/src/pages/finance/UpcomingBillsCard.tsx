import { useCallback, useEffect, useState } from 'react'
import { App as AntApp, Button, Card, Empty, Space, Tag, Typography } from 'antd'
import { CalendarOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { api, formatMoney, TransactionType, type UpcomingBillDto } from '../../api'

interface UpcomingBillsCardProps {
  onRefresh: () => Promise<void>
}

export function UpcomingBillsCard({ onRefresh }: UpcomingBillsCardProps) {
  const { message, modal } = AntApp.useApp()
  const [bills, setBills] = useState<UpcomingBillDto[]>([])
  const [loading, setLoading] = useState(true)

  const load = useCallback(() => api.upcomingBills(30).then(setBills), [])

  useEffect(() => {
    load()
      .catch((reason: unknown) =>
        message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
      )
      .finally(() => setLoading(false))
  }, [load, message])

  const execute = (bill: UpcomingBillDto) => {
    modal.confirm({
      title: 'Ghi nhận khoản định kỳ này?',
      content: `Tạo giao dịch ${bill.type === TransactionType.Income ? 'thu' : 'chi'} ${formatMoney(bill.amount)} cho "${bill.categoryName}" vào hôm nay và chuyển ngày đến hạn tiếp theo.`,
      okText: 'Ghi nhận kỳ này',
      cancelText: 'Hủy',
      onOk: async () => {
        try {
          await api.executeRecurring(bill.transactionId, new Date().toISOString())
          message.success('Đã ghi nhận giao dịch định kỳ.')
          await Promise.all([load(), onRefresh()])
        } catch (reason) {
          message.error(reason instanceof Error ? reason.message : 'Không ghi nhận được kỳ định kỳ.')
          throw reason
        }
      },
    })
  }

  return (
    <Card
      title="Khoản sắp đến hạn"
      loading={loading}
      extra={
        <Tag color="purple" icon={<CalendarOutlined />}>
          Tự động nhắc trên Lịch trình 2–3 ngày trước hạn
        </Tag>
      }
    >
      {bills.length === 0 ? (
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description="Không có khoản nào đến hạn trong 30 ngày tới."
        />
      ) : (
        <Space direction="vertical" size={12} style={{ width: '100%' }}>
          {bills.map((bill) => {
            const days = dayjs(bill.dueDate)
              .startOf('day')
              .diff(dayjs().startOf('day'), 'day')
            const urgent = days <= 3
            const income = bill.type === TransactionType.Income
            return (
              <Space
                key={bill.transactionId}
                style={{ width: '100%', justifyContent: 'space-between' }}
              >
                <Space size={8}>
                  <span
                    style={{
                      width: 10,
                      height: 10,
                      borderRadius: '50%',
                      background: bill.categoryColorHex ?? '#8C8C8C',
                      display: 'inline-block',
                    }}
                  />
                  <Typography.Text>{bill.categoryName}</Typography.Text>
                  {bill.note && (
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      {bill.note}
                    </Typography.Text>
                  )}
                  <Tag color={income ? 'green' : 'default'}>{income ? 'Thu' : 'Chi'}</Tag>
                </Space>
                <Space size={12}>
                  <Typography.Text strong style={{ color: income ? '#12B76A' : '#F04438' }}>
                    {income ? '+' : '-'}
                    {formatMoney(bill.amount)}
                  </Typography.Text>
                  <Typography.Text style={{ color: urgent ? '#F04438' : undefined, fontSize: 12 }}>
                    {days < 0 ? `quá hạn ${-days} ngày` : days === 0 ? 'đến hạn hôm nay' : `còn ${days} ngày`}
                  </Typography.Text>
                  {days <= 0 && (
                    <Button size="small" type="primary" onClick={() => execute(bill)}>
                      Ghi nhận
                    </Button>
                  )}
                </Space>
              </Space>
            )
          })}
        </Space>
      )}
    </Card>
  )
}
