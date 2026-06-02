export type ReviewStatus = 'Queued' | 'Running' | 'Completed' | 'Failed'
export type FindingCategory = 'Maintainability' | 'Security' | 'Performance' | 'Conventions'
export type FindingSeverity = 'Info' | 'Low' | 'Medium' | 'High' | 'Critical'

export interface Finding {
  id: string
  reviewId: string
  filePath: string
  lineNumber: number | null
  category: FindingCategory
  severity: FindingSeverity
  message: string
  suggestion: string | null
}

export interface Review {
  id: string
  repoFullName: string
  prNumber: number
  commitSha: string
  status: ReviewStatus
  summary: string
  overallScore: number
  createdAt: string
  completedAt: string | null
  findings: Finding[]
}
