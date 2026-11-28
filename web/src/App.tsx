import {
  useCallback,
  useEffect,
  useRef,
  useState,
  type PointerEvent as ReactPointerEvent,
} from 'react'
import './App.css'
import { ApprovalsPanel } from './features/approvals/ApprovalsPanel'
import { useApprovals } from './features/approvals/useApprovals'
import { HistoryPanel } from './features/history/HistoryPanel'
import { useOperationHistory } from './features/history/useOperationHistory'
import { InboundPanel } from './features/inbound/InboundPanel'
import { InventoryPanel } from './features/inventory/InventoryPanel'
import { MovePanel } from './features/move/MovePanel'
import { useMoveFlow } from './features/move/useMoveFlow'
import { OverviewPanel } from './features/overview/OverviewPanel'
import type { SessionUser } from './features/session/SessionGate'
import type { WarehouseSnapshot } from './types/warehouse'

type UnityBridgeWindow = Window & {
  unityInstance?: {
    SendMessage: (objectName: string, methodName: string, value?: string) => void
  }
}

const navigationItems = [
  { id: 'overview', icon: '⌂', label: 'Overview' },
  { id: 'inventory', icon: '▦', label: 'Inventory' },
  { id: 'inbound', icon: '↓', label: 'Inbound' },
  { id: 'approvals', icon: '✓', label: 'Approvals' },
  { id: 'history', icon: '◷', label: 'History' },
]

type AppProps = {
  user: SessionUser
  onLogout: () => void
  onSessionExpired: () => void
  logoutBusy: boolean
  sessionError: string
}

function App({ user, onLogout, onSessionExpired, logoutBusy, sessionError }: AppProps) {
  const isAdmin = user.roles.includes('Admin')
  const [activeSection, setActiveSection] = useState('overview')
  const [snapshot, setSnapshot] = useState<WarehouseSnapshot | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [inventoryViewingBoxId, setInventoryViewingBoxId] = useState<string | null>(null)
  const [overviewPosition, setOverviewPosition] = useState({
    x: 28,
    y: 28,
  })

  const unityFrameRef = useRef<HTMLIFrameElement>(null)

  function focusBoxInUnity(boxId: string) {
    const unityWindow =
      unityFrameRef.current?.contentWindow as UnityBridgeWindow | null

    if (!unityWindow?.unityInstance) {
      window.alert('Unity is still loading. Wait for the warehouse, then try again.')
      return false
    }

    unityWindow.unityInstance.SendMessage('UnityWebBridge', 'FocusBox', boxId)
    return true
  }

  function returnToOverviewInUnity() {
    const unityWindow =
      unityFrameRef.current?.contentWindow as UnityBridgeWindow | null

    unityWindow?.unityInstance?.SendMessage(
      'UnityWebBridge',
      'ReturnToOverview',
    )
  }

  function cancelInventoryView() {
    if (!inventoryViewingBoxId) return
    returnToOverviewInUnity()
    setInventoryViewingBoxId(null)
  }

  function cancelMoveSelectionInUnity() {
    const unityWindow =
      unityFrameRef.current?.contentWindow as UnityBridgeWindow | null
    unityWindow?.unityInstance?.SendMessage(
      'UnityWebBridge',
      'CancelMoveSelection',
    )
  }

  const overviewDragOffset = useRef({ x: 0, y: 0 })
  const isDraggingOverview = useRef(false)

  const loadSnapshot = useCallback(async () => {
    try {
      const response = await fetch('/api/warehouses/WH-001/snapshot')

      if (response.status === 401) {
        onSessionExpired()
        return
      }

      if (!response.ok) {
        throw new Error(`API returned ${response.status}`)
      }

      const data: WarehouseSnapshot = await response.json()
      setSnapshot(data)
      setError(null)
    } catch (requestError) {
      const message =
        requestError instanceof Error
          ? requestError.message
          : 'Unknown error'

      setError(message)
    }
  }, [onSessionExpired])

  useEffect(() => {
    void loadSnapshot()
  }, [loadSnapshot])

  useEffect(() => {
    if (activeSection !== 'approvals') return

    void loadSnapshot()

    const intervalId = window.setInterval(() => {
      void loadSnapshot()
    }, 3000)

    return () => window.clearInterval(intervalId)
  }, [activeSection, loadSnapshot])

  const history = useOperationHistory(activeSection === 'history', loadSnapshot)
  const approvals = useApprovals(loadSnapshot)
  const move = useMoveFlow({
    snapshot,
    focusTarget: focusBoxInUnity,
    returnToOverview: returnToOverviewInUnity,
    cancelUnitySelection: cancelMoveSelectionInUnity,
    onSubmitted: () => setActiveSection('approvals'),
  })

  useEffect(() => {
    if (snapshot?.stateVersion === undefined) return

    const unityWindow =
      unityFrameRef.current?.contentWindow as UnityBridgeWindow | null

    unityWindow?.unityInstance?.SendMessage(
      'UnityWebBridge',
      'RefreshWarehouseState',
    )
  }, [snapshot?.stateVersion])

  const connectionLabel = error
    ? 'API Offline'
    : snapshot
      ? 'API Connected'
      : 'Connecting'

  function handleOverviewPointerDown(
    event: ReactPointerEvent<HTMLElement>,
  ) {
    if ((event.target as HTMLElement).closest('button')) {
      return
    }

    const panel =
      event.currentTarget.closest<HTMLElement>('.floating-window')

    if (!panel) {
      return
    }

    isDraggingOverview.current = true
    overviewDragOffset.current = {
      x: event.clientX - panel.offsetLeft,
      y: event.clientY - panel.offsetTop,
    }

    event.currentTarget.setPointerCapture(event.pointerId)
  }

  function handleOverviewPointerMove(
    event: ReactPointerEvent<HTMLElement>,
  ) {
    if (!isDraggingOverview.current) {
      return
    }

    const panel =
      event.currentTarget.closest<HTMLElement>('.floating-window')
    const stage = panel?.parentElement

    if (!panel || !stage) {
      return
    }

    const maximumX = Math.max(
      0,
      stage.clientWidth - panel.offsetWidth,
    )
    const maximumY = Math.max(
      0,
      stage.clientHeight - panel.offsetHeight,
    )

    const nextX = Math.min(
      maximumX,
      Math.max(
        0,
        event.clientX - overviewDragOffset.current.x,
      ),
    )

    const nextY = Math.min(
      maximumY,
      Math.max(
        0,
        event.clientY - overviewDragOffset.current.y,
      ),
    )

    setOverviewPosition({ x: nextX, y: nextY })
  }

  function handleOverviewPointerEnd(
    event: ReactPointerEvent<HTMLElement>,
  ) {
    isDraggingOverview.current = false

    if (event.currentTarget.hasPointerCapture(event.pointerId)) {
      event.currentTarget.releasePointerCapture(event.pointerId)
    }
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand" title="Digital Twin Warehouse">
          DT
        </div>

        <nav className="navigation" aria-label="Main navigation">
          {navigationItems.map((item) => (
            <button
              className={
                activeSection === item.id || (activeSection === 'move' && item.id === 'inventory')
                  ? 'nav-item nav-item-active'
                  : 'nav-item'
              }
              key={item.id}
              onClick={() => {
                if (activeSection === 'inventory' && item.id !== 'inventory') {
                  cancelInventoryView()
                }
                if (activeSection === 'move') {
                  if (move.submitBusy) return
                  move.cancelMoveSelection()
                }
                if (activeSection === 'inbound' && item.id !== 'inbound') returnToOverviewInUnity()
                if (item.id === 'inventory' || item.id === 'inbound') void loadSnapshot()
                setActiveSection(item.id)
              }}
              type="button"
            >
              <span className="nav-icon">{item.icon}</span>
              <span>{item.label}</span>
              {item.id === 'approvals' &&
                snapshot &&
                snapshot.pendingOperations.length > 0 && (
                  <span className="nav-badge">
                    {snapshot.pendingOperations.length}
                  </span>
                )}
            </button>
          ))}
        </nav>

        <div className="sidebar-footer">
          <div className="user-avatar">{isAdmin ? 'A' : 'E'}</div>
          <span className="session-id">{user.userId}</span>
          <span>{isAdmin ? 'Admin' : 'Employee'}</span>
          <button className="session-logout" type="button" disabled={logoutBusy} onClick={onLogout}>Sign out</button>
          {sessionError && <span role="alert">{sessionError}</span>}
        </div>
      </aside>

      <section className="workspace">
        <header className="topbar">
          <div className="topbar-status">
            <div className="status-chip">
              <span
                className={
                  error
                    ? 'status-dot status-dot-error'
                    : 'status-dot'
                }
              />
              {connectionLabel}
            </div>

            <div className="status-chip">
              {snapshot?.warehouseId ?? 'WH-001'}
            </div>

            <div className="version-chip">
              State {snapshot?.stateVersion ?? '—'}
            </div>
          </div>
        </header>

        <main className="scene-stage">
          <div className="scene-grid" />

          {activeSection === 'overview' && (
            <OverviewPanel
              snapshot={snapshot}
              position={overviewPosition}
              onClose={() => setActiveSection('')}
              onPointerDown={handleOverviewPointerDown}
              onPointerMove={handleOverviewPointerMove}
              onPointerUp={handleOverviewPointerEnd}
              onPointerCancel={handleOverviewPointerEnd}
            />
          )}

          {activeSection === 'inventory' && (
            <InventoryPanel
              snapshot={snapshot}
              error={error}
              onRefresh={() => void loadSnapshot()}
              viewingBoxId={inventoryViewingBoxId}
              onToggleView={(boxId) => {
                if (inventoryViewingBoxId === boxId) {
                  cancelInventoryView()
                } else if (focusBoxInUnity(boxId)) {
                  setInventoryViewingBoxId(boxId)
                }
              }}
              onMoveBox={(boxId) => {
                cancelInventoryView()
                setActiveSection('move')
                void move.startMoveSelection(boxId)
              }}
              onOutboundSubmitted={() => {
                setActiveSection((section) => section === 'inventory' ? 'approvals' : section)
                void loadSnapshot()
              }}
              onClose={() => {
                cancelInventoryView()
                setActiveSection('')
              }}
              position={overviewPosition}
              onPointerDown={handleOverviewPointerDown}
              onPointerMove={handleOverviewPointerMove}
              onPointerUp={handleOverviewPointerEnd}
              onPointerCancel={handleOverviewPointerEnd}
            />
          )}

          {activeSection === 'move' && (
            <MovePanel
              move={move}
              onClose={() => {
                move.cancelMoveSelection()
                setActiveSection('inventory')
              }}
              position={overviewPosition}
              onPointerDown={handleOverviewPointerDown}
              onPointerMove={handleOverviewPointerMove}
              onPointerUp={handleOverviewPointerEnd}
              onPointerCancel={handleOverviewPointerEnd}
            />
          )}

          {activeSection === 'inbound' && (
            <InboundPanel
              snapshot={snapshot}
              onClose={() => {
                returnToOverviewInUnity()
                setActiveSection('')
              }}
              onSubmitted={() => {
                setActiveSection((section) => section === 'inbound' ? 'approvals' : section)
                void loadSnapshot()
              }}
              onFocus={focusBoxInUnity}
              onReturn={returnToOverviewInUnity}
              position={overviewPosition}
              onPointerDown={handleOverviewPointerDown}
              onPointerMove={handleOverviewPointerMove}
              onPointerUp={handleOverviewPointerEnd}
              onPointerCancel={handleOverviewPointerEnd}
            />
          )}

          {activeSection === 'approvals' && (
            <ApprovalsPanel
              snapshot={snapshot}
              error={error}
              approvals={approvals}
              userId={user.userId}
              isAdmin={isAdmin}
              onRefresh={() => void loadSnapshot()}
              onClose={() => setActiveSection('')}
              position={overviewPosition}
              onPointerDown={handleOverviewPointerDown}
              onPointerMove={handleOverviewPointerMove}
              onPointerUp={handleOverviewPointerEnd}
              onPointerCancel={handleOverviewPointerEnd}
            />
          )}

          {activeSection === 'history' && (
            <HistoryPanel
              requests={history.requests}
              loading={history.loading}
              error={history.error}
              tab={history.tab}
              onTabChange={history.setTab}
              onRefresh={() => void history.refresh()}
              onClose={() => setActiveSection('')}
              position={overviewPosition}
              onPointerDown={handleOverviewPointerDown}
              onPointerMove={handleOverviewPointerMove}
              onPointerUp={handleOverviewPointerEnd}
              onPointerCancel={handleOverviewPointerEnd}
            />
          )}

          <iframe
            ref={unityFrameRef}
            className="unity-frame"
            src={`${import.meta.env.BASE_URL}unity/index.html`}
            title="Warehouse 3D view"
            allowFullScreen
          />
        </main>
      </section>
    </div>
  )
}

export default App
