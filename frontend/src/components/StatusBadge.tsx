import { clsx } from 'clsx'
import type { ReviewStatus } from '../types'

interface Props {
  status: ReviewStatus
}

const config: Record<ReviewStatus, { label: string; className: string }> = {
  Queued: { label: 'Queued', className: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-300' },
  Running: { label: 'Running', className: 'bg-blue-100 text-blue-700 dark:bg-blue-900 dark:text-blue-300 animate-pulse' },
  Completed: { label: 'Completed', className: 'bg-green-100 text-green-700 dark:bg-green-900 dark:text-green-300' },
  Failed: { label: 'Failed', className: 'bg-red-100 text-red-700 dark:bg-red-900 dark:text-red-300' },
}

export default function StatusBadge({ status }: Props) {
  const { label, className } = config[status]
  return (
    <span className={clsx('inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium', className)}>
      {label}
    </span>
  )
}
