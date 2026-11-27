import { statusLabels, type TaskStatus } from '../types'

export function TaskStatusBadge({ status }: { status: TaskStatus }) {
  return (
    <span className={`status-badge ${status}`}>
      <span className="status-dot" />
      {statusLabels[status]}
    </span>
  )
}
