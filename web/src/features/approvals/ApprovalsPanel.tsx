import type { PointerEventHandler } from 'react'
import type { WarehouseSnapshot } from '../../types/warehouse'
import { formatDateTime } from '../../utils/formatDateTime'
import type { useApprovals } from './useApprovals'

type ApprovalsPanelProps = {
  snapshot: WarehouseSnapshot | null
  error: string | null
  approvals: ReturnType<typeof useApprovals>
  userId: string
  isAdmin: boolean
  onRefresh: () => void
  onClose: () => void
  position: { x: number; y: number }
  onPointerDown: PointerEventHandler<HTMLElement>
  onPointerMove: PointerEventHandler<HTMLElement>
  onPointerUp: PointerEventHandler<HTMLElement>
  onPointerCancel: PointerEventHandler<HTMLElement>
}

export function ApprovalsPanel({
  snapshot,
  error,
  approvals,
  userId,
  isAdmin,
  onRefresh,
  onClose,
  position,
  onPointerDown,
  onPointerMove,
  onPointerUp,
  onPointerCancel,
}: ApprovalsPanelProps) {
  return (
    <section
      className="floating-window approvals-window"
      style={{ left: position.x, top: position.y }}
      aria-label="Pending approvals"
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
          <h2>Approvals ({snapshot?.pendingOperations.length ?? 0})</h2>
        </div>

        <div className="window-actions">
          <button
            className="window-close window-refresh"
            type="button"
            onClick={onRefresh}
            aria-label="Refresh approvals"
            title="Refresh approvals"
          >
            ↻
          </button>
          <button
            className="window-close"
            type="button"
            onClick={onClose}
            aria-label="Close approvals"
          >
            ×
          </button>
        </div>
      </header>

      <div className="approvals-content">
        {error ? (
          <p>Requests unavailable: {error}</p>
        ) : !snapshot ? (
          <p>Loading requests…</p>
        ) : snapshot.pendingOperations.length === 0 ? (
          <p>No requests awaiting approval.</p>
        ) : (
          <div className="approval-list">
            {snapshot.pendingOperations.map((operation) => {
              const isExpanded = approvals.expandedRequestId === operation.requestId

              return (
                <article className="approval-item" key={operation.requestId}>
                  <button
                    className="approval-summary"
                    type="button"
                    aria-expanded={isExpanded}
                    onClick={() => approvals.toggleRequest(operation.requestId)}
                  >
                    <span>{operation.operationType} · {operation.boxId}</span>
                    <strong>
                      {operation.operationType === 'Outbound'
                        ? operation.fromSlotId ?? '—'
                        : `${operation.fromSlotId ?? '—'} → ${operation.toSlotId ?? '—'}`}
                    </strong>
                    <span aria-hidden="true">{isExpanded ? '⌃' : '⌄'}</span>
                  </button>

                  {isExpanded && (
                    <div className="approval-details">
                      <p>Request ID: {operation.requestId}</p>
                      <p>Requested at: {formatDateTime(operation.createdAt)}</p>
                      {operation.operationType === 'Inbound' && (
                        <>
                          <p>Box name: {operation.displayName}</p>
                          <p>Category: {operation.category}</p>
                          <p>Quantity: {operation.quantity}</p>
                        </>
                      )}
                      <p>Requested by: {operation.requestedBy}</p>
                      <p>Request reason: {operation.reason?.trim() || '—'}</p>
                      {userId === operation.requestedBy && (
                        <div className="review-actions">
                          <button
                            className="review-button review-button-reject"
                            type="button"
                            disabled={approvals.reviewBusyId !== null}
                            onClick={() => {
                              if (window.confirm('Cancel this request?')) {
                                void approvals.submitReview(operation.requestId, 'cancel')
                              }
                            }}
                          >
                            Cancel request
                          </button>
                        </div>
                      )}
                      {isAdmin && userId !== operation.requestedBy && (
                        <>
                          <div className="review-actions">
                            <button
                              className="review-button review-button-approve"
                              type="button"
                              disabled={approvals.reviewBusyId !== null}
                              onClick={() => void approvals.submitReview(operation.requestId, 'approve')}
                            >
                              Approve
                            </button>
                            <button
                              className="review-button review-button-reject"
                              type="button"
                              disabled={approvals.reviewBusyId !== null}
                              aria-expanded={approvals.rejectingRequestId === operation.requestId}
                              onClick={() => approvals.toggleRejection(operation.requestId)}
                            >
                              Reject
                            </button>
                          </div>

                          {approvals.rejectingRequestId === operation.requestId && (
                            <div className="rejection-form">
                              <label htmlFor={`rejection-reason-${operation.requestId}`}>
                                Rejection reason
                              </label>
                              <textarea
                                id={`rejection-reason-${operation.requestId}`}
                                rows={3}
                                value={approvals.rejectionReason}
                                onChange={(event) => approvals.setRejectionReason(event.target.value)}
                                placeholder="Explain why this request is rejected"
                              />
                              <button
                                className="review-button review-button-reject"
                                type="button"
                                disabled={approvals.reviewBusyId !== null || !approvals.rejectionReason.trim()}
                                onClick={() => void approvals.submitReview(operation.requestId, 'reject')}
                              >
                                Confirm rejection
                              </button>
                            </div>
                          )}

                        </>
                      )}
                      {approvals.reviewError && (
                        <p className="review-error" role="alert">
                          {approvals.reviewError}
                        </p>
                      )}
                    </div>
                  )}
                </article>
              )
            })}
          </div>
        )}
      </div>
    </section>
  )
}
