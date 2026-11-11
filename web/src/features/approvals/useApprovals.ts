import { useState } from 'react'

export function useApprovals(refreshSnapshot: () => Promise<void>) {
  const [rejectingRequestId, setRejectingRequestId] = useState<string | null>(null)
  const [rejectionReason, setRejectionReason] = useState('')
  const [reviewBusyId, setReviewBusyId] = useState<string | null>(null)
  const [reviewError, setReviewError] = useState<string | null>(null)
  const [expandedRequestId, setExpandedRequestId] = useState<string | null>(null)

  function toggleRequest(requestId: string) {
    setExpandedRequestId(expandedRequestId === requestId ? null : requestId)
    setRejectingRequestId(null)
    setRejectionReason('')
    setReviewError(null)
  }

  function toggleRejection(requestId: string) {
    setRejectingRequestId(rejectingRequestId === requestId ? null : requestId)
    setRejectionReason('')
    setReviewError(null)
  }

  async function submitReview(
    requestId: string,
    action: 'approve' | 'reject' | 'cancel',
  ) {
    if (reviewBusyId !== null) return

    const reason = rejectionReason.trim()

    if (action === 'reject' && !reason) {
      setReviewError('Please provide a rejection reason.')
      return
    }

    setReviewBusyId(requestId)
    setReviewError(null)

    try {
      const response = await fetch(
        `/api/warehouses/WH-001/operation-requests/${encodeURIComponent(requestId)}/${action}`,
        {
          method: 'POST',
          headers: { 'Content-Type': 'application/json', 'X-Warehouse-Request': '1' },
          ...(action === 'reject'
            ? {
                body: JSON.stringify({ rejectionReason: reason }),
              }
            : {}),
        },
      )

      if (!response.ok) {
        const apiError: { detail?: string } | null =
          await response.json().catch(() => null)
        throw new Error(apiError?.detail ?? `API returned ${response.status}`)
      }

      setRejectingRequestId(null)
      setRejectionReason('')
      await refreshSnapshot()
    } catch (requestError) {
      setReviewError(
        requestError instanceof Error
          ? requestError.message
          : 'Request action failed.',
      )
    } finally {
      setReviewBusyId(null)
    }
  }

  return {
    rejectingRequestId,
    rejectionReason,
    setRejectionReason,
    reviewBusyId,
    reviewError,
    expandedRequestId,
    toggleRequest,
    toggleRejection,
    submitReview,
  }
}
