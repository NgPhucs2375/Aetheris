import { useEffect, useState } from 'react'
import { App as AntApp, Button, Modal, Spin, Typography } from 'antd'
import { DownloadOutlined, ExportOutlined } from '@ant-design/icons'
import { api, downloadBase64, type VaultDocumentDto, type VaultPreviewDto } from '../../api'

interface PreviewModalProps {
  target: VaultDocumentDto | null
  password: string | null
  onClose: () => void
}

function isCodeLike(contentType: string, fileName: string): boolean {
  if (contentType.startsWith('text/')) return true
  if (/json|javascript|xml|yaml/.test(contentType)) return true
  return /\.(json|js|jsx|ts|tsx|css|html?|xml|ya?ml|md|txt|csv|log|ini|toml)$/i.test(fileName)
}

function decodeUtf8(contentBase64: string): string {
  try {
    const raw = atob(contentBase64)
    const bytes = new Uint8Array(raw.length)
    for (let index = 0; index < raw.length; index++) bytes[index] = raw.charCodeAt(index)
    return new TextDecoder().decode(bytes)
  } catch {
    return '[Không giải mã được nội dung văn bản]'
  }
}

export function PreviewModal({ target, password, onClose }: PreviewModalProps) {
  const { message } = AntApp.useApp()
  const [loaded, setLoaded] = useState<{ id: string; data: VaultPreviewDto | null } | null>(null)

  const open = target !== null && password !== null
  const data = target && loaded?.id === target.id ? loaded.data : null
  const loading = open && loaded?.id !== target?.id

  useEffect(() => {
    if (!target || !password) {
      return
    }
    let cancelled = false
    api
      .previewVault(target.id, password)
      .then((res) => {
        if (!cancelled) setLoaded({ id: target.id, data: res })
      })
      .catch((reason) => {
        if (!cancelled) {
          setLoaded({ id: target.id, data: null })
          message.error(reason instanceof Error ? reason.message : 'Không xem trước được tài liệu.')
        }
      })
    return () => {
      cancelled = true
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [target, password])

  const dataUrl = data ? `data:${data.contentType};base64,${data.base64}` : ''

  const openExternal = async () => {
    if (!target || !password) return
    try {
      await api.openVaultExternal(target.id, password)
      message.success('Đã mở tài liệu bằng ứng dụng mặc định của Windows.')
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không mở được bằng ứng dụng ngoài.')
    }
  }

  return (
    <Modal
      title={data ? `Xem trước — ${data.fileName}` : 'Xem trước tài liệu'}
      open={open}
      onCancel={onClose}
      footer={null}
      width={900}
    >
      {loading && (
        <div style={{ textAlign: 'center', padding: 48 }}>
          <Spin size="large" />
          <Typography.Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
            Đang giải mã và đối chiếu SHA-256…
          </Typography.Paragraph>
        </div>
      )}
      {!loading && data && data.contentType.startsWith('image/') && (
        <img
          src={dataUrl}
          alt={data.fileName}
          style={{ maxWidth: '100%', display: 'block', margin: '0 auto' }}
        />
      )}
      {!loading && data && data.contentType === 'application/pdf' && (
        <iframe src={dataUrl} title={data.fileName} style={{ width: '100%', height: '70vh', border: 'none' }} />
      )}
      {!loading && data && isCodeLike(data.contentType, data.fileName) && (
        <pre
          style={{
            maxHeight: '60vh',
            overflow: 'auto',
            background: '#F7F7FA',
            border: '1px solid var(--pw-border)',
            borderRadius: 8,
            padding: 16,
            whiteSpace: 'pre-wrap',
            wordBreak: 'break-word',
            margin: 0,
            fontSize: 13,
          }}
        >
          {decodeUtf8(data.base64)}
        </pre>
      )}
      {!loading && data && !data.contentType.startsWith('image/') && data.contentType !== 'application/pdf' && !isCodeLike(data.contentType, data.fileName) && (
        <div style={{ textAlign: 'center', padding: 24 }}>
          <Typography.Paragraph type="secondary">
            Không xem trước trực tiếp được định dạng này. Tải xuống để mở bằng ứng dụng phù hợp.
          </Typography.Paragraph>
          <Button
            type="primary"
            icon={<DownloadOutlined />}
            onClick={() => downloadBase64(data.base64, data.fileName)}
          >
            Tải xuống
          </Button>
        </div>
      )}
      {!loading && !data && (
        <Typography.Paragraph type="secondary" style={{ textAlign: 'center', padding: 24 }}>
          Không thể tải bản xem trước.
        </Typography.Paragraph>
      )}
      {!loading && data && (
        <div style={{ textAlign: 'right', marginTop: 12 }}>
          <Button icon={<ExportOutlined />} onClick={() => openExternal()}>
            Mở bằng ứng dụng ngoài
          </Button>
        </div>
      )}
    </Modal>
  )
}
