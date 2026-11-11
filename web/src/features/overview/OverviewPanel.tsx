import type { PointerEventHandler } from 'react'
import type { WarehouseSnapshot } from '../../types/warehouse'

type OverviewPanelProps = {
  snapshot: WarehouseSnapshot | null
  position: { x: number; y: number }
  onClose: () => void
  onPointerDown: PointerEventHandler<HTMLElement>
  onPointerMove: PointerEventHandler<HTMLElement>
  onPointerUp: PointerEventHandler<HTMLElement>
  onPointerCancel: PointerEventHandler<HTMLElement>
}

function getCategoryColor(category: string) {
  let hash = 0

  for (const character of category) {
    hash = (hash * 31 + (character.codePointAt(0) ?? 0)) % 360
  }

  return `hsl(${hash} 68% 42%)`
}

export function OverviewPanel({
  snapshot,
  position,
  onClose,
  onPointerDown,
  onPointerMove,
  onPointerUp,
  onPointerCancel,
}: OverviewPanelProps) {
  const totalSlots = snapshot?.slotSummary.totalSlots ?? 0
  const categoryCounts = new Map<string, number>()

  for (const box of snapshot?.boxes ?? []) {
    if (!box.currentSlotId) continue

    const category = box.category.trim() || 'Uncategorized'
    categoryCounts.set(category, (categoryCounts.get(category) ?? 0) + 1)
  }

  const categoryRows = [...categoryCounts.entries()]
    .sort((first, second) => second[1] - first[1])
    .map(([category, boxCount]) => ({
      category,
      boxCount,
      color: getCategoryColor(category),
      percent: totalSlots > 0 ? (boxCount / totalSlots) * 100 : 0,
    }))

  let ringCursor = 0
  const ringStops = categoryRows.map((row) => {
    const start = ringCursor
    ringCursor += row.percent
    return `${row.color} ${start}% ${ringCursor}%`
  })

  const emptySlots =
    (snapshot?.slotSummary.availableSlots ?? 0) +
    (snapshot?.slotSummary.blockedEmptySlots ?? 0)
  const emptyPercent = totalSlots > 0 ? (emptySlots / totalSlots) * 100 : 0

  ringStops.push(`#cbd5e1 ${ringCursor}% 100%`)
  const ringBackground = `conic-gradient(${ringStops.join(', ')})`

  return (
    <section
      className="floating-window overview-window"
      style={{ left: position.x, top: position.y }}
      aria-label="Warehouse overview"
    >
      <header
        className="window-header"
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={onPointerCancel}
      >
        <div>
          <p className="window-eyebrow">Warehouse overview</p>
          <h2>Warehouse utilization</h2>
        </div>

        <button
          className="window-close"
          onClick={onClose}
          type="button"
          aria-label="Close overview"
        >
          ×
        </button>
      </header>

      <div className="overview-content">
        <div
          className="overview-donut"
          style={{ background: ringBackground }}
          role="img"
          aria-label={`${snapshot?.slotSummary.occupiedSlots ?? 0} of ${totalSlots} slots occupied`}
        >
          <div className="overview-donut-center">
            <strong>
              {snapshot?.slotSummary.occupiedSlots ?? '—'} / {totalSlots || '—'}
            </strong>
            <span>slots occupied</span>
          </div>
        </div>

        <div className="overview-category-list">
          {categoryRows.map((row) => (
            <div key={row.category}>
              <span className="overview-label">
                <i
                  className="overview-swatch"
                  style={{ backgroundColor: row.color }}
                  aria-hidden="true"
                />
                {row.category}
              </span>
              <strong>
                {row.boxCount} {row.boxCount === 1 ? 'box' : 'boxes'}
                {' · '}
                {row.percent.toFixed(2)}%
              </strong>
            </div>
          ))}

          <div>
            <span className="overview-label">
              <i
                className="overview-swatch"
                style={{ backgroundColor: '#cbd5e1' }}
                aria-hidden="true"
              />
              Empty
            </span>
            <strong>
              {emptySlots} slots · {emptyPercent.toFixed(2)}%
            </strong>
          </div>
        </div>
      </div>
    </section>
  )
}
