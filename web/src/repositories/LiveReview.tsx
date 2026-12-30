import { Icon } from '../Icon.tsx'
import { useNow } from '../useNow.ts'
import { formatAgo } from './format.ts'
import { type Progress, type Review, statusText } from './review.ts'

export function LiveReview({ review, progress }: { review: Review; progress?: Progress }) {
  const now = useNow(1000)

  return (
    <div className="panel live-review">
      <div>
        <h2>{statusText(review, progress)}</h2>
        <span className="muted">
          #{review.pullRequestNumber} {review.pullRequestTitle} · <code>{review.headSha.slice(0, 7)}</code>
        </span>
      </div>
      <span className="status running">
        <Icon name="running" />
        {review.startedAt ? `Started ${formatAgo(review.startedAt, now)}` : 'Starting'}
      </span>
      {progress?.chunks && (
        <div className="steps" aria-hidden="true">
          {Array.from({ length: progress.chunks }, (_, part) => (
            <span
              key={part}
              className={part < progress.chunksDone! ? 'done' : part === progress.chunksDone ? 'now' : undefined}
            />
          ))}
        </div>
      )}
    </div>
  )
}
