import { useEffect, useState } from 'react'
import {
  Alert,
  App as AntApp,
  Button,
  Card,
  Checkbox,
  Col,
  Form,
  Input,
  InputNumber,
  Row,
  Space,
  TimePicker,
  Typography,
} from 'antd'
import {
  DeleteOutlined,
  PlusOutlined,
  SaveOutlined,
  CloudDownloadOutlined,
  FolderOpenOutlined,
} from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { api, type ExchangeRateDto, type WorkPeriod } from '../api'
import { PageHeader } from '../components/PageHeader'

interface PeriodFormValues {
  start: Dayjs
  end: Dayjs
}

interface RatesFormValues {
  rates: ExchangeRateDto[]
}

const rateFormatter = (value: number | undefined) =>
  `${new Intl.NumberFormat('vi-VN').format(value ?? 0)}`

const rateParser = (display: string | undefined) =>
  Number(display?.replace(/\./g, '') ?? 0)

export function SettingsPage() {
  const { message } = AntApp.useApp()
  const [form] = Form.useForm<{ periods: PeriodFormValues[] }>()
  const [ratesForm] = Form.useForm<RatesFormValues>()
  const [vaultRootPath, setVaultRootPath] = useState('')
  const [vaultDraft, setVaultDraft] = useState('')
  const [migrateVaultFiles, setMigrateVaultFiles] = useState(true)
  const [savingVaultRoot, setSavingVaultRoot] = useState(false)
  const [pickingFolder, setPickingFolder] = useState(false)
  const [autoLock, setAutoLock] = useState(10)
  const [autoLockSaved, setAutoLockSaved] = useState(10)
  const [savingAutoLock, setSavingAutoLock] = useState(false)
  const [coreVersion, setCoreVersion] = useState('…')
  const [saving, setSaving] = useState(false)
  const [savingRates, setSavingRates] = useState(false)
  const [exchangeRates, setExchangeRates] = useState<ExchangeRateDto[]>([])
  const [backingUp, setBackingUp] = useState(false)
  const [backupPath, setBackupPath] = useState<string | null>(null)

  useEffect(() => {
    api
      .getSettings()
      .then((settings) => {
        setVaultRootPath(settings.vaultRootPath)
        setVaultDraft(settings.vaultRootPath)
        setAutoLock(settings.vaultAutoLockMinutes ?? 10)
        setAutoLockSaved(settings.vaultAutoLockMinutes ?? 10)
        setExchangeRates(settings.exchangeRates ?? [])
        ratesForm.setFieldsValue({ rates: settings.exchangeRates ?? [] })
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
  }, [form, message, ratesForm])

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

  const pickVaultFolder = async () => {
    setPickingFolder(true)
    try {
      const picked = await api.pickFolder()
      if (picked) setVaultDraft(picked)
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không mở được hộp thoại chọn thư mục.')
    } finally {
      setPickingFolder(false)
    }
  }

  const saveVaultRoot = async () => {
    setSavingVaultRoot(true)
    try {
      const result = await api.updateVaultRoot(vaultDraft.trim(), migrateVaultFiles)
      setVaultRootPath(result.vaultRootPath)
      setVaultDraft(result.vaultRootPath)
      message.success(
        result.migratedFiles > 0
          ? `Đã đổi thư mục lưu và chuyển ${result.migratedFiles} file .vault sang ổ mới.`
          : 'Đã lưu thư mục lưu Kho tài liệu.',
      )
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không lưu được thư mục.')
    } finally {
      setSavingVaultRoot(false)
    }
  }

  const saveAutoLock = async () => {
    setSavingAutoLock(true)
    try {
      await api.updateVaultAutoLock(autoLock)
      setAutoLockSaved(autoLock)
      message.success('Đã lưu thời gian tự khóa Kho tài liệu.')
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không lưu được thời gian tự khóa.')
    } finally {
      setSavingAutoLock(false)
    }
  }

  const saveExchangeRates = async (values: RatesFormValues) => {
    setSavingRates(true)
    try {
      await api.updateExchangeRates(values.rates)
      message.success('Đã lưu tỷ giá. Số dư trên Tổng quan sẽ quy đổi theo tỷ giá mới.')
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không lưu được tỷ giá.')
    } finally {
      setSavingRates(false)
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
                <Typography.Text type="secondary">
                  Thư mục lưu file .vault. Máy nhiều ổ đĩa có thể trỏ sang ổ còn dung lượng.
                </Typography.Text>
                <Space.Compact style={{ width: '100%' }}>
                  <Input
                    value={vaultDraft}
                    onChange={(event) => setVaultDraft(event.target.value)}
                    placeholder="VD: D:\AetherisVault"
                    style={{ fontSize: 12 }}
                  />
                  <Button
                    icon={<FolderOpenOutlined />}
                    loading={pickingFolder}
                    onClick={() => pickVaultFolder()}
                  >
                    Chọn…
                  </Button>
                </Space.Compact>
                <Checkbox
                  checked={migrateVaultFiles}
                  onChange={(event) => setMigrateVaultFiles(event.target.checked)}
                >
                  <Typography.Text style={{ fontSize: 12 }}>
                    Chuyển các file .vault hiện có sang thư mục mới
                  </Typography.Text>
                </Checkbox>
                <Button
                  type="primary"
                  icon={<SaveOutlined />}
                  loading={savingVaultRoot}
                  disabled={!vaultDraft.trim() || vaultDraft.trim() === vaultRootPath}
                  onClick={() => saveVaultRoot()}
                >
                  Lưu vị trí
                </Button>
                {vaultDraft.trim() !== vaultRootPath && (
                  <Typography.Text type="warning" style={{ fontSize: 12 }}>
                    Đang dùng: {vaultRootPath || '—'}
                  </Typography.Text>
                )}
                <Space.Compact style={{ width: '100%' }}>
                  <InputNumber
                    min={1}
                    max={120}
                    value={autoLock}
                    onChange={(value) => setAutoLock(typeof value === 'number' ? value : 10)}
                    addonBefore="Tự khóa sau"
                    addonAfter="phút"
                    style={{ width: '100%' }}
                  />
                  <Button
                    loading={savingAutoLock}
                    disabled={autoLock === autoLockSaved}
                    onClick={() => saveAutoLock()}
                  >
                    Lưu
                  </Button>
                </Space.Compact>
                <Alert
                  type="info"
                  showIcon
                  message="Mật khẩu chính không được lưu. Nếu quên, tài liệu đã mã hóa không thể khôi phục."
                />
              </Space>
            </Card>

            <Card title="Tỷ giá quy đổi (sang VND)">
              <Space direction="vertical" size={12} style={{ width: '100%' }}>
                <Typography.Text type="secondary">
                  Tỷ giá tham khảo để quy đổi số dư ví ngoại tệ về VND trên Tổng quan. Bạn có thể
                  chỉnh theo tỷ giá thực tế.
                </Typography.Text>
                <Form form={ratesForm} onFinish={saveExchangeRates} layout="vertical">
                  {exchangeRates.map((rate, index) => (
                    <Form.Item
                      key={rate.currency}
                      name={['rates', index, 'rateToVnd']}
                      label={`1 ${rate.currency} = ? VND`}
                      rules={[{ required: true, message: 'Nhập tỷ giá.' }]}
                      style={{ marginBottom: 10 }}
                    >
                      <InputNumber
                        style={{ width: '100%' }}
                        min={1}
                        step={100}
                        formatter={rateFormatter}
                        parser={rateParser}
                      />
                    </Form.Item>
                  ))}
                  <Button
                    type="primary"
                    htmlType="submit"
                    icon={<SaveOutlined />}
                    loading={savingRates}
                  >
                    Lưu tỷ giá
                  </Button>
                </Form>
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
