import { List, Modal, Space, Spin, Tag, Typography } from 'antd'
import { CheckCircleFilled, CloseCircleFilled } from '@ant-design/icons'
import type { VaultIntegrityDto } from '../../api'

interface IntegrityModalProps {
  open: boolean
  loading: boolean
  results: VaultIntegrityDto[] | null
  onClose: () => void
}

export function IntegrityModal({ open, loading, results, onClose }: IntegrityModalProps) {
  const okCount = results ? results.filter((item) => item.ok).length : 0

  return (
    <Modal title="Kiểm tra toàn vẹn" open={open} onCancel={onClose} footer={null} width={640}>
      {loading && (
        <div style={{ textAlign: 'center', padding: 48 }}>
          <Spin size="large" />
          <Typography.Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
            Đang giải mã và đối chiếu SHA-256 từng tài liệu…
          </Typography.Paragraph>
        </div>
      )}
      {!loading && results && (
        <>
          <Typography.Paragraph strong style={{ marginBottom: 8 }}>
            <Tag color={okCount === results.length ? 'green' : 'red'}>
              {okCount}/{results.length} tài liệu nguyên vẹn
            </Tag>
          </Typography.Paragraph>
          <List
            size="small"
            dataSource={results}
            renderItem={(item) => (
              <List.Item>
                <Space>
                  {item.ok ? (
                    <CheckCircleFilled style={{ color: '#12B76A' }} />
                  ) : (
                    <CloseCircleFilled style={{ color: '#F04438' }} />
                  )}
                  <Typography.Text strong>{item.title}</Typography.Text>
                  {item.message && (
                    <Typography.Text type="secondary">— {item.message}</Typography.Text>
                  )}
                </Space>
              </List.Item>
            )}
          />
        </>
      )}
    </Modal>
  )
}
