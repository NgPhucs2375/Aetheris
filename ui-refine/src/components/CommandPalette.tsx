import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { Input, Modal, Typography } from 'antd'
import {
  AppstoreOutlined,
  CalendarOutlined,
  FileProtectOutlined,
  SettingOutlined,
  WalletOutlined,
} from '@ant-design/icons'
import type { PageKey } from '../App'

interface CommandPaletteProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  onNavigate: (page: PageKey) => void
}

interface Command {
  key: string
  title: string
  hint: string
  icon: ReactNode
  run: () => void
}

export function CommandPalette({ open, onOpenChange, onNavigate }: CommandPaletteProps) {
  const [keyword, setKeyword] = useState('')
  const [activeIndex, setActiveIndex] = useState(0)

  const commands = useMemo<Command[]>(() => {
    const navigate = (page: PageKey, title: string, icon: ReactNode): Command => ({
      key: `nav-${page}`,
      title,
      hint: 'Trang',
      icon,
      run: () => onNavigate(page),
    })
    return [
      navigate('dashboard', 'Tổng quan', <AppstoreOutlined />),
      navigate('finance', 'Tài chính', <WalletOutlined />),
      navigate('vault', 'Kho tài liệu', <FileProtectOutlined />),
      navigate('schedule', 'Công việc', <CalendarOutlined />),
      navigate('settings', 'Cài đặt', <SettingOutlined />),
      {
        key: 'quick-transaction',
        title: 'Tạo giao dịch',
        hint: 'Thao tác nhanh',
        icon: <WalletOutlined />,
        run: () => onNavigate('finance'),
      },
      {
        key: 'quick-task',
        title: 'Tạo công việc',
        hint: 'Thao tác nhanh',
        icon: <CalendarOutlined />,
        run: () => onNavigate('schedule'),
      },
    ]
  }, [onNavigate])

  const filtered = useMemo(() => {
    const trimmed = keyword.trim().toLowerCase()
    if (!trimmed) return commands
    return commands.filter((command) => command.title.toLowerCase().includes(trimmed))
  }, [commands, keyword])

  const runCommand = useCallback(
    (command?: Command) => {
      if (!command) return
      onOpenChange(false)
      command.run()
    },
    [onOpenChange],
  )

  const active = Math.min(activeIndex, Math.max(filtered.length - 1, 0))

  useEffect(() => {
    const handler = (event: KeyboardEvent) => {
      if (event.ctrlKey && event.key.toLowerCase() === 'k') {
        event.preventDefault()
        if (!open) {
          setKeyword('')
          setActiveIndex(0)
        }
        onOpenChange(!open)
        return
      }
      if (!open) return
      if (event.key === 'Escape') {
        onOpenChange(false)
      } else if (event.key === 'ArrowDown') {
        event.preventDefault()
        setActiveIndex((index) => Math.min(index + 1, Math.max(filtered.length - 1, 0)))
      } else if (event.key === 'ArrowUp') {
        event.preventDefault()
        setActiveIndex((index) => Math.max(index - 1, 0))
      } else if (event.key === 'Enter') {
        event.preventDefault()
        runCommand(filtered[active])
      }
    }
    window.addEventListener('keydown', handler)
    return () => window.removeEventListener('keydown', handler)
  }, [open, onOpenChange, filtered, active, runCommand])

  return (
    <Modal
      open={open}
      onCancel={() => onOpenChange(false)}
      footer={null}
      centered
      width={560}
      closable={false}
    >
      <Input.Search
        autoFocus
        allowClear
        placeholder="Tìm trang hoặc thao tác…"
        value={keyword}
        onChange={(event) => {
          setKeyword(event.target.value)
          setActiveIndex(0)
        }}
      />
      <div style={{ marginTop: 12, maxHeight: 320, overflowY: 'auto' }}>
        {filtered.length === 0 ? (
          <Typography.Text type="secondary">Không tìm thấy lệnh phù hợp.</Typography.Text>
        ) : (
          filtered.map((command, index) => (
            <div
              key={command.key}
              onClick={() => runCommand(command)}
              onMouseEnter={() => setActiveIndex(index)}
              style={{
                display: 'flex',
                alignItems: 'center',
                gap: 12,
                padding: '10px 12px',
                borderRadius: 10,
                cursor: 'pointer',
                background: index === active ? '#EFF6FF' : 'transparent',
              }}
            >
              <span style={{ color: index === active ? '#1E40AF' : '#1D4ED8', fontSize: 16 }}>
                {command.icon}
              </span>
              <Typography.Text strong={index === active}>{command.title}</Typography.Text>
              <span style={{ flex: 1 }} />
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                {command.hint}
              </Typography.Text>
            </div>
          ))
        )}
      </div>
      <div style={{ marginTop: 12, borderTop: '1px solid var(--pw-border)', paddingTop: 10 }}>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          ↑↓ chọn · Enter mở · Esc đóng
        </Typography.Text>
      </div>
    </Modal>
  )
}
