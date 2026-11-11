# Digital Twin Warehouse Web

This React/Vite app provides the warehouse UI around the embedded Unity WebGL view. The backend remains the source of truth; the Web app submits operation requests and Unity displays warehouse state from the API snapshot.

## Run locally

From the repository root:

```powershell
npm --prefix web install
npm --prefix web run dev
npm --prefix web run build
npm --prefix web run lint
```

The Vite development server proxies `/api` to `http://localhost:5107`. The Unity WebGL build is served from `web/public/unity` and is not tracked in Git.

## Source layout

- `src/App.tsx`: navigation, shared warehouse snapshot, Unity iframe bridge, and draggable panel position.
- `src/features/overview/OverviewPanel.tsx`: utilization chart and category totals.
- `src/features/inventory/InventoryPanel.tsx`: read-only stored box inventory with category selection, date or quantity sorting, totals, Unity focus, and entry to Move.
- `src/features/move/MovePanel.tsx` and `useMoveFlow.ts`: box selection, destination picker, review, and Move request submission.
- `src/features/approvals/ApprovalsPanel.tsx` and `useApprovals.ts`: pending requests and approve/reject actions.
- `src/features/history/HistoryPanel.tsx` and `useOperationHistory.ts`: request history, filters, and polling while History is open.
- `src/types/warehouse.ts`: API response types shared by the features.
- `src/utils/formatDateTime.ts`: shared date display format.
- `src/App.css`: ordered entry point for the CSS modules.
- `src/styles/base.css`, `shell.css`, and `window.css`: shared tokens, app shell, and panel styles.
- `src/features/*/*.css`: styles owned by each feature (Overview, Inventory, Move, Approvals, and History).

Approvals refreshes the snapshot every three seconds while open. History refreshes requests and the snapshot every three seconds while open. When the snapshot's state version changes, `App.tsx` tells Unity to reload the warehouse snapshot. This is polling, not server push.
