import type { WarehouseSlot } from '../../types/warehouse'

type DestinationSlotPickerProps = {
  slots: WarehouseSlot[]
  destination: { groupId: string; rackId: string; levelNumber: string; slotId: string }
  sourceSlotId?: string | null
  selectGroup: (value: string) => void
  selectRack: (value: string) => void
  selectLevel: (value: string) => void
  selectSlot: (value: string) => void
}

export function DestinationSlotPicker({
  slots,
  destination,
  sourceSlotId,
  selectGroup,
  selectRack,
  selectLevel,
  selectSlot,
}: DestinationSlotPickerProps) {
  const groups = [...new Set(slots.map((slot) => slot.groupId))]
  const racks = [...new Set(
    slots
      .filter((slot) => slot.groupId === destination.groupId)
      .map((slot) => slot.rackId),
  )]
  const levels = [...new Set(
    slots
      .filter((slot) => slot.rackId === destination.rackId)
      .map((slot) => slot.levelNumber),
  )].sort((first, second) => first - second)
  const positions = slots.filter(
    (slot) =>
      slot.rackId === destination.rackId &&
      String(slot.levelNumber) === destination.levelNumber,
  )

  return (
    <div className="move-picker-grid">
      <label>
        Group
        <select
          value={destination.groupId}
          onChange={(event) => selectGroup(event.target.value)}
        >
          <option value="">Select group</option>
          {groups.map((groupId) => (
            <option key={groupId} value={groupId}>{groupId}</option>
          ))}
        </select>
      </label>

      <label>
        Rack
        <select
          value={destination.rackId}
          disabled={!destination.groupId}
          onChange={(event) => selectRack(event.target.value)}
        >
          <option value="">Select rack</option>
          {racks.map((rackId) => (
            <option key={rackId} value={rackId}>
              {rackId.split('-').pop()}
            </option>
          ))}
        </select>
      </label>

      <label>
        Level
        <select
          value={destination.levelNumber}
          disabled={!destination.rackId}
          onChange={(event) => selectLevel(event.target.value)}
        >
          <option value="">Select level</option>
          {levels.map((levelNumber) => (
            <option key={levelNumber} value={String(levelNumber)}>
              L{String(levelNumber).padStart(2, '0')}
            </option>
          ))}
        </select>
      </label>

      <label>
        Position
        <select
          value={destination.slotId}
          disabled={!destination.levelNumber}
          onChange={(event) => selectSlot(event.target.value)}
        >
          <option value="">Select position</option>
          {positions.map((slot) => (
            <option
              key={slot.slotId}
              value={slot.slotId}
              disabled={
                slot.isOccupied ||
                slot.slotId === sourceSlotId
              }
            >
              P{String(slot.positionNumber).padStart(2, '0')}
              {slot.isOccupied ? ' · Occupied' : ''}
            </option>
          ))}
        </select>
      </label>
    </div>
  )
}
