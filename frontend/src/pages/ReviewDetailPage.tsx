import { useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router-dom'
import { useEffect, useState } from 'react'
import { reviewsApi } from '../api/client'
import { useSignalR } from '../hooks/useSignalR'
import StatusBadge from '../components/StatusBadge'
import SeverityBadge from '../components/SeverityBadge'
import ScoreGauge from '../components/ScoreGauge'
import type { FindingCategory, FindingSeverity, Finding } from '../types'

const SEVERITIES: FindingSeverity[] = ['Critical', 'High', 'Medium', 'Low', 'Info']
const CATEGORIES: FindingCategory[] = ['Maintainability', 'Security', 'Performance', 'Conventions']

export default function ReviewDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { joinReview, leaveReview } = useSignalR()
  const [activeFilters, setActiveFilters] = useState<Set<FindingSeverity>>(new Set(SEVERITIES))
  const [activeTab, setActiveTab] = useState<'findings' | 'diff'>('findings')

  const { data: review, isLoading } = useQuery({
    queryKey: ['reviews', id],
    queryFn: () => reviewsApi.getById(id!),
    refetchInterval: (query) => {
      const status = (query.state.data as { status?: string } | null)?.status
      return status === 'Queued' || status === 'Running' ? 3000 : false
    },
    enabled: !!id,
  })

  useEffect(() => {
    if (!id) return
    joinReview(id)
    return () => leaveReview(id)
  }, [id, joinReview, leaveReview])

  const toggleFilter = (severity: FindingSeverity) => {
    setActiveFilters(prev => {
      const next = new Set<FindingSeverity>(prev)
      next.has(severity) ? next.delete(severity) : next.add(severity)
      return next
    })
  }

  const filteredFindings: Finding[] = review?.findings.filter(
    (f: Finding) => activeFilters.has(f.severity)
  ) ?? []

  const exportJson = () => {
    const blob = new Blob([JSON.stringify(review?.findings, null, 2)], { type: 'application/json' })
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = `review-${id}-findings.json`
    a.click()
    URL.revokeObjectURL(url)
  }

  if (isLoading) return <div className="text-center py-20 text-muted-foreground">Loading…</div>
  if (!review) return <div className="text-center py-20 text-destructive">Review not found.</div>

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col md:flex-row gap-6 items-start">
        <div className="flex-1 space-y-2">
          <div className="flex items-center gap-3">
            <h1 className="text-2xl font-bold">{review.repoFullName}</h1>
            <StatusBadge status={review.status} />
          </div>
          <p className="text-muted-foreground">
            PR #{review.prNumber} &nbsp;·&nbsp;
            <code className="text-xs bg-muted px-1 rounded">{review.commitSha.slice(0, 8)}</code>
          </p>
          {review.summary && <p className="text-sm text-foreground max-w-2xl">{review.summary}</p>}
        </div>
        {review.status === 'Completed' && (
          <div className="flex flex-col items-center gap-1">
            <ScoreGauge score={review.overallScore} />
            <span className="text-xs text-muted-foreground">Overall Score</span>
          </div>
        )}
      </div>

      {/* Rubric cards */}
      {review.status === 'Completed' && (
        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
          {CATEGORIES.map(cat => (
            <div key={cat} className="rounded-lg border bg-card p-4">
              <h3 className="text-xs font-medium text-muted-foreground uppercase tracking-wide mb-2">{cat}</h3>
              <div className="flex flex-col gap-1">
                {SEVERITIES
                  .filter(s => filteredFindings.some((f: Finding) => f.category === cat && f.severity === s))
                  .map(s => (
                    <div key={s} className="flex items-center justify-between">
                      <SeverityBadge severity={s} size="sm" />
                      <span className="text-sm font-medium">
                        {filteredFindings.filter((f: Finding) => f.category === cat && f.severity === s).length}
                      </span>
                    </div>
                  ))
                }
                {filteredFindings.filter((f: Finding) => f.category === cat).length === 0 && (
                  <span className="text-xs text-green-600">No issues</span>
                )}
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Severity filter bar */}
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-sm text-muted-foreground">Filter:</span>
        {SEVERITIES.map(s => (
          <button
            key={s}
            onClick={() => toggleFilter(s)}
            className={`transition-opacity ${activeFilters.has(s) ? 'opacity-100' : 'opacity-40'}`}
          >
            <SeverityBadge severity={s} />
          </button>
        ))}
        <button
          onClick={exportJson}
          className="ml-auto text-xs px-3 py-1.5 border rounded-md hover:bg-accent transition-colors"
        >
          Export JSON
        </button>
      </div>

      {/* Tabs */}
      <div className="border-b flex gap-4">
        {(['findings', 'diff'] as const).map(tab => (
          <button
            key={tab}
            onClick={() => setActiveTab(tab)}
            className={`pb-2 text-sm font-medium capitalize border-b-2 transition-colors ${
              activeTab === tab
                ? 'border-primary text-primary'
                : 'border-transparent text-muted-foreground hover:text-foreground'
            }`}
          >
            {tab} {tab === 'findings' && `(${filteredFindings.length})`}
          </button>
        ))}
      </div>

      {activeTab === 'findings' && (
        <div className="space-y-3">
          {filteredFindings.length === 0 ? (
            <div className="text-center py-10 text-muted-foreground">No findings match the current filter.</div>
          ) : (
            filteredFindings.map((f: Finding) => (
              <div key={f.id} className="rounded-lg border bg-card p-4 flex flex-col gap-2">
                <div className="flex items-start justify-between gap-2">
                  <div className="flex items-center gap-2">
                    <SeverityBadge severity={f.severity} />
                    <span className="text-xs text-muted-foreground">{f.category}</span>
                  </div>
                  <span className="text-xs text-muted-foreground font-mono">
                    {f.filePath}{f.lineNumber != null ? `:${f.lineNumber}` : ''}
                  </span>
                </div>
                <p className="text-sm">{f.message}</p>
                {f.suggestion && (
                  <p className="text-xs bg-muted rounded p-2 text-muted-foreground">
                    <strong>Suggestion:</strong> {f.suggestion}
                  </p>
                )}
              </div>
            ))
          )}
        </div>
      )}

      {activeTab === 'diff' && (
        <div className="text-sm">
          <p className="text-muted-foreground mb-3 text-xs">
            Diff viewer shows the raw patch. Inline annotations appear when findings reference specific lines.
          </p>
          <div className="rounded-lg border overflow-hidden">
            <DiffViewerWithAnnotations findings={filteredFindings} />
          </div>
        </div>
      )}
    </div>
  )
}

function DiffViewerWithAnnotations({ findings }: { findings: Finding[] }) {
  return (
    <div className="p-4 text-sm text-muted-foreground">
      <p>Diff content is available when the review was triggered by a webhook with diff data.</p>
      {findings.length > 0 && (
        <ul className="mt-3 space-y-1">
          {findings.map((f: Finding) => (
            <li key={f.id} className="flex items-center gap-2">
              <SeverityBadge severity={f.severity} size="sm" />
              <code className="text-xs">{f.filePath}{f.lineNumber != null ? `:${f.lineNumber}` : ''}</code>
              <span className="text-xs truncate">{f.message}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
