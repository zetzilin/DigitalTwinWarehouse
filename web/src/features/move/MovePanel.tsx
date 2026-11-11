import type { PointerEventHandler } from 'react'
import { DestinationSlotPicker } from '../slots/DestinationSlotPicker'
import type { useMoveFlow } from './useMoveFlow'

type MovePanelProps = {
  move: ReturnType<typeof useMoveFlow>
  onClose: () => void
  position: { x: number; y: number }
  onPointerDown: PointerEventHandler<HTMLElement>
  onPointerMove: PointerEventHandler<HTMLElement>
  onPointerUp: PointerEventHandler<HTMLElement>
  onPointerCancel: PointerEventHandler<HTMLElement>
}

export function MovePanel({
  move,
  onClose,
  position,
  onPointerDown,
  onPointerMove,
  onPointerUp,
  onPointerCancel,
}: MovePanelProps) {
  return (
    <section
      className="floating-window approvals-window move-picker-window"
      style={{ left: position.x, top: position.y }}
      aria-label="Move box"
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
          <h2>Move box</h2>
        </div>
        <button
          className="window-close"
          type="button"
          onClick={onClose}
          disabled={move.submitBusy}
          aria-label="Close move"
        >
          ×
        </button>
      </header>

      <div className="approvals-content">
        {move.slotsLoading && <p role="status">Loading destination slots...</p>}
        {move.slotsError && <p role="alert">{move.slotsError}</p>}

        {move.activeBoxId && (
          <div className="move-picker">
            <div className="move-picker-source">
              <strong>
                {move.movingBox?.boxId ?? move.activeBoxId}
                {' · '}
                {move.movingBox?.displayName || 'Unnamed box'}
              </strong>
              <span>Current location: {move.movingBox?.currentSlotId ?? '—'}</span>
            </div>

            {move.reviewOpen ? (
              <>
                <h3>Review move</h3>
                <div className="move-picker-target">
                  <span>From</span>
                  <strong>{move.movingBox?.currentSlotId ?? '—'}</strong>
                  <span>To</span>
                  <strong>{move.destination.slotId}</strong>
                  <span>Reason</span>
                  <p className="move-review-reason">{move.reason.trim()}</p>
                </div>
                <div className="move-picker-footer">
                  <button type="button" onClick={() => move.setReviewOpen(false)}>
                    Back
                  </button>
                  <button
                    type="button"
                    disabled={move.submitBusy}
                    onClick={() => void move.submitMoveRequest()}
                  >
                    {move.submitBusy ? 'Submitting...' : 'Submit request'}
                  </button>
                </div>
              </>
            ) : (
              <>
                <h3>Choose destination</h3>

                <DestinationSlotPicker
                  slots={move.slots}
                  destination={move.destination}
                  sourceSlotId={move.movingBox?.currentSlotId}
                  selectGroup={move.selectGroup}
                  selectRack={move.selectRack}
                  selectLevel={move.selectLevel}
                  selectSlot={move.selectSlot}
                />

                <div className="move-picker-target">
                  <span>Target slot</span>
                  <strong>
                    {move.destination.slotId || 'Choose a destination'}
                  </strong>
                  {move.destination.slotId && <em>Available</em>}
                </div>

                <label className="move-reason-field">
                  Reason for move
                  <textarea
                    rows={3}
                    value={move.reason}
                    onChange={(event) => move.setReason(event.target.value)}
                    placeholder="Explain why this box needs to move"
                  />
                </label>

                <div className="move-picker-footer">
                  <button
                    type="button"
                    onClick={onClose}
                  >
                    Cancel
                  </button>
                  <button
                    type="button"
                    disabled={
                      !move.destination.slotId ||
                      !move.movingBox?.currentSlotId ||
                      !move.reason.trim()
                    }
                    onClick={() => move.setReviewOpen(true)}
                  >
                    Review move
                  </button>
                </div>
              </>
            )}
          </div>
        )}
      </div>
    </section>
  )
}
