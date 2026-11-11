import { useState } from 'react'
import type { WarehouseBox } from '../../types/warehouse'

type Props = {
  box: WarehouseBox
  stateVersion: number
  onCancel: () => void
  onSubmitted: () => void
}

export function OutboundForm({ box, stateVersion, onCancel, onSubmitted }: Props) {
  const [reason, setReason] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [request, setRequest] = useState<{ key: string; reason: string | null } | null>(null)

  async function submit() {
    if (busy || !box.currentSlotId) return
    setBusy(true)
    setError('')
    const submission = request ?? { key: crypto.randomUUID(), reason: reason.trim() || null }
    setRequest(submission)

    try {
      const response = await fetch('/api/warehouses/WH-001/operation-requests', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Warehouse-Request': '1' },
        body: JSON.stringify({
          operationType: 'Outbound',
          boxId: box.boxId,
          fromSlotId: box.currentSlotId,
          reason: submission.reason,
          idempotencyKey: submission.key,
          expectedWarehouseVersion: stateVersion,
        }),
      })
      if (!response.ok) {
        const problem: { detail?: string } | null = await response.json().catch(() => null)
        if (response.status < 500) setRequest(null)
        throw new Error(problem?.detail ?? `API returned ${response.status}`)
      }
      onSubmitted()
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not submit outbound request.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="inventory-outbound-form" onSubmit={(event) => {
      event.preventDefault()
      void submit()
    }}>
      <strong>Confirm outbound</strong>
      <p>{box.quantity} items from {box.currentSlotId}. The slot is released after approval and execution.</p>
      <label className="move-reason-field">
        Reason (optional)
        <textarea rows={2} value={reason} readOnly={busy || request !== null} onChange={(event) => setReason(event.target.value)} />
      </label>
      {error && <p role="alert">{error}</p>}
      <div className="move-picker-footer">
        <button type="button" disabled={busy} onClick={onCancel}>Cancel</button>
        <button type="submit" disabled={busy}>
          {busy ? 'Submitting...' : 'Submit for approval'}
        </button>
      </div>
    </form>
  )
}

