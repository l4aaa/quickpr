import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { getOrSignedOut, HttpError } from '../api.ts'
import { Icon } from '../Icon.tsx'
import { ErrorMessage, Loading } from '../Messages.tsx'
import { FindingCard } from './FindingCard.tsx'
import { bySeverity, type Finding } from './finding.ts'
import type { Repository } from './RepositoryList.tsx'

type Review = {
  pullRequestNumber: number
  pullRequestTitle: string
  headSha: string
  findings: Finding[]
}

const finalErrors: Record<number, string> = {
  403: 'You need admin rights on this repository to see its findings.',
  404: 'This review does not exist or is not completed.',
}

function countText(count: number): string {
  return `${count} possible ${count === 1 ? 'problem' : 'problems'}`
}

export function ReviewFindings({ repository }: { repository: Repository }) {
  const { reviewId } = useParams()
  const api = `/api/repositories/${repository.id}`
  const [review, setReview] = useState<Review | null>(null)
  const [errorStatus, setErrorStatus] = useState<number | null>(null)

  useEffect(() => {
    getOrSignedOut<Review>(`${api}/reviews/${reviewId}`)
      .then((loaded) => (loaded ? setReview(loaded) : location.reload()))
      .catch((failure: unknown) => setErrorStatus(failure instanceof HttpError ? failure.status : 0))
  }, [api, reviewId])

  return (
    <section>
      <div className="page-header">
        <Link className="back" to={`/repositories/${repository.id}`}>
          <Icon name="back" />
          Reviews
        </Link>
        {review && (
          <>
            <div className="title">
              <h1>{review.pullRequestTitle}</h1>
              <a className="button" href={`${repository.url}/pull/${review.pullRequestNumber}`}>
                Open on GitHub
              </a>
            </div>
            <p className="muted">
              #{review.pullRequestNumber} · <code>{review.headSha.slice(0, 7)}</code> ·{' '}
              {countText(review.findings.length)}. Comments come from a small local model and can be wrong.
            </p>
          </>
        )}
      </div>
      {errorStatus !== null &&
        (finalErrors[errorStatus] ? (
          <ErrorMessage text={finalErrors[errorStatus]} />
        ) : (
          <ErrorMessage text="Findings could not be loaded." onRetry={() => location.reload()} />
        ))}
      {!review && errorStatus === null && <Loading what="findings" />}
      {review?.findings.length === 0 && (
        <div className="panel empty">
          <h2>No findings in this review</h2>
          <p>The model can miss problems, so this does not replace your own review.</p>
        </div>
      )}
      {review && review.findings.length > 0 && (
        <ul className="findings">
          {review.findings.toSorted(bySeverity).map((finding) => (
            <FindingCard
              key={finding.id}
              finding={finding}
              commitUrl={`${repository.url}/blob/${review.headSha}`}
              api={api}
            />
          ))}
        </ul>
      )}
    </section>
  )
}
