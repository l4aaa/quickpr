import { Link } from 'react-router'
import { Icon } from '../Icon.tsx'
import { useNow } from '../useNow.ts'
import { formatAgo, formatSeconds } from './format.ts'
import type { Repository } from './RepositoryList.tsx'
import { type Review, statusText } from './review.ts'

function duration({ startedAt, finishedAt }: Review): string {
  return startedAt && finishedAt
    ? formatSeconds(Math.round((Date.parse(finishedAt) - Date.parse(startedAt)) / 1000))
    : '–'
}

export function ReviewTable({ repository, reviews }: { repository: Repository; reviews: Review[] }) {
  const now = useNow(10_000)

  return (
    <div className="panel">
      <table className="table review-table">
        <thead>
          <tr>
            <th>Pull request</th>
            <th>Status</th>
            <th className="number">Findings</th>
            <th className="number wide-only">Duration</th>
            <th className="number wide-only">Finished</th>
          </tr>
        </thead>
        <tbody>
          {reviews.map((review) => (
            <tr key={review.id}>
              <td>
                <a className="pull-request" href={`${repository.url}/pull/${review.pullRequestNumber}`}>
                  {review.pullRequestTitle}
                </a>
                <small>
                  #{review.pullRequestNumber} · <code>{review.headSha.slice(0, 7)}</code>
                </small>
              </td>
              <td>
                <span className={`status ${review.status}`}>
                  <Icon name={review.status === 'pending' ? 'queued' : review.status} />
                  {statusText(review)}
                </span>
                {review.status === 'failed' && (
                  <small className="next-step">
                    Push a new commit, or close and reopen the pull request, to try again.
                  </small>
                )}
              </td>
              <td className="number">
                {review.status === 'completed' ? (
                  <Link
                    className="count"
                    to={`/repositories/${repository.id}/reviews/${review.id}`}
                    aria-label={`Findings in ${review.pullRequestTitle}: ${review.findings}`}
                  >
                    {review.findings}
                  </Link>
                ) : (
                  '–'
                )}
              </td>
              <td className="number muted wide-only">{duration(review)}</td>
              <td className="number muted wide-only">
                {review.finishedAt ? formatAgo(review.finishedAt, now) : '–'}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
