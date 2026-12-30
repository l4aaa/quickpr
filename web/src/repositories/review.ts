export type ReviewStatus = 'pending' | 'queued' | 'running' | 'completed' | 'skipped' | 'failed'

export type Review = {
  id: string
  pullRequestNumber: number
  pullRequestTitle: string
  headSha: string
  status: ReviewStatus
  skipReason: string | null
  findings: number
  startedAt: string | null
  finishedAt: string | null
}

export type Progress = {
  reviewId: string
  status: ReviewStatus
  chunksDone: number | null
  chunks: number | null
}

const labels: Record<ReviewStatus, string> = {
  pending: 'Queued',
  queued: 'Queued',
  running: 'Reviewing',
  completed: 'Completed',
  skipped: 'Skipped',
  failed: 'Failed',
}

const skipReasons: Record<string, string> = {
  closed: 'closed',
  outdated: 'newer commit',
  tooManyFiles: 'too many files',
  tooManyLines: 'too many lines',
  nothingToReview: 'nothing to review',
  draft: 'draft',
  byBot: 'opened by a bot',
}

export function statusText(review: Review, progress?: Progress): string {
  if (review.status === 'running' && progress?.chunks) {
    return `Reviewing part ${Math.min(progress.chunksDone! + 1, progress.chunks)} of ${progress.chunks}`
  }
  if (review.status === 'skipped' && review.skipReason) {
    return `Skipped: ${skipReasons[review.skipReason] ?? review.skipReason}`
  }
  return labels[review.status]
}
