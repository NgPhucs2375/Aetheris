import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Alert, App as AntApp, Button, Card, Col, Input, Row, Space, Statistic, Typography } from 'antd'
import {
  InboxOutlined,
  KeyOutlined,
  LockOutlined,
  ReloadOutlined,
  SafetyCertificateOutlined,
} from '@ant-design/icons'
import {
  api,
  formatBytes,
  type VaultDocumentDto,
  type VaultIntegrityDto,
  type VaultSearchResultDto,
  type VaultSummaryDto,
} from '../api'
import { PageHeader } from '../components/PageHeader'
import { ImportModal } from './vault/ImportModal'
import { DocumentTable } from './vault/DocumentTable'
import { EditDocumentDialog, ExportDialog } from './vault/DocumentDialogs'
import { PreviewModal } from './vault/PreviewModal'
import { IntegrityModal } from './vault/IntegrityModal'
import { UnlockCard } from './vault/UnlockCard'
import { UnlockModal } from './vault/UnlockModal'
import { ChangePasswordModal } from './vault/ChangePasswordModal'

type PendingAction =
  | { kind: 'preview'; target: VaultDocumentDto }
  | { kind: 'export'; target: VaultDocumentDto }
  | { kind: 'integrity' }
  | null

export function VaultPage() {
  const { message, modal } = AntApp.useApp()

  const [documents, setDocuments] = useState<VaultDocumentDto[]>([])
  const [vaultSummary, setVaultSummary] = useState<VaultSummaryDto | null>(null)
  const [summaryError, setSummaryError] = useState<string | null>(null)
  const [password, setPassword] = useState<string | null>(null)
  const [autoLockMinutes, setAutoLockMinutes] = useState(10)

  const [statusFilter, setStatusFilter] = useState<number | undefined>()
  const [folderFilter, setFolderFilter] = useState<string | undefined>()
  const [tagFilter, setTagFilter] = useState<string | undefined>()

  const [ftsQuery, setFtsQuery] = useState('')
  const [ftsResults, setFtsResults] = useState<VaultSearchResultDto[] | null>(null)
  const [ftsLoading, setFtsLoading] = useState(false)
  const [highlightId, setHighlightId] = useState<string | null>(null)
  const highlightTimer = useRef<number | null>(null)

  const [importOpen, setImportOpen] = useState(false)
  const [exportTarget, setExportTarget] = useState<VaultDocumentDto | null>(null)
  const [editTarget, setEditTarget] = useState<VaultDocumentDto | null>(null)
  const [previewTarget, setPreviewTarget] = useState<VaultDocumentDto | null>(null)
  const [integrityLoading, setIntegrityLoading] = useState(false)
  const [integrityResults, setIntegrityResults] = useState<VaultIntegrityDto[] | null>(null)
  const [unlockOpen, setUnlockOpen] = useState(false)
  const [changePasswordOpen, setChangePasswordOpen] = useState(false)
  const [pendingAction, setPendingAction] = useState<PendingAction>(null)

  const fail = useCallback(
    (reason: unknown) => message.error(reason instanceof Error ? reason.message : 'Đã có lỗi xảy ra.'),
    [message],
  )

  const load = useCallback(async () => {
    try {
      const [vaultDocuments, summary] = await Promise.all([api.vault(), api.vaultSummary()])
      setDocuments(vaultDocuments)
      setVaultSummary(summary)
      setSummaryError(null)
    } catch (reason) {
      setSummaryError(reason instanceof Error ? reason.message : 'Không tải được thông tin kho.')
      fail(reason)
    }
  }, [fail])

  useEffect(() => {
    let cancelled = false
    Promise.all([api.vault(), api.vaultSummary()])
      .then(([vaultDocuments, summary]) => {
        if (cancelled) return
        setDocuments(vaultDocuments)
        setVaultSummary(summary)
        setSummaryError(null)
      })
      .catch((reason) => {
        if (cancelled) return
        setSummaryError(reason instanceof Error ? reason.message : 'Không tải được thông tin kho.')
        fail(reason)
      })
    return () => {
      cancelled = true
    }
  }, [fail])

  useEffect(() => {
    api
      .getSettings()
      .then((settings) => {
        if (settings.vaultAutoLockMinutes > 0) setAutoLockMinutes(settings.vaultAutoLockMinutes)
      })
      .catch(() => undefined)
  }, [])

  useEffect(() => {
    if (!password) return
    const lock = () => {
      setPassword(null)
      message.info(`Kho tài liệu đã tự khóa sau ${autoLockMinutes} phút không hoạt động.`)
    }
    let timer = window.setTimeout(lock, autoLockMinutes * 60_000)
    const reset = () => {
      window.clearTimeout(timer)
      timer = window.setTimeout(lock, autoLockMinutes * 60_000)
    }
    const events = ['pointerdown', 'keydown', 'wheel'] as const
    events.forEach((name) => window.addEventListener(name, reset, { passive: true }))
    return () => {
      window.clearTimeout(timer)
      events.forEach((name) => window.removeEventListener(name, reset))
    }
  }, [password, autoLockMinutes, message])

  useEffect(() => {
    const query = ftsQuery.trim()
    if (!query) {
      return
    }
    const timer = window.setTimeout(() => {
      setFtsLoading(true)
      api
        .searchVault(query)
        .then(setFtsResults)
        .catch((reason) => {
          setFtsResults([])
          fail(reason)
        })
        .finally(() => setFtsLoading(false))
    }, 400)
    return () => window.clearTimeout(timer)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [ftsQuery])

  useEffect(
    () => () => {
      if (highlightTimer.current !== null) window.clearTimeout(highlightTimer.current)
    },
    [],
  )

  const allTags = useMemo(() => {
    const tags = new Set<string>()
    documents.forEach((document) => {
      ;(document.tags ?? '')
        .split(',')
        .map((tag) => tag.trim())
        .filter(Boolean)
        .forEach((tag) => tags.add(tag))
    })
    return [...tags].sort()
  }, [documents])

  const folderOptions = useMemo(() => {
    const folders = new Set<string>()
    documents.forEach((document) => {
      if (document.folder) folders.add(document.folder)
    })
    return [...folders].sort()
  }, [documents])

  const filtered = useMemo(() => {
    return documents.filter((document) => {
      if (statusFilter !== undefined && document.status !== statusFilter) return false
      if (folderFilter !== undefined && document.folder !== folderFilter) return false
      if (tagFilter !== undefined) {
        const documentTags = (document.tags ?? '')
          .split(',')
          .map((tag) => tag.trim().toLowerCase())
        if (!documentTags.includes(tagFilter.toLowerCase())) return false
      }
      if (ftsResults !== null && !ftsResults.some((result) => result.id === document.id)) {
        return false
      }
      return true
    })
  }, [documents, statusFilter, folderFilter, tagFilter, ftsResults])

  const stats = useMemo(() => {
    const visible = documents.filter((document) => document.status !== 4)
    const original = visible.reduce((total, document) => total + document.originalSizeBytes, 0)
    const encrypted = visible.reduce((total, document) => total + document.encryptedSizeBytes, 0)
    const savings = original > 0 ? Math.round((1 - encrypted / original) * 100) : 0
    return { count: visible.length, original, encrypted, savings }
  }, [documents])

  const runIntegrity = async (pwd: string) => {
    setIntegrityLoading(true)
    setIntegrityResults(null)
    try {
      const results = await api.checkVaultIntegrity(pwd)
      setIntegrityResults(results)
    } catch (reason) {
      fail(reason)
    } finally {
      setIntegrityLoading(false)
    }
  }

  const withPassword = (action: Exclude<PendingAction, null>) => {
    if (password) {
      if (action.kind === 'preview') setPreviewTarget(action.target)
      if (action.kind === 'export') setExportTarget(action.target)
      if (action.kind === 'integrity') runIntegrity(password)
      return
    }
    setPendingAction(action)
    setUnlockOpen(true)
  }

  const handleUnlocked = (pwd: string) => {
    setPassword(pwd)
    setUnlockOpen(false)
    const pending = pendingAction
    setPendingAction(null)
    if (!pending) return
    if (pending.kind === 'preview') setPreviewTarget(pending.target)
    if (pending.kind === 'export') setExportTarget(pending.target)
    if (pending.kind === 'integrity') runIntegrity(pwd)
  }

  const closeSearch = () => {
    setFtsQuery('')
    setFtsResults(null)
    setFtsLoading(false)
  }

  const handlePickResult = (id: string) => {
    setHighlightId(id)
    document.getElementById(`vault-row-${id}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' })
    if (highlightTimer.current !== null) window.clearTimeout(highlightTimer.current)
    highlightTimer.current = window.setTimeout(() => setHighlightId(null), 2500)
  }

  const handleAction = async (document: VaultDocumentDto, key: string) => {
    if (key === 'preview') {
      withPassword({ kind: 'preview', target: document })
      return
    }
    if (key === 'export') {
      withPassword({ kind: 'export', target: document })
      return
    }
    if (key === 'edit') {
      setEditTarget(document)
      return
    }
    if (key === 'archive') {
      modal.confirm({
        title: 'Lưu trữ tài liệu?',
        content: 'Tài liệu chuyển sang trạng thái Lưu trữ (Archived) và vẫn giải mã được.',
        okText: 'Lưu trữ',
        cancelText: 'Hủy',
        onOk: async () => {
          try {
            await api.archiveVault(document.id)
            message.success('Đã lưu trữ tài liệu.')
            load()
          } catch (reason) {
            fail(reason)
          }
        },
      })
      return
    }
    if (key === 'purge') {
      modal.confirm({
        title: 'Xóa vĩnh viễn tài liệu?',
        content:
          'File .vault trên ổ đĩa sẽ bị xóa. Hành động này không thể hoàn tác — hãy chắc chắn bạn đã sao lưu nếu cần.',
        okText: 'Xóa vĩnh viễn',
        okButtonProps: { danger: true },
        cancelText: 'Hủy',
        onOk: async () => {
          try {
            await api.purgeVault(document.id)
            message.success('Đã xóa vĩnh viễn tài liệu.')
            load()
          } catch (reason) {
            fail(reason)
          }
        },
      })
    }
  }

  return (
    <Space direction="vertical" size={20} style={{ width: '100%' }}>
      <PageHeader
        title="Kho tài liệu"
        subtitle="Nén Zstd + mã hóa AES-256-GCM trong Rust core, metadata lưu SQLite"
        extra={
          <Space wrap>
            <Input.Search
              allowClear
              placeholder="Tìm toàn văn trong tài liệu"
              style={{ width: 240 }}
              value={ftsQuery}
              onChange={(event) => setFtsQuery(event.target.value)}
              onSearch={setFtsQuery}
            />
            {password && (
              <Button icon={<LockOutlined />} onClick={() => setPassword(null)}>
                Khóa
              </Button>
            )}
            {vaultSummary?.isMasterPasswordConfigured && (
              <Button icon={<KeyOutlined />} onClick={() => setChangePasswordOpen(true)}>
                Đổi mật khẩu
              </Button>
            )}
            <Button
              icon={<SafetyCertificateOutlined />}
              loading={integrityLoading}
              onClick={() => withPassword({ kind: 'integrity' })}
            >
              Kiểm tra toàn vẹn
            </Button>
            <Button icon={<ReloadOutlined />} onClick={load}>
              Làm mới
            </Button>
          </Space>
        }
      />

      {summaryError && (
        <Alert type="error" showIcon message="Không tải được trạng thái bảo mật" description={summaryError} />
      )}
      {password === null &&
        (vaultSummary ? (
          <UnlockCard
            isConfigured={vaultSummary.isMasterPasswordConfigured}
            onUnlocked={(pwd) => {
              setPassword(pwd)
              setVaultSummary({ ...vaultSummary, isMasterPasswordConfigured: true })
            }}
          />
        ) : (
          <Card loading={!summaryError} />
        ))}

      <Row gutter={16}>
        <Col xs={12} md={6}>
          <Card>
            <Statistic title="Tài liệu" value={stats.count} />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card>
            <Statistic title="Dung lượng gốc" value={formatBytes(stats.original)} />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card>
            <Statistic title="Sau nén + mã hóa" value={formatBytes(stats.encrypted)} />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card>
            <Statistic
              title="Tiết kiệm dung lượng"
              value={`${Math.max(0, stats.savings)}%`}
              valueStyle={{ color: '#12B76A' }}
            />
          </Card>
        </Col>
      </Row>

      <Row gutter={16}>
        <Col xs={24} lg={14}>
          <Card title="Thêm tài liệu" styles={{ body: { minHeight: 140 } }}>
            <Space direction="vertical" size={12} style={{ width: '100%' }}>
              <Button
                type="primary"
                size="large"
                icon={<InboxOutlined />}
                block
                onClick={() => setImportOpen(true)}
              >
                Chọn file để mã hóa (hỗ trợ nhiều file)
              </Button>
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                File gốc không được lưu dạng rõ — chỉ file .vault đã mã hóa. Nội dung văn bản được
                trích xuất để tìm kiếm toàn văn.
              </Typography.Text>
            </Space>
          </Card>
        </Col>
        <Col xs={24} lg={10}>
          <Card title="Bảo mật" styles={{ body: { minHeight: 140 } }}>
            <Space direction="vertical" size={10}>
              <Typography.Text>
                Khóa mã hóa được dẫn xuất từ mật khẩu chính bằng <b>Argon2id</b>; chỉ salt được lưu.
              </Typography.Text>
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Mỗi lần giải mã đều đối chiếu SHA-256 để phát hiện file bị hỏng hoặc can thiệp.
                Không có cách khôi phục nếu quên mật khẩu.
              </Typography.Text>
            </Space>
          </Card>
        </Col>
      </Row>

      <Row gutter={16}>
        <Col xs={24} md={6}>
          <Card size="small" title="Thư mục">
            <Space direction="vertical" size={2} style={{ width: '100%' }}>
              <Button
                type={folderFilter === undefined ? 'primary' : 'text'}
                block
                style={{ textAlign: 'left', justifyContent: 'flex-start' }}
                onClick={() => setFolderFilter(undefined)}
              >
                Tất cả ({documents.length})
              </Button>
              {folderOptions.map((folder) => {
                const count = documents.filter((document) => document.folder === folder).length
                return (
                  <Button
                    key={folder}
                    type={folderFilter === folder ? 'primary' : 'text'}
                    block
                    style={{ textAlign: 'left', justifyContent: 'flex-start' }}
                    onClick={() => setFolderFilter(folder)}
                  >
                    {folder} ({count})
                  </Button>
                )
              })}
              {folderOptions.length === 0 && (
                <Typography.Text type="secondary" style={{ fontSize: 12, padding: '4px 8px' }}>
                  Chưa có thư mục nào.
                </Typography.Text>
              )}
            </Space>
          </Card>
        </Col>
        <Col xs={24} md={18}>
          <DocumentTable
            documents={filtered}
            folderOptions={folderOptions}
            tagOptions={allTags}
            statusFilter={statusFilter}
            onStatusFilter={setStatusFilter}
            folderFilter={folderFilter}
            onFolderFilter={setFolderFilter}
            tagFilter={tagFilter}
            onTagFilter={setTagFilter}
            ftsQuery={ftsQuery}
            ftsResults={ftsQuery.trim() ? ftsResults : null}
            ftsLoading={ftsQuery.trim() ? ftsLoading : false}
            onCloseSearch={closeSearch}
            onPickResult={handlePickResult}
            highlightId={highlightId}
            onAction={(document, key) => handleAction(document, key).catch(fail)}
          />
        </Col>
      </Row>

      <ImportModal open={importOpen} onClose={() => setImportOpen(false)} onImported={load} />
      <ExportDialog
        target={exportTarget}
        sessionPassword={password}
        onClose={() => setExportTarget(null)}
      />
      <EditDocumentDialog target={editTarget} onClose={() => setEditTarget(null)} onSaved={load} />
      <PreviewModal target={previewTarget} password={password} onClose={() => setPreviewTarget(null)} />
      <IntegrityModal
        open={integrityLoading || integrityResults !== null}
        loading={integrityLoading}
        results={integrityResults}
        onClose={() => setIntegrityResults(null)}
      />
      <UnlockModal
        open={unlockOpen}
        isConfigured={vaultSummary?.isMasterPasswordConfigured ?? true}
        onClose={() => {
          setUnlockOpen(false)
          setPendingAction(null)
        }}
        onUnlocked={handleUnlocked}
      />
      <ChangePasswordModal
        open={changePasswordOpen}
        onClose={() => setChangePasswordOpen(false)}
        onChanged={(newPassword) => {
          if (password !== null) {
            setPassword(newPassword)
          }
          void load()
        }}
      />
    </Space>
  )
}
