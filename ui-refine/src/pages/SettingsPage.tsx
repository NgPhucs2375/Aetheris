import { useEffect, useState } from 'react'
import {
  Alert,
  App as AntApp,
  Button,
  Card,
  Checkbox,
  Col,
  Descriptions,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Space,
  Tag,
  TimePicker,
  Typography,
} from 'antd'
import {
  DeleteOutlined,
  PlusOutlined,
  SaveOutlined,
  CloudDownloadOutlined,
  FolderOpenOutlined,
  SafetyCertificateOutlined,
} from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { api, formatBytes, type BackupManifestDto, type ExchangeRateDto, type LicenseStatusDto, type SystemDiagnosticsDto, type WorkPeriod } from '../api'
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
  const [appVersion, setAppVersion] = useState('1.2.0')
  const [logDirectory, setLogDirectory] = useState<string | null>(null)
  const [licenseStatus, setLicenseStatus] = useState<LicenseStatusDto | null>(null)
  const [licenseKeyInput, setLicenseKeyInput] = useState('')
  const [activatingLicense, setActivatingLicense] = useState(false)
  const [saving, setSaving] = useState(false)
  const [savingRates, setSavingRates] = useState(false)
  const [exchangeRates, setExchangeRates] = useState<ExchangeRateDto[]>([])
  const [backingUp, setBackingUp] = useState(false)
  const [backupPath, setBackupPath] = useState<string | null>(null)
  const [backupCandidate, setBackupCandidate] = useState<string | null>(null)
  const [backupManifest, setBackupManifest] = useState<BackupManifestDto | null>(null)
  const [inspectingBackup, setInspectingBackup] = useState(false)
  const [restoreConfirmOpen, setRestoreConfirmOpen] = useState(false)
  const [restoring, setRestoring] = useState(false)
  const [diagnostics, setDiagnostics] = useState<SystemDiagnosticsDto | null>(null)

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
      .then((result) => {
        setCoreVersion(result.version)
        if (result.appVersion) setAppVersion(result.appVersion)
        if (result.logDirectory) setLogDirectory(result.logDirectory)
      })
      .catch(() => setCoreVersion('không tải được'))
    api.systemDiagnostics().then(setDiagnostics).catch((reason: unknown) =>
      message.error(reason instanceof Error ? reason.message : 'Không tải được chẩn đoán hệ thống.'),
    )
    api.licenseStatus().then(setLicenseStatus).catch(() => undefined)
  }, [form, message, ratesForm])

  const activateLicense = async () => {
    const trimmed = licenseKeyInput.trim()
    if (!trimmed) {
      message.warning('Vui lòng nhập mã bản quyền (License Key).')
      return
    }
    setActivatingLicense(true)
    try {
      const updated = await api.activateLicense(trimmed)
      setLicenseStatus(updated)
      setLicenseKeyInput('')
      message.success(updated.statusLabel)
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không kích hoạt được bản quyền.')
    } finally {
      setActivatingLicense(false)
    }
  }

  const deactivateLicense = async () => {
    setActivatingLicense(true)
    try {
      const updated = await api.deactivateLicense()
      setLicenseStatus(updated)
      message.info('Đã gỡ mã bản quyền khỏi thiết bị này.')
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không gỡ được bản quyền.')
    } finally {
      setActivatingLicense(false)
    }
  }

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

  const inspectBackup = async () => {
    setInspectingBackup(true)
    setBackupCandidate(null)
    setBackupManifest(null)
    try {
      const path = await api.pickBackup()
      if (!path) return
      const manifest = await api.inspectBackup(path)
      setBackupCandidate(path)
      setBackupManifest(manifest)
      message.success('Bản sao lưu hợp lệ và đã được kiểm tra.')
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không thể kiểm tra bản sao lưu.')
    } finally {
      setInspectingBackup(false)
    }
  }

  const restoreBackup = async () => {
    if (!backupCandidate || !backupManifest) return
    setRestoring(true)
    try {
      const preRestoreBackup = await api.createBackup()
      setBackupPath(preRestoreBackup)
      await api.restoreBackup(backupCandidate)
      setRestoreConfirmOpen(false)
      message.success('Đã khôi phục dữ liệu. Hãy đóng và mở lại ứng dụng để nạp trạng thái mới.')
      setBackupCandidate(null)
      setBackupManifest(null)
    } catch (reason) {
      message.error(
        reason instanceof Error
          ? `Khôi phục đã dừng: ${reason.message}`
          : 'Khôi phục đã dừng do không thể tạo bản sao lưu an toàn.',
      )
    } finally {
      setRestoring(false)
    }
  }

  const resetSettings = () => {
    Modal.confirm({
      title: 'Khôi phục cài đặt mặc định?',
      content: 'Chỉ các tùy chọn cài đặt được đưa về mặc định; giao dịch và tài liệu không bị xóa.',
      okText: 'Khôi phục mặc định',
      cancelText: 'Hủy',
      onOk: async () => {
        try {
          await api.resetSettings()
          const settings = await api.getSettings()
          setVaultRootPath(settings.vaultRootPath)
          setVaultDraft(settings.vaultRootPath)
          setAutoLock(settings.vaultAutoLockMinutes)
          setAutoLockSaved(settings.vaultAutoLockMinutes)
          setExchangeRates(settings.exchangeRates)
          ratesForm.setFieldsValue({ rates: settings.exchangeRates })
          form.setFieldsValue({
            periods: settings.workHours.map((period) => ({
              start: dayjs(period.start, 'HH:mm'),
              end: dayjs(period.end, 'HH:mm'),
            })),
          })
          message.success('Đã khôi phục cài đặt mặc định.')
        } catch (reason) {
          message.error(reason instanceof Error ? reason.message : 'Không thể khôi phục cài đặt.')
          throw reason
        }
      },
    })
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
        <Col xs={24} lg={14}>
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
                        <Col xs={10}>
                          <Form.Item
                            name={[field.name, 'start']}
                            label={field.name === 0 ? 'Bắt đầu' : undefined}
                            rules={[{ required: true, message: 'Chọn giờ.' }]}
                            style={{ marginBottom: 8 }}
                          >
                            <TimePicker format="HH:mm" minuteStep={5} style={{ width: '100%' }} />
                          </Form.Item>
                        </Col>
                        <Col xs={10}>
                          <Form.Item
                            name={[field.name, 'end']}
                            label={field.name === 0 ? 'Kết thúc' : undefined}
                            rules={[{ required: true, message: 'Chọn giờ.' }]}
                            style={{ marginBottom: 8 }}
                          >
                            <TimePicker format="HH:mm" minuteStep={5} style={{ width: '100%' }} />
                          </Form.Item>
                        </Col>
                        <Col xs={4}>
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

        <Col xs={24} lg={10}>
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
                  ZIP trong thư mục hồ sơ người dùng: PersonalWorkspace\Backups.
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
                <Button
                  icon={<SafetyCertificateOutlined />}
                  loading={inspectingBackup}
                  onClick={() => inspectBackup()}
                >
                  Kiểm tra & khôi phục từ ZIP…
                </Button>
                {backupManifest && backupCandidate && (
                  <Card size="small" title="Bản sao lưu đã kiểm tra">
                    <Typography.Text code style={{ wordBreak: 'break-all' }}>
                      {backupCandidate}
                    </Typography.Text>
                    <Descriptions size="small" column={1} style={{ marginTop: 10 }}>
                      <Descriptions.Item label="Tạo lúc">
                        {dayjs(backupManifest.createdAtUtc).format('DD/MM/YYYY HH:mm')}
                      </Descriptions.Item>
                      <Descriptions.Item label="Phiên bản dữ liệu">
                        {backupManifest.schemaVersion}
                      </Descriptions.Item>
                      <Descriptions.Item label="Nội dung">
                        {backupManifest.walletCount} ví · {backupManifest.transactionCount} giao dịch ·{' '}
                        {backupManifest.documentCount} tài liệu · {backupManifest.taskCount} công việc
                      </Descriptions.Item>
                      <Descriptions.Item label="Kích thước">
                        {formatBytes(backupManifest.totalSizeBytes)}
                      </Descriptions.Item>
                    </Descriptions>
                    <Button danger onClick={() => setRestoreConfirmOpen(true)}>
                      Khôi phục bản sao lưu này…
                    </Button>
                  </Card>
                )}
              </Space>
            </Card>

            <Card title="Bản quyền (License)">
              <Space direction="vertical" size={12} style={{ width: '100%' }}>
                <Space wrap>
                  <Typography.Text>Trạng thái:</Typography.Text>
                  {licenseStatus ? (
                    <Tag color={licenseStatus.isLicensed ? 'success' : licenseStatus.isTrialActive ? 'processing' : 'warning'}>
                      {licenseStatus.statusLabel}
                    </Tag>
                  ) : (
                    <Tag>Đang kiểm tra…</Tag>
                  )}
                </Space>
                {licenseStatus?.isLicensed ? (
                  <Space direction="vertical" size={8} style={{ width: '100%' }}>
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      Gói: <b>{licenseStatus.tier}</b> · Email: <b>{licenseStatus.licenseeEmail}</b>
                      {licenseStatus.expiresAtUtc
                        ? ` · Hết hạn: ${dayjs(licenseStatus.expiresAtUtc).format('DD/MM/YYYY')}`
                        : ' · Vĩnh viễn'}
                    </Typography.Text>
                    <Button danger loading={activatingLicense} onClick={deactivateLicense}>
                      Gỡ bản quyền khỏi máy này
                    </Button>
                  </Space>
                ) : (
                  <Space.Compact style={{ width: '100%' }}>
                    <Input
                      value={licenseKeyInput}
                      onChange={(event) => setLicenseKeyInput(event.target.value)}
                      placeholder="Dán mã bản quyền AETH-..."
                      disabled={activatingLicense}
                      onPressEnter={() => void activateLicense()}
                    />
                    <Button type="primary" loading={activatingLicense} onClick={() => void activateLicense()}>
                      Kích hoạt
                    </Button>
                  </Space.Compact>
                )}
              </Space>
            </Card>

            <Card title="Hệ thống & Pháp lý">
              <Space direction="vertical" size={8}>
                <Typography.Text>
                  Phiên bản: <b>Aetheris v{appVersion}</b> · Native core: <b>personal_core v{coreVersion}</b>
                </Typography.Text>
                <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                  SQLite bật WAL (lưu tại %LOCALAPPDATA%\Aetheris\workspace.db hoặc cạnh file exe ở chế độ portable). Dữ liệu 100% ngoại tuyến trên máy bạn.
                </Typography.Text>
                {logDirectory && (
                  <Typography.Text type="secondary" style={{ fontSize: 12, wordBreak: 'break-all' }}>
                    Nhật ký lỗi cục bộ: {logDirectory}
                  </Typography.Text>
                )}
                {diagnostics && (
                  <Descriptions size="small" column={1}>
                    <Descriptions.Item label="Dung lượng trống">
                      {formatBytes(diagnostics.availableDiskFreeBytes)}
                    </Descriptions.Item>
                    <Descriptions.Item label="Tệp Vault">
                      {diagnostics.physicalVaultFilesOnDisk} trên ổ / {diagnostics.activeDocumentsInDb} trong cơ sở dữ liệu
                    </Descriptions.Item>
                    <Descriptions.Item label="Tệp thiếu / mồ côi">
                      {diagnostics.missingPhysicalFilesCount} / {diagnostics.orphanPhysicalFilesCount}
                    </Descriptions.Item>
                    <Descriptions.Item label="Thư mục Vault">
                      {diagnostics.vaultRootPath}
                    </Descriptions.Item>
                  </Descriptions>
                )}
                <Button onClick={resetSettings}>Khôi phục cài đặt mặc định</Button>
              </Space>
            </Card>
          </Space>
        </Col>
      </Row>
      <Modal
        title="Xác nhận khôi phục bản sao lưu"
        open={restoreConfirmOpen}
        onCancel={() => !restoring && setRestoreConfirmOpen(false)}
        onOk={() => restoreBackup()}
        okText="Tạo bản sao lưu hiện tại rồi khôi phục"
        cancelText="Hủy"
        okButtonProps={{ danger: true }}
        confirmLoading={restoring}
        maskClosable={!restoring}
      >
        <Alert
          type="warning"
          showIcon
          message="Dữ liệu hiện tại sẽ được thay thế."
          description="Trước tiên ứng dụng sẽ tạo một bản sao lưu mới. Nếu không tạo được bản sao lưu này, quá trình khôi phục sẽ dừng và dữ liệu hiện tại được giữ nguyên."
        />
        <Typography.Paragraph style={{ marginTop: 12, wordBreak: 'break-all' }}>
          Tệp: {backupCandidate}
        </Typography.Paragraph>
      </Modal>
    </Space>
  )
}
