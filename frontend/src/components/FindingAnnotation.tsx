import { useState } from 'react'
import type { Finding } from '../types'
import SeverityBadge from './SeverityBadge'

interface Props {
  finding: Finding
}

export default function FindingAnnotation({ finding }: Props) {
  const [open, setOpen] = useState(false)

  return (
    <span className="relative inline-block">
      <button
        onClick={() => setOpen(o => !o)}
        className="ml-2 inline-flex items-center gap-1 text-xs px-1.5 py-0.5 rounded border border-current opacity-80 hover:opacity-100 transition-opacity"
        style={{ maxWidth: '280px' }}
        title={finding.message}
      >
        <SeverityBadge severity={finding.severity} size="sm" />
        <span className="truncate">{finding.message}</span>
      </button>
      {open && (
        <div className="absolute z-50 left-0 top-full mt-1 w-80 rounded-lg shadow-lg border bg-card p-3 text-sm">
          <div className="flex items-start justify-between gap-2 mb-2">
            <SeverityBadge severity={finding.severity} />
            <span className="text-xs text-muted-foreground">{finding.category}</span>
          </div>
          <p className="text-foreground mb-2">{finding.message}</p>
          {finding.suggestion && (
            <div className="bg-muted rounded p-2 text-xs text-muted-foreground">
              <strong>Suggestion:</strong> {finding.suggestion}
            </div>
          )}
          <button onClick={() => setOpen(false)} className="mt-2 text-xs text-muted-foreground hover:text-foreground">
            Close
          </button>
        </div>
      )}
    </span>
  )
}
