export type WarehouseSlot = {
  slotId: string
  groupId: string
  rackId: string
  levelNumber: number
  positionNumber: number
  isOccupied: boolean
}

export type WarehouseBox = {
  boxId: string
  currentSlotId: string | null
  displayName: string
  category: string
  status: string
  quantity: number
  createdAt: string
}

export type WarehouseSlotSummary = {
  totalSlots: number
  occupiedSlots: number
  availableSlots: number
  blockedEmptySlots: number
}

export type OperationRequest = {
  requestId: string
  operationType: string
  displayName: string | null
  category: string | null
  quantity: number | null
  boxId: string
  fromSlotId: string | null
  toSlotId: string | null
  reason: string | null
  requestedBy: string
  reviewedBy: string | null
  status: string
  rejectionReason: string | null
  failureReason: string | null
  createdAt: string
  reviewedAt: string | null
  appliedAt: string | null
}

export type WarehouseSnapshot = {
  warehouseId: string
  stateVersion: number
  generatedAt: string
  boxes: WarehouseBox[]
  pendingOperations: OperationRequest[]
  slotSummary: WarehouseSlotSummary
}
