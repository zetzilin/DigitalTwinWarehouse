import { useCallback, useEffect, useState } from 'react'
import type { OperationRequest } from '../../types/warehouse'

export type HistoryTab = 'all' | 'approved' | 'applied' | 'rejected'

export function useOperationHistory(
  active: boolean,
  refreshSnapshot: () => Promise<void>,
) {
  const [requests, setRequests] = useState<OperationRequest[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [tab, setTab] = useState<HistoryTab>('all')

  const refresh = useCallback(async (showLoading = true) => {
    if (showLoading) setLoading(true)
    setError(null)

    try {
      const response = await fetch('/api/warehouses/WH-001/operation-requests')
      if (!response.ok) {
        throw new Error(`API returned ${response.status}`)
      }

      const data: OperationRequest[] = await response.json()
      setRequests(data)
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : 'Unknown error',
      )
    } finally {
      if (showLoading) setLoading(false)
    }
  }, [])

  useEffect(() => {
    if (!active) return

    void refresh()

    const intervalId = window.setInterval(() => {
      void refresh(false)
      void refreshSnapshot()
    }, 3000)

    return () => window.clearInterval(intervalId)
  }, [active, refresh, refreshSnapshot])

  return { requests, loading, error, tab, setTab, refresh }
}
