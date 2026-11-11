import type { PointerEventHandler } from 'react'
import type { OperationRequest } from '../../types/warehouse'
import { formatDateTime } from '../../utils/formatDateTime'
import type { HistoryTab } from './useOperationHistory'

type HistoryPanelProps = {
  requests: OperationRequest[]
  loading: boolean
  error: string | null
  tab: HistoryTab
  onTabChange: (tab: HistoryTab) => void
  onRefresh: () => void
  onClose: () => void
  position: { x: number; y: number }
  onPointerDown: PointerEventHandler<HTMLElement>
  onPointerMove: PointerEventHandler<HTMLElement>
  onPointerUp: PointerEventHandler<HTMLElement>
  onPointerCancel: PointerEventHandler<HTMLElement>
}

export function HistoryPanel({
  requests,
  loading,
  error,
  tab,
  onTabChange,
  onRefresh,
  onClose,
  position,
  onPointerDown,
  onPointerMove,
  onPointerUp,
  onPointerCancel,
}: HistoryPanelProps) {
  const visibleRequests = requests.filter((request) => {
    if (tab === 'approved') {
      return request.status === 'Approved' || request.status === 'Applying'
    }
    if (tab === 'applied') return request.status === 'Applied'
    if (tab === 'rejected') return request.status === 'Rejected' || request.status === 'Cancelled'

    return request.status !== 'Draft' && request.status !== 'PendingApproval'
  })

  return (
    <section
      className="floating-window approvals-window"
      style={{ left: position.x, top: position.y }}
      aria-label="Operation history"
    >
      <header
        className="window-header"
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={onPointerCancel}
      >
        <div>
          <p className="window-eyebrow">Operation requests</p>
          <h2>History</h2>
        </div>

        <div className="window-actions">
          <button
            className="window-close window-refresh"
            type="button"
            onClick={onRefresh}
            aria-label="Refresh history"
            title="Refresh history"
          >
            ↻
          </button>
          <button
            className="window-close"
            type="button"
            onClick={onClose}
            aria-label="Close history"
          >
            ×
          </button>
        </div>
      </header>

      <div className="approvals-content">
        <div className="history-tabs">
          {(['all', 'approved', 'applied', 'rejected'] as const).map((item) => (
            <button
              key={item}
              type="button"
              className={tab === item
                ? 'history-tab history-tab-active'
                : 'history-tab'}
              aria-pressed={tab === item}
              onClick={() => onTabChange(item)}
            >
              {item.charAt(0).toUpperCase() + item.slice(1)}
            </button>
          ))}
        </div>

        {error ? (
          <p>History unavailable: {error}</p>
        ) : loading ? (
          <p>Loading history…</p>
        ) : visibleRequests.length === 0 ? (
          <p>No requests in this category.</p>
        ) : (
          <div className="approval-list">
            {visibleRequests.map((request) => (
              <article className="approval-item" key={request.requestId}>
                <div className="approval-summary">
                  <span>{request.operationType} · {request.boxId}</span>
                  <strong>
                    {request.operationType === 'Outbound'
                      ? request.fromSlotId ?? '—'
                      : `${request.fromSlotId ?? '—'} → ${request.toSlotId ?? '—'}`}
                  </strong>
                </div>
                <div className="approval-details">
                  <p>Status: {request.status}</p>
                  <p>Request ID: {request.requestId}</p>
                  <p>Requested by: {request.requestedBy}</p>
                  {request.reviewedBy && <p>Reviewed by: {request.reviewedBy}</p>}
                  {request.rejectionReason && (
                    <p>Rejection reason: {request.rejectionReason}</p>
                  )}
                  {request.failureReason && (
                    <p>Failure reason: {request.failureReason}</p>
                  )}
                  <p>Requested at: {formatDateTime(request.createdAt)}</p>
                  {request.reviewedAt && (
                    <p>Reviewed at: {formatDateTime(request.reviewedAt)}</p>
                  )}
                  {request.appliedAt && (
                    <p>Applied at: {formatDateTime(request.appliedAt)}</p>
                  )}
                </div>
              </article>
            ))}
          </div>
        )}
      </div>
    </section>
  )
}
