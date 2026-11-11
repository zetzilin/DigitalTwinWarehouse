import { useRef, useState } from 'react'
import type {
  WarehouseBox,
  WarehouseSlot,
  WarehouseSnapshot,
} from '../../types/warehouse'

type MoveDestination = {
  groupId: string
  rackId: string
  levelNumber: string
  slotId: string
}

type MoveFlowOptions = {
  snapshot: WarehouseSnapshot | null
  focusTarget: (targetId: string) => void
  returnToOverview: () => void
  cancelUnitySelection: () => void
  onSubmitted: () => void
}

const emptyDestination: MoveDestination = {
  groupId: '',
  rackId: '',
  levelNumber: '',
  slotId: '',
}

export function useMoveFlow({
  snapshot,
  focusTarget,
  returnToOverview,
  cancelUnitySelection,
  onSubmitted,
}: MoveFlowOptions) {
  const [activeBoxId, setActiveBoxId] = useState<string | null>(null)
  const [slots, setSlots] = useState<WarehouseSlot[]>([])
  const [slotsLoading, setSlotsLoading] = useState(false)
  const [slotsError, setSlotsError] = useState<string | null>(null)
  const [reviewOpen, setReviewOpen] = useState(false)
  const [submitBusy, setSubmitBusy] = useState(false)
  const [reason, setReason] = useState('')
  const [destination, setDestination] = useState<MoveDestination>(emptyDestination)

  const movingBox: WarehouseBox | undefined = snapshot?.boxes.find(
    (box) => box.boxId === activeBoxId,
  )

  const slotsRequest = useRef<AbortController | null>(null)

  async function startMoveSelection(boxId: string) {
    slotsRequest.current?.abort()
    const request = new AbortController()
    slotsRequest.current = request

    setActiveBoxId(boxId)
    setDestination(emptyDestination)
    returnToOverview()
    setReviewOpen(false)
    setReason('')

    setSlotsLoading(true)
    setSlotsError(null)
    setSlots([])

    try {
      const response = await fetch('/api/warehouses/WH-001/slots', {
        signal: request.signal,
      })
      if (!response.ok) {
        throw new Error(`Slots API returned ${response.status}`)
      }

      const nextSlots: WarehouseSlot[] = await response.json()
      if (!request.signal.aborted) setSlots(nextSlots)
    } catch (requestError) {
      if (request.signal.aborted) return
      setSlotsError(
        requestError instanceof Error
          ? requestError.message
          : 'Could not load slots.',
      )
    } finally {
      if (slotsRequest.current === request) {
        slotsRequest.current = null
        setSlotsLoading(false)
      }
    }
  }

  function cancelMoveSelection() {
    slotsRequest.current?.abort()
    slotsRequest.current = null
    setActiveBoxId(null)
    setSlots([])
    setSlotsLoading(false)
    setSlotsError(null)
    setDestination(emptyDestination)
    setReason('')
    setReviewOpen(false)
    cancelUnitySelection()
    returnToOverview()
  }

  function selectGroup(groupId: string) {
    setDestination({ groupId, rackId: '', levelNumber: '', slotId: '' })
    if (groupId) focusTarget(groupId)
    else returnToOverview()
  }

  function selectRack(rackId: string) {
    setDestination({ ...destination, rackId, levelNumber: '', slotId: '' })
    if (rackId) focusTarget(rackId)
    else if (destination.groupId) focusTarget(destination.groupId)
  }

  function selectLevel(levelNumber: string) {
    setDestination({ ...destination, levelNumber, slotId: '' })
  }

  function selectSlot(slotId: string) {
    setDestination({ ...destination, slotId })
    if (slotId) focusTarget(slotId)
    else if (destination.rackId) focusTarget(destination.rackId)
  }

  async function submitMoveRequest() {
    const box = movingBox
    const targetSlotId = destination.slotId
    if (!box?.currentSlotId || !targetSlotId || submitBusy) return

    setSubmitBusy(true)
    try {
      const snapshotResponse = await fetch('/api/warehouses/WH-001/snapshot')
      if (!snapshotResponse.ok) {
        throw new Error(`Snapshot API returned ${snapshotResponse.status}`)
      }

      const latestSnapshot: WarehouseSnapshot = await snapshotResponse.json()
      const latestBox = latestSnapshot.boxes.find(
        (item) => item.boxId === box.boxId,
      )
      if (latestBox?.currentSlotId !== box.currentSlotId) {
        throw new Error('Box location changed. Close Move and try again.')
      }

      const response = await fetch('/api/warehouses/WH-001/operation-requests', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Warehouse-Request': '1' },
        body: JSON.stringify({
          operationType: 'Move',
          boxId: box.boxId,
          fromSlotId: box.currentSlotId,
          toSlotId: targetSlotId,
          displayName: box.displayName,
          description: null,
          reason: reason.trim(),
          idempotencyKey: crypto.randomUUID(),
          expectedWarehouseVersion: latestSnapshot.stateVersion,
        }),
      })

      if (!response.ok) {
        const apiError: { detail?: string } | null =
          await response.json().catch(() => null)
        throw new Error(apiError?.detail ?? `API returned ${response.status}`)
      }

      cancelMoveSelection()
      onSubmitted()
    } catch (requestError) {
      window.alert(
        requestError instanceof Error
          ? requestError.message
          : 'Could not submit move request.',
      )
    } finally {
      setSubmitBusy(false)
    }
  }

  return {
    activeBoxId,
    slots,
    slotsLoading,
    slotsError,
    reviewOpen,
    setReviewOpen,
    submitBusy,
    reason,
    setReason,
    destination,
    movingBox,
    startMoveSelection,
    cancelMoveSelection,
    selectGroup,
    selectRack,
    selectLevel,
    selectSlot,
    submitMoveRequest,
  }
}
