import { Alert, App as AntApp, Modal, Table, Typography } from 'antd'
import dayjs from 'dayjs'
import { api, type SchedulePreviewDto, type TaskDto } from '../../api'

interface PreviewModalProps {
  preview: SchedulePreviewDto | null
  tasks: TaskDto[]
  onClose: () => void
  onApplied: () => void
}

export function PreviewModal({ preview, tasks, onClose, onApplied }: PreviewModalProps) {
  const { message } = AntApp.useApp()
  const taskById = new Map(tasks.map((task) => [task.id, task]))

  const apply = async () => {
    if (!preview) return
    try {
      const count = await api.applySchedule(preview.assignments)
      message.success(`Đã xếp ${count} công việc vào lịch tuần.`)
      onClose()
      onApplied()
    } catch (reason) {
      message.error(reason instanceof Error ? reason.message : 'Không áp dụng được lịch.')
    }
  }

  return (
    <Modal
      title="Xem trước lịch tuần"
      open={preview !== null}
      onCancel={onClose}
      onOk={() => apply()}
      okText="Áp dụng vào lịch"
      cancelText="Đóng"
      width={640}
    >
      {preview && (
        <>
          {preview.unassigned.length > 0 && (
            <Alert
              type="warning"
              showIcon
              style={{ marginBottom: 12 }}
              message={`${preview.unassigned.length} công việc không xếp được: ${preview.unassigned
                .map((id) => taskById.get(id)?.title ?? id)
                .join(', ')}`}
            />
          )}
          <Table
            size="small"
            rowKey="taskId"
            pagination={false}
            dataSource={preview.assignments}
            locale={{
              emptyText: (
                <Typography.Text type="secondary">
                  Không có khoảng trống phù hợp trong 7 ngày tới.
                </Typography.Text>
              ),
            }}
            columns={[
              {
                title: 'Công việc',
                dataIndex: 'taskId',
                render: (value: string) => taskById.get(value)?.title ?? value,
              },
              {
                title: 'Thời gian',
                dataIndex: 'startMs',
                render: (value: number, record) =>
                  `${dayjs(value).format('dddd HH:mm')} → ${dayjs(record.endMs).format('HH:mm')}`,
              },
            ]}
          />
        </>
      )}
    </Modal>
  )
}
