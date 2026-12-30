import { type FormEvent, useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { toast } from 'sonner'
import { getOrSignedOut, HttpError, putOrSignedOut } from '../api.ts'
import type { Repository } from './RepositoryList.tsx'

type Feedback = { helpful: boolean; reason: string | null }

type Finding = {
  id: string
  path: string
  line: number
  lineText: string
  category: string
  severity: string
  message: string
  suggestion: string | null
  feedback: Feedback | null
}

type Review = {
  pullRequestNumber: number
  pullRequestTitle: string
  headSha: string
  findings: Finding[]
}

const maxReason = 500

const loadErrors: Record<number, string> = {
  403: 'You need admin rights on this repository to see its findings.',
  404: 'This review does not exist or is not completed.',
}

function FindingFeedback({ path, initial }: { path: string; initial: Feedback | null }) {
  const [feedback, setFeedback] = useState(initial)
  const [reason, setReason] = useState(initial?.reason ?? '')
  const [saving, setSaving] = useState(false)

  async function save(next: Feedback) {
    setSaving(true)
    try {
      if (!(await putOrSignedOut(path, next))) {
        location.reload()
        return
      }
      setFeedback(next)
      setReason(next.reason ?? '')
      toast.success('Feedback saved')
    } catch {
      toast.error('Your feedback was not saved. Try again.')
    }
    setSaving(false)
  }

  function saveReason(event: FormEvent) {
    event.preventDefault()
    if (feedback) {
      void save({ ...feedback, reason: reason.trim() || null })
    }
  }

  return (
    <div className="feedback">
      <div className="votes">
        {[true, false].map((helpful) => (
          <button
            key={String(helpful)}
            className="button"
            type="button"
            aria-pressed={feedback?.helpful === helpful}
            disabled={saving}
            onClick={() => feedback?.helpful !== helpful && save({ helpful, reason: null })}
          >
            {helpful ? 'Helpful' : 'Not helpful'}
          </button>
        ))}
      </div>
      {feedback && (
        <form onSubmit={saveReason}>
          <input
            aria-label="Reason (optional)"
            placeholder="Why? (optional)"
            maxLength={maxReason}
            value={reason}
            onChange={(event) => setReason(event.target.value)}
          />
          <button
            className="button"
            type="submit"
            disabled={saving || reason.trim() === (feedback.reason ?? '')}
          >
            Save reason
          </button>
        </form>
      )}
    </div>
  )
}

export function ReviewFindings({ repository }: { repository: Repository }) {
  const { reviewId } = useParams()
  const api = `/api/repositories/${repository.id}`
  const [review, setReview] = useState<Review | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    getOrSignedOut<Review>(`${api}/reviews/${reviewId}`)
      .then((loaded) => (loaded ? setReview(loaded) : location.reload()))
      .catch((failure: unknown) =>
        setError(
          (failure instanceof HttpError && loadErrors[failure.status]) || 'Something went wrong. Reload to try again.',
        ),
      )
  }, [api, reviewId])

  return (
    <section>
      <p>
        <Link to={`/repositories/${repository.id}`}>← Reviews</Link>
      </p>
      {error && <p role="alert">{error}</p>}
      {!review && !error && <p>Loading…</p>}
      {review && (
        <>
          <h2>
            <a href={`${repository.url}/pull/${review.pullRequestNumber}`}>
              #{review.pullRequestNumber} {review.pullRequestTitle}
            </a>
          </h2>
          {review.findings.length === 0 && <p>No findings in this review.</p>}
          <ul className="findings">
            {review.findings.map((finding) => (
              <li key={finding.id}>
                <h3>
                  {finding.category}, {finding.severity} severity
                </h3>
                <a
                  href={`${repository.url}/blob/${review.headSha}/${finding.path.split('/').map(encodeURIComponent).join('/')}#L${finding.line}`}
                >
                  {finding.path}, line {finding.line}
                </a>
                <pre>{finding.lineText}</pre>
                <p>{finding.message}</p>
                {finding.suggestion && <p>Suggestion: {finding.suggestion}</p>}
                <FindingFeedback path={`${api}/findings/${finding.id}/feedback`} initial={finding.feedback} />
              </li>
            ))}
          </ul>
        </>
      )}
    </section>
  )
}
