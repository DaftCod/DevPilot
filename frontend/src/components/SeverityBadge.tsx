import { clsx } from 'clsx'
import type { FindingSeverity } from '../types'

interface Props {
  severity: FindingSeverity
  size?: 'sm' | 'md'
}

const config: Record<FindingSeverity, { label: string; className: string; dot: string }> = {
  Critical: { label: 'Critical', className: 'bg-red-100 text-red-800 dark:bg-red-900 dark:text-red-200', dot: 'bg-red-500' },
  High: { label: 'High', className: 'bg-orange-100 text-orange-800 dark:bg-orange-900 dark:text-orange-200', dot: 'bg-orange-500' },
  Medium: { label: 'Medium', className: 'bg-yellow-100 text-yellow-800 dark:bg-yellow-900 dark:text-yellow-200', dot: 'bg-yellow-500' },
  Low: { label: 'Low', className: 'bg-blue-100 text-blue-800 dark:bg-blue-900 dark:text-blue-200', dot: 'bg-blue-400' },
  Info: { label: 'Info', className: 'bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-300', dot: 'bg-gray-400' },
}

export default function SeverityBadge({ severity, size = 'md' }: Props) {
  const { label, className, dot } = config[severity]
  return (
    <span className={clsx(
      'inline-flex items-center gap-1 rounded-full font-medium',
      size === 'sm' ? 'px-2 py-0.5 text-xs' : 'px-2.5 py-1 text-xs',
      className
    )}>
      <span className={clsx('w-1.5 h-1.5 rounded-full', dot)} />
      {label}
    </span>
  )
}
