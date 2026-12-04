import { useEffect, useState } from 'react'
import {
  App as AntApp,
  Button,
  Card,
  DatePicker,
  Popconfirm,
  Space,
  Tag,
  Typography,
} from 'antd'
import { LockOutlined, UnlockOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { api } from '../../api'

interface LedgerLockCardProps {
  onChanged: () => Promise<void>
}

export function LedgerLockCard({ onChanged }: LedgerLockCardProps) {
  const { message } = AntApp.useApp()
  const [lockedMonth, setLockedMonth] = useState<string | null>(null)
  const [picker, setPicker] = useState<Dayjs | null>(null)
  const [busy, setBusy] = useState(false)

  const load = () => {
    api
      .ledgerLockState()
      .then((state) => setLockedMonth(state.lockedMonth))
      .catch(() => setLockedMonth(null))
  }

  useEffect(load, [])

  const fail = (reason: unknown) =>
    message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.')

  const lock = async () => {
    if (!picker) {
      message.warning('Chọn tháng cần chốt sổ.')
      return
    }
    const month = picker.format('YYYY-MM')
    setBusy(true)
    try {
      await api.setLedgerLock(month)
      message.success(
        `Đã chốt sổ tháng ${month}. Muốn sửa giao dịch phải gắn cờ "Bút toán điều chỉnh".`,
      )
      setPicker(null)
      await onChanged()
      load()
    } catch (reason) {
      fail(reason)
    } finally {
      setBusy(false)
    }
  }

  const unlock = async () => {
    setBusy(true)
    try {
      await api.setLedgerLock(null)
      message.success('Đã mở lại sổ. Có thể ghi giao dịch bình thường.')
      await onChanged()
      load()
    } catch (reason) {
      fail(reason)
    } finally {
      setBusy(false)
    }
  }

  return (
    <Card
      size="small"
      title={
        <Space>
          <LockOutlined />
          Chốt sổ tháng
        </Space>
      }
    >
      {lockedMonth ? (
        <Space direction="vertical" size={8} style={{ width: '100%' }}>
          <Space wrap>
            <Tag color="red">Đã chốt sổ: {lockedMonth}</Tag>
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              Giao dịch trong tháng bị khóa; sửa phải gắn cờ "Bút toán điều chỉnh" để audit.
            </Typography.Text>
          </Space>
          <Popconfirm
            title="Mở lại sổ?"
            description="Tháng này sẽ ghi giao dịch bình thường, không cần cờ điều chỉnh."
            okText="Mở lại"
            cancelText="Hủy"
            onConfirm={() => unlock()}
          >
            <Button icon={<UnlockOutlined />} loading={busy}>
              Mở lại sổ
            </Button>
          </Popconfirm>
        </Space>
      ) : (
        <Space wrap>
          <DatePicker
            picker="month"
            value={picker}
            onChange={setPicker}
            placeholder="Chọn tháng"
            format="MM/YYYY"
          />
          <Button type="primary" icon={<LockOutlined />} loading={busy} onClick={() => lock()}>
            Chốt sổ
          </Button>
        </Space>
      )}
    </Card>
  )
}
