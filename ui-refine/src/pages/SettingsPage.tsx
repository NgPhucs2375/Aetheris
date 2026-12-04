import { useEffect, useState } from 'react'
import {
  Alert,
  App as AntApp,
  Button,
  Card,
  Col,
  Form,
  Row,
  Space,
  TimePicker,
  Typography,
} from 'antd'
import { DeleteOutlined, PlusOutlined, SaveOutlined, CloudDownloadOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { api, type WorkPeriod } from '../api'
import { PageHeader } from '../components/PageHeader'

interface PeriodFormValues {
  start: Dayjs
  end: Dayjs
}

export function SettingsPage() {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<{ periods: PeriodFormValues[] }>()
  const [vaultRootPath, setVaultRootPath] = useState('')
  const [coreVersion, setCoreVersion] = useState('…')
  const [saving, setSaving] = useState(false)
  const [backingUp, setBackingUp] = useState(false)
  const [backupPath, setBackupPath] = useState<string | null>(null)

  useEffect(() => {
    api
      .getSettings()
      .then((settings) => {
        setVaultRootPath(settings.vaultRootPath)
        form.setFieldsValue({
          periods: settings.workHours.map((period) => ({
            start: dayjs(period.start, 'HH:mm'),
            end: dayjs(period.end, 'HH:mm'),
          })),
        })
      })
      .catch((reason: unknown) =>
        message.error(reason instanceof Error ? reason.message : 'Không tải được cài đặt.'),
      )

    api
      .ping()
      .then((result) => setCoreVersion(result.version))
      .catch(() => setCoreVersion('không tải được'))
  }, [form, message])

  const saveWorkHours = async (values: { periods: PeriodFormValues[] }) => {
    const periods: WorkPeriod[] = values.periods.map((period) => ({
      start: period.start.format('HH:mm'),
      end: period.end.format('HH:mm'),
    }))
    setSaving(true)
    try {
      await api.updateWorkHours(periods)
      message.success('Đã lưu khung giờ làm việc. Auto-schedule sẽ dùng khung giờ mới.')
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không lưu được cài đặt.')
    } finally {
      setSaving(false)
    }
  }

  const createBackup = async () => {
    setBackingUp(true)
    try {
      const path = await api.createBackup()
      setBackupPath(path)
      message.success('Đã tạo bản sao lưu (workspace.db + thư mục vault).')
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không tạo được bản sao lưu.')
    } finally {
      setBackingUp(false)
    }
  }

  return (
    <Space direction="vertical" size={20} style={{ width: '100%' }}>
      <PageHeader
        title="Cài đặt"
        subtitle="Khung giờ làm việc, kho tài liệu và sao lưu dữ liệu cục bộ"
      />

      <Row gutter={16}>
        <Col span={14}>
          <Card title="Khung giờ làm việc">
            <Typography.Paragraph type="secondary">
              Solver Rust chỉ lấp công việc vào các khung giờ này trong 7 ngày tới, sau khi trừ các
              lịch đã có.
            </Typography.Paragraph>
            <Form form={form} onFinish={saveWorkHours} layout="vertical">
              <Form.List name="periods">
                {(fields, { add, remove }) => (
                  <Space direction="vertical" size={10} style={{ width: '100%' }}>
                    {fields.map((field) => (
                      <Row gutter={10} key={field.key} align="middle">
                        <Col span={10}>
                          <Form.Item
                            name={[field.name, 'start']}
                            label={field.name === 0 ? 'Bắt đầu' : undefined}
                            rules={[{ required: true, message: 'Chọn giờ.' }]}
                            style={{ marginBottom: 8 }}
                          >
                            <TimePicker format="HH:mm" minuteStep={5} style={{ width: '100%' }} />
                          </Form.Item>
                        </Col>
                        <Col span={10}>
                          <Form.Item
                            name={[field.name, 'end']}
                            label={field.name === 0 ? 'Kết thúc' : undefined}
                            rules={[{ required: true, message: 'Chọn giờ.' }]}
                            style={{ marginBottom: 8 }}
                          >
                            <TimePicker format="HH:mm" minuteStep={5} style={{ width: '100%' }} />
                          </Form.Item>
                        </Col>
                        <Col span={4}>
                          <Button
                            type="text"
                            danger
                            icon={<DeleteOutlined />}
                            onClick={() => remove(field.name)}
                          />
                        </Col>
                      </Row>
                    ))}
                    {fields.length < 6 && (
                      <Button type="dashed" icon={<PlusOutlined />} onClick={() => add()}>
                        Thêm khung giờ
                      </Button>
                    )}
                  </Space>
                )}
              </Form.List>
              <Button
                type="primary"
                htmlType="submit"
                icon={<SaveOutlined />}
                loading={saving}
                style={{ marginTop: 16 }}
              >
                Lưu khung giờ
              </Button>
            </Form>
          </Card>
        </Col>

        <Col span={10}>
          <Space direction="vertical" size={16} style={{ width: '100%' }}>
            <Card title="Kho tài liệu">
              <Space direction="vertical" size={10} style={{ width: '100%' }}>
                <Typography.Text type="secondary">Thư mục lưu file .vault</Typography.Text>
                <Typography.Text copyable code style={{ fontSize: 12 }}>
                  {vaultRootPath}
                </Typography.Text>
                <Alert
                  type="info"
                  showIcon
                  message="Mật khẩu chính không được lưu. Nếu quên, tài liệu đã mã hóa không thể khôi phục."
                />
              </Space>
            </Card>

            <Card title="Sao lưu toàn bộ">
              <Space direction="vertical" size={10} style={{ width: '100%' }}>
                <Typography.Text type="secondary">
                  Đóng gói workspace.db (đã checkpoint WAL) và toàn bộ file .vault thành một file
                  ZIP trong thư mục Documents\PersonalWorkspace\Backups.
                </Typography.Text>
                <Button
                  icon={<CloudDownloadOutlined />}
                  loading={backingUp}
                  onClick={() => createBackup().catch(() => undefined)}
                >
                  Tạo bản sao lưu ngay
                </Button>
                {backupPath && (
                  <Typography.Text copyable code style={{ fontSize: 12, wordBreak: 'break-all' }}>
                    {backupPath}
                  </Typography.Text>
                )}
              </Space>
            </Card>

            <Card title="Hệ thống">
              <Space direction="vertical" size={8}>
                <Typography.Text>
                  Native core: <b>personal_core v{coreVersion}</b>
                </Typography.Text>
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  SQLite bật WAL; dữ liệu nằm trong workspace.db cạnh file exe.
                </Typography.Text>
              </Space>
            </Card>
          </Space>
        </Col>
      </Row>
    </Space>
  )
}
