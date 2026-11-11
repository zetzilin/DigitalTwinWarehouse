import { useState, type PointerEventHandler } from 'react'
import type { WarehouseSnapshot } from '../../types/warehouse'
import { OutboundForm } from './OutboundForm'
import { formatDateTime } from '../../utils/formatDateTime'

type InventoryPanelProps = {
  snapshot: WarehouseSnapshot | null
  error: string | null
  onRefresh: () => void
  viewingBoxId: string | null
  onToggleView: (boxId: string) => void
  onMoveBox: (boxId: string) => void
  onOutboundSubmitted: () => void
  onClose: () => void
  position: { x: number; y: number }
  onPointerDown: PointerEventHandler<HTMLElement>
  onPointerMove: PointerEventHandler<HTMLElement>
  onPointerUp: PointerEventHandler<HTMLElement>
  onPointerCancel: PointerEventHandler<HTMLElement>
}

export function InventoryPanel({
  snapshot,
  error,
  onRefresh,
  viewingBoxId,
  onToggleView,
  onMoveBox,
  onOutboundSubmitted,
  onClose,
  position,
  onPointerDown,
  onPointerMove,
  onPointerUp,
  onPointerCancel,
}: InventoryPanelProps) {
  const [outboundBoxId, setOutboundBoxId] = useState<string | null>(null)
  const [selectedCategory, setSelectedCategory] = useState('')
  const [sortOrder, setSortOrder] = useState('date-desc')
  const [expandedBoxId, setExpandedBoxId] = useState<string | null>(null)
  const storedBoxes = snapshot?.boxes.filter((box) => box.status === 'Stored') ?? []
  const totalQuantity = storedBoxes.reduce((total, box) => total + box.quantity, 0)
  const categories = [...new Set(
    storedBoxes.map((box) => box.category.trim() || 'Uncategorized'),
  )].sort((first, second) => first.localeCompare(second))
  const activeCategory = categories.includes(selectedCategory) ? selectedCategory : ''
  const visibleBoxes = storedBoxes
    .filter((box) =>
      !activeCategory || (box.category.trim() || 'Uncategorized') === activeCategory,
    )
    .sort((first, second) => {
      const firstTime = Date.parse(first.createdAt) || 0
      const secondTime = Date.parse(second.createdAt) || 0
      const difference = sortOrder === 'date-desc'
        ? secondTime - firstTime
        : sortOrder === 'date-asc'
          ? firstTime - secondTime
          : sortOrder === 'items-desc'
            ? second.quantity - first.quantity
            : first.quantity - second.quantity
      return difference || first.boxId.localeCompare(second.boxId)
    })

  return (
    <section
      className="floating-window approvals-window inventory-window"
      style={{ left: position.x, top: position.y }}
      aria-label="Inventory"
    >
      <header
        className="window-header"
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={onPointerCancel}
      >
        <div>
          <p className="window-eyebrow">Warehouse contents</p>
          <h2>Inventory</h2>
        </div>
        <div className="window-actions">
          <button
            className="window-close window-refresh"
            type="button"
            onClick={onRefresh}
            aria-label="Refresh inventory"
          >
            ↻
          </button>
          <button
            className="window-close"
            type="button"
            onClick={onClose}
            aria-label="Close inventory"
          >
            ×
          </button>
        </div>
      </header>

      <div className="inventory-toolbar">
        <label className="inventory-field">
          Category
          <select
            value={activeCategory}
            onChange={(event) => setSelectedCategory(event.target.value)}
          >
            <option value="">All categories</option>
            {categories.map((category) => (
              <option key={category} value={category}>{category}</option>
            ))}
          </select>
        </label>
        <label className="inventory-field">
          Sort by
          <select
            value={sortOrder}
            onChange={(event) => setSortOrder(event.target.value)}
          >
            <option value="date-desc">Date added · newest first</option>
            <option value="date-asc">Date added · oldest first</option>
            <option value="items-desc">Items · most first</option>
            <option value="items-asc">Items · fewest first</option>
          </select>
        </label>
      </div>

      <div className="inventory-scroll">
        {error && <p className="inventory-error" role="alert">Could not refresh inventory: {error}</p>}
        {!snapshot ? (
          <p>{error ? 'Inventory is unavailable.' : 'Loading inventory...'}</p>
        ) : visibleBoxes.length === 0 ? (
          <p className="inventory-empty">
            {storedBoxes.length === 0
              ? 'No stored boxes in this warehouse.'
              : 'No boxes in this category.'}
          </p>
        ) : (
          <div className="inventory-results">
            <p className="inventory-result-count">
              Showing {visibleBoxes.length} of {storedBoxes.length} boxes
            </p>
            {visibleBoxes.map((box) => (
              <article className="inventory-box" key={box.boxId}>
                <button
                  className="inventory-box-heading"
                  type="button"
                  aria-expanded={expandedBoxId === box.boxId}
                  aria-label={`${expandedBoxId === box.boxId ? 'Collapse' : 'Expand'} details for ${box.boxId}`}
                  onClick={() => setExpandedBoxId((current) =>
                    current === box.boxId ? null : box.boxId,
                  )}
                >
                  <span className="inventory-box-heading-main">
                    <strong>{box.boxId} · {box.displayName || 'Unnamed box'}</strong>
                    <span>{box.quantity} items</span>
                  </span>
                  <span className="inventory-expand-icon" aria-hidden="true">
                    {expandedBoxId === box.boxId ? '⌃' : '⌄'}
                  </span>
                </button>
                {expandedBoxId === box.boxId && (
                  <div className="inventory-box-details">
                    <p><span>Category</span><strong>{box.category.trim() || 'Uncategorized'}</strong></p>
                    <p><span>Current slot</span><strong>{box.currentSlotId ?? '—'}</strong></p>
                    <p><span>Status</span><strong>{box.status}</strong></p>
                    <p><span>Date added</span><strong>{box.createdAt ? formatDateTime(box.createdAt) : '—'}</strong></p>
                  </div>
                )}
                {outboundBoxId === box.boxId && box.currentSlotId && snapshot && (
                  <OutboundForm
                    key={box.currentSlotId}
                    box={box}
                    stateVersion={snapshot.stateVersion}
                    onCancel={() => setOutboundBoxId(null)}
                    onSubmitted={onOutboundSubmitted}
                  />
                )}
                <div className="inventory-box-actions">
                  <button
                    className="inventory-move-button"
                    type="button"
                    onClick={() => onMoveBox(box.boxId)}
                  >
                    Move
                  </button>
                  <button
                    className="inventory-move-button"
                    type="button"
                    disabled={!box.currentSlotId || outboundBoxId === box.boxId}
                    onClick={() => setOutboundBoxId(box.boxId)}
                  >
                    Outbound
                  </button>
                  <button
                    className={viewingBoxId === box.boxId ? 'inventory-view-cancel' : ''}
                    type="button"
                    aria-pressed={viewingBoxId === box.boxId}
                    onClick={() => onToggleView(box.boxId)}
                  >
                    {viewingBoxId === box.boxId ? 'Cancel' : 'View'}
                  </button>
                </div>
              </article>
            ))}
          </div>
        )}
      </div>

      <footer className="inventory-summary" aria-label="Inventory totals">
        <div><span>Categories</span><strong>{snapshot ? categories.length : '—'}</strong></div>
        <div><span>Items</span><strong>{snapshot ? totalQuantity : '—'}</strong></div>
      </footer>
    </section>
  )
}
