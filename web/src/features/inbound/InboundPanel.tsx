import { useEffect, useRef, useState, type PointerEventHandler } from 'react'
import { DestinationSlotPicker } from '../slots/DestinationSlotPicker'
import type { WarehouseSlot, WarehouseSnapshot } from '../../types/warehouse'

type Props = {
  snapshot: WarehouseSnapshot | null
  onClose: () => void
  onSubmitted: () => void
  onFocus: (id: string) => boolean
  onReturn: () => void
  position: { x: number; y: number }
  onPointerDown: PointerEventHandler<HTMLElement>
  onPointerMove: PointerEventHandler<HTMLElement>
  onPointerUp: PointerEventHandler<HTMLElement>
  onPointerCancel: PointerEventHandler<HTMLElement>
}

const emptyDestination = { groupId: '', rackId: '', levelNumber: '', slotId: '' }

export function InboundPanel({
  snapshot, onClose, onSubmitted, onFocus, onReturn, position,
  onPointerDown, onPointerMove, onPointerUp, onPointerCancel,
}: Props) {
  const [slots, setSlots] = useState<WarehouseSlot[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [name, setName] = useState('')
  const [category, setCategory] = useState('')
  const [quantity, setQuantity] = useState('')
  const [notes, setNotes] = useState('')
  const [destination, setDestination] = useState(emptyDestination)
  const [review, setReview] = useState(false)
  const [busy, setBusy] = useState(false)
  const requestKey = useRef<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()

    async function loadSlots() {
      try {
        const response = await fetch('/api/warehouses/WH-001/slots', {
          signal: controller.signal,
        })
        if (!response.ok) throw new Error('Could not load warehouse slots.')
        const data: WarehouseSlot[] = await response.json()
        if (!controller.signal.aborted) setSlots(data)
      } catch (cause) {
        if (!controller.signal.aborted) {
          setError(cause instanceof Error ? cause.message : 'Could not load warehouse slots.')
        }
      } finally {
        if (!controller.signal.aborted) setLoading(false)
      }
    }

    void loadSlots()
    return () => controller.abort()
  }, [])

  const categories = [...new Set(snapshot?.boxes.map((box) => box.category))].sort()
  const itemCount = Number(quantity)
  const valid = Boolean(
    name.trim() && category.trim() && destination.slotId &&
    Number.isInteger(itemCount) && itemCount > 0 && itemCount <= 2147483647,
  )

  async function submit() {
    if (!valid || busy || !snapshot) return

    setBusy(true)
    setError('')
    requestKey.current ??= crypto.randomUUID()

    try {
      const response = await fetch('/api/warehouses/WH-001/operation-requests', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Warehouse-Request': '1' },
        body: JSON.stringify({
          operationType: 'Inbound',
          displayName: name.trim(),
          category: category.trim(),
          quantity: itemCount,
          toSlotId: destination.slotId,
          reason: notes.trim() || null,
          idempotencyKey: requestKey.current,
          expectedWarehouseVersion: snapshot.stateVersion,
        }),
      })
      if (!response.ok) {
        const problem: { detail?: string } | null = await response.json().catch(() => null)
        throw new Error(problem?.detail ?? `API returned ${response.status}`)
      }
      onSubmitted()
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not submit inbound request.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section
      className="floating-window approvals-window move-picker-window"
      style={{ left: position.x, top: position.y }}
      aria-label="Inbound"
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
          <h2>Inbound</h2>
        </div>
        <button className="window-close" type="button" disabled={busy} onClick={onClose} aria-label="Close inbound">
          ×
        </button>
      </header>

      <form
        className="approvals-content"
        onSubmit={(event) => {
          event.preventDefault()
          if (review) void submit()
          else if (valid) setReview(true)
        }}
      >
        {loading && <p role="status">Loading destination slots...</p>}
        {error && <p role="alert">{error}</p>}

        <div className="move-picker">
          {review ? (
            <>
              <h3>Review inbound</h3>
              <div className="move-picker-target">
                <span>Box name</span><strong>{name.trim()}</strong>
                <span>Category</span><strong>{category.trim()}</strong>
                <span>Quantity</span><strong>{itemCount}</strong>
                <span>Destination</span><strong>{destination.slotId}</strong>
                {notes.trim() && <><span>Notes</span><p className="move-review-reason">{notes.trim()}</p></>}
              </div>
            </>
          ) : (
            <>
              <div className="move-picker-grid inbound-fields">
                <label>
                  Box name
                  <input required maxLength={200} value={name} onChange={(event) => setName(event.target.value)} />
                </label>
                <label>
                  Category
                  <input required list="inbound-categories" maxLength={100} value={category} onChange={(event) => setCategory(event.target.value)} />
                  <datalist id="inbound-categories">
                    {categories.map((value) => <option key={value} value={value} />)}
                  </datalist>
                </label>
                <label>
                  Quantity
                  <input required type="number" min={1} max={2147483647} step={1} value={quantity} onChange={(event) => setQuantity(event.target.value)} />
                </label>
              </div>
              <h3>Choose destination</h3>
              <DestinationSlotPicker
                slots={slots}
                destination={destination}
                selectGroup={(groupId) => {
                  setDestination({ ...emptyDestination, groupId })
                  if (groupId) onFocus(groupId)
                  else onReturn()
                }}
                selectRack={(rackId) => {
                  setDestination({ ...destination, rackId, levelNumber: '', slotId: '' })
                  onFocus(rackId || destination.groupId)
                }}
                selectLevel={(levelNumber) => setDestination({ ...destination, levelNumber, slotId: '' })}
                selectSlot={(slotId) => {
                  setDestination({ ...destination, slotId })
                  onFocus(slotId || destination.rackId)
                }}
              />
              <label className="move-reason-field">
                Notes (optional)
                <textarea rows={3} value={notes} onChange={(event) => setNotes(event.target.value)} />
              </label>
            </>
          )}
          <div className="move-picker-footer">
            <button type="button" disabled={busy} onClick={review ? () => {
              setError('')
              setReview(false)
            } : onClose}>
              {review ? 'Back' : 'Cancel'}
            </button>
            <button type="submit" disabled={!valid || busy || (review && !snapshot)}>
              {review ? (busy ? 'Submitting...' : 'Submit for approval') : 'Review inbound'}
            </button>
          </div>
        </div>
      </form>
    </section>
  )
}
