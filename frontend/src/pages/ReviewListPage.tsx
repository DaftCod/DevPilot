import { useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { useEffect } from 'react'
import { reviewsApi } from '../api/client'
import { useSignalR } from '../hooks/useSignalR'
import StatusBadge from '../components/StatusBadge'
import SeverityBadge from '../components/SeverityBadge'
import type { Review, FindingSeverity } from '../types'

const SEVERITIES: FindingSeverity[] = ['Critical', 'High', 'Medium', 'Low', 'Info']

function countBySeverity(review: Review, severity: FindingSeverity) {
  return review.findings.filter(f => f.severity === severity).length
}

export default function ReviewListPage() {
  const navigate = useNavigate()
  useSignalR()

  const { data: reviews = [], isLoading, error } = useQuery({
    queryKey: ['reviews'],
    queryFn: () => reviewsApi.list(),
    refetchInterval: 10_000,
  })

  if (isLoading) return <div className="text-center py-20 text-muted-foreground">Loading reviews…</div>
  if (error) return <div className="text-center py-20 text-destructive">Failed to load reviews.</div>

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold">Code Reviews</h1>
        <button
          onClick={() => navigate('/upload')}
          className="px-4 py-2 bg-primary text-primary-foreground rounded-md text-sm font-medium hover:bg-primary/90 transition-colors"
        >
          Upload Diff
        </button>
      </div>

      {reviews.length === 0 ? (
        <div className="text-center py-20 text-muted-foreground">No reviews yet. Upload a diff to get started.</div>
      ) : (
        <div className="overflow-x-auto rounded-lg border">
          <table className="w-full text-sm">
            <thead className="bg-muted/50">
              <tr>
                <th className="text-left px-4 py-3 font-medium">Repository</th>
                <th className="text-left px-4 py-3 font-medium">PR #</th>
                <th className="text-left px-4 py-3 font-medium">Status</th>
                <th className="text-left px-4 py-3 font-medium">Score</th>
                <th className="text-left px-4 py-3 font-medium">Findings</th>
                <th className="text-left px-4 py-3 font-medium">Created</th>
              </tr>
            </thead>
            <tbody>
              {reviews.map(review => (
                <tr
                  key={review.id}
                  onClick={() => navigate(`/reviews/${review.id}`)}
                  className="border-t hover:bg-accent cursor-pointer transition-colors"
                >
                  <td className="px-4 py-3 font-medium">{review.repoFullName}</td>
                  <td className="px-4 py-3 text-muted-foreground">#{review.prNumber}</td>
                  <td className="px-4 py-3"><StatusBadge status={review.status} /></td>
                  <td className="px-4 py-3">
                    {review.status === 'Completed' ? (
                      <span className="font-bold">{review.overallScore}</span>
                    ) : '—'}
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex gap-1 flex-wrap">
                      {SEVERITIES.map(s => {
                        const count = countBySeverity(review, s)
                        if (count === 0) return null
                        return (
                          <span key={s} className="flex items-center gap-0.5">
                            <SeverityBadge severity={s} size="sm" />
                            <span className="text-xs font-medium">{count}</span>
                          </span>
                        )
                      })}
                      {review.findings.length === 0 && review.status === 'Completed' && (
                        <span className="text-xs text-green-600">Clean</span>
                      )}
                    </div>
                  </td>
                  <td className="px-4 py-3 text-muted-foreground text-xs">
                    {new Date(review.createdAt).toLocaleString()}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
