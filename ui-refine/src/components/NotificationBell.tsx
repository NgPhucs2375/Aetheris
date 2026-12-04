import { useEffect, useState } from 'react'
import { Badge, Button, Dropdown, Empty, Space, Typography, type MenuProps } from 'antd'
import { BellOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { api, formatMoney } from '../api'
import type { TaskDto, UpcomingBillDto } from '../api'

function dot(color: string) {
  return (
    <span
      style={{
        width: 8,
        height: 8,
        borderRadius: '50%',
        background: color,
        flexShrink: 0,
      }}
    />
  )
}

export function NotificationBell() {
  const [bills, setBills] = useState<UpcomingBillDto[]>([])
  const [tasks, setTasks] = useState<TaskDto[]>([])

  useEffect(() => {
    let cancelled = false
    const load = () => {
      Promise.all([api.upcomingBills(7), api.tasks()])
        .then(([billData, taskData]) => {
          if (cancelled) return
          setBills(billData)
          setTasks(taskData)
        })
        .catch(() => {
          // silent refresh — keep last data on failure
        })
    }
    load()
    const timer = setInterval(load, 60_000)
    return () => {
      cancelled = true
      clearInterval(timer)
    }
  }, [])

  const now = dayjs()
  const todayTasks = tasks.filter((task) => {
    if (task.status !== 2 && task.status !== 3) return false
    if (!task.scheduledStart) return false
    const hours = dayjs(task.scheduledStart).diff(now, 'hour', true)
    return hours >= 0 && hours <= 24
  })
  const overdueTasks = tasks.filter((task) => task.status === 5)
  const count = bills.length + todayTasks.length + overdueTasks.length

  const menuItems: MenuProps['items'] = []
  if (count === 0) {
    menuItems.push({
      key: 'empty',
      label: (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có thông báo mới." />
      ),
    })
  } else {
    if (bills.length > 0) {
      menuItems.push({ type: 'group', label: 'Khoản sắp đến hạn' })
      bills.forEach((bill) => {
        const left = Math.max(
          dayjs(bill.dueDate).startOf('day').diff(dayjs().startOf('day'), 'day'),
          0,
        )
        const urgent = left <= 3
        menuItems.push({
          key: `bill-${bill.transactionId}`,
          label: (
            <Space size={8}>
              {dot(urgent ? '#F04438' : (bill.categoryColorHex ?? '#8C8C8C'))}
              <Typography.Text style={{ fontSize: 13 }}>
                {bill.note ?? bill.categoryName} — {formatMoney(bill.amount)} — còn {left} ngày
              </Typography.Text>
            </Space>
          ),
        })
      })
    }
    if (todayTasks.length > 0) {
      menuItems.push({ type: 'group', label: 'Lịch hôm nay / sắp tới' })
      todayTasks.forEach((task) => {
        menuItems.push({
          key: `today-${task.id}`,
          label: (
            <Space size={8}>
              {dot('#6C5CE7')}
              <Typography.Text style={{ fontSize: 13 }}>
                {task.title} — {dayjs(task.scheduledStart).format('HH:mm')}
              </Typography.Text>
            </Space>
          ),
        })
      })
    }
    if (overdueTasks.length > 0) {
      menuItems.push({ type: 'group', label: 'Quá hạn' })
      overdueTasks.forEach((task) => {
        menuItems.push({
          key: `overdue-${task.id}`,
          label: (
            <Space size={8}>
              {dot('#F04438')}
              <Typography.Text style={{ fontSize: 13 }}>Quá hạn: {task.title}</Typography.Text>
            </Space>
          ),
        })
      })
    }
  }

  return (
    <Dropdown trigger={['click']} placement="bottomRight" menu={{ items: menuItems }}>
      <Badge count={count} size="small" offset={[-2, 4]}>
        <Button
          type="text"
          aria-label="Thông báo"
          icon={<BellOutlined style={{ fontSize: 16 }} />}
        />
      </Badge>
    </Dropdown>
  )
}
