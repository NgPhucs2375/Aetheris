import { useEffect, useState } from 'react'
import { Badge, Button, Dropdown, Empty, Space, Typography, type MenuProps } from 'antd'
import { BellOutlined, CheckOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { api, formatMoney } from '../api'
import type { TaskDto, UpcomingBillDto } from '../api'

const READ_STORAGE_KEY = 'pw-notif-read'

function loadReadKeys(): Set<string> {
  try {
    const parsed = JSON.parse(localStorage.getItem(READ_STORAGE_KEY) ?? '[]')
    return new Set(
      Array.isArray(parsed) ? parsed.filter((key): key is string => typeof key === 'string') : [],
    )
  } catch {
    return new Set()
  }
}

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
  const [readKeys, setReadKeys] = useState<Set<string>>(loadReadKeys)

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

  const allKeys: string[] = []
  const isRead = (key: string) => readKeys.has(key)
  const textProps = (key: string) => ({
    style: {
      fontSize: 13,
      color: isRead(key) ? '#BFBFBF' : undefined,
    },
  })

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
        const key = `bill-${bill.transactionId}`
        allKeys.push(key)
        const left = Math.max(
          dayjs(bill.dueDate).startOf('day').diff(dayjs().startOf('day'), 'day'),
          0,
        )
        const urgent = left <= 3
        menuItems.push({
          key,
          label: (
            <Space size={8}>
              {dot(isRead(key) ? '#D9D9D9' : urgent ? '#F04438' : (bill.categoryColorHex ?? '#8C8C8C'))}
              <Typography.Text {...textProps(key)}>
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
        const key = `today-${task.id}`
        allKeys.push(key)
        menuItems.push({
          key,
          label: (
            <Space size={8}>
              {dot(isRead(key) ? '#D9D9D9' : '#1D4ED8')}
              <Typography.Text {...textProps(key)}>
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
        const key = `overdue-${task.id}`
        allKeys.push(key)
        menuItems.push({
          key,
          label: (
            <Space size={8}>
              {dot(isRead(key) ? '#D9D9D9' : '#F04438')}
              <Typography.Text {...textProps(key)}>Quá hạn: {task.title}</Typography.Text>
            </Space>
          ),
        })
      })
    }
  }

  const unreadCount = allKeys.filter((key) => !readKeys.has(key)).length

  if (count > 0) {
    menuItems.push({ type: 'divider' })
    menuItems.push({
      key: 'read-all',
      disabled: unreadCount === 0,
      label: (
        <Typography.Text style={{ fontSize: 12 }} type={unreadCount === 0 ? 'secondary' : undefined}>
          <CheckOutlined style={{ marginRight: 6 }} />
          Đánh dấu tất cả đã đọc ({unreadCount})
        </Typography.Text>
      ),
    })
  }

  const persistRead = (keys: string[]) => {
    const next = new Set(readKeys)
    keys.forEach((key) => next.add(key))
    setReadKeys(next)
    try {
      localStorage.setItem(READ_STORAGE_KEY, JSON.stringify([...next]))
    } catch {
      // localStorage đầy/bị chặn — trạng thái vẫn đúng trong phiên hiện tại.
    }
  }

  return (
    <Dropdown
      trigger={['click']}
      placement="bottomRight"
      menu={{
        items: menuItems,
        onClick: ({ key }) => {
          if (key === 'read-all') {
            persistRead(allKeys)
          } else if (key !== 'empty') {
            persistRead([key])
          }
        },
      }}
    >
      <Badge count={unreadCount} size="small" offset={[-2, 4]}>
        <Button
          type="text"
          aria-label="Thông báo"
          icon={<BellOutlined style={{ fontSize: 16 }} />}
        />
      </Badge>
    </Dropdown>
  )
}
