import { type HubConnection, HubConnectionBuilder } from '@microsoft/signalr'
import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { getOrSignedOut, HttpError } from '../api.ts'
import { formatSeconds } from './format.ts'
import type { Repository } from './RepositoryList.tsx'

type ReviewStatus = 'pending' | 'queued' | 'running' | 'completed' | 'skipped' | 'failed'

type Review = {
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

type Progress = {
  reviewId: string
  status: ReviewStatus
  chunksDone: number | null
  chunks: number | null
}

type Status = 'loading' | 'ready' | 'forbidden' | 'failed'

type Connection = 'connecting' | 'live' | 'reconnecting' | 'offline'

const skipReasons: Record<string, string> = {
  closed: 'closed',
  outdated: 'newer commit',
  tooManyFiles: 'too many files',
  tooManyLines: 'too many lines',
  nothingToReview: 'nothing to review',
  draft: 'draft',
  byBot: 'opened by a bot',
}

const connectionLabels: Record<Connection, string> = {
  connecting: 'Connecting…',
  live: 'Live',
  reconnecting: 'Reconnecting…',
  offline: 'Not live. Reload to try again.',
}

function duration(review: Review): string {
  if (!review.startedAt || !review.finishedAt) {
    return '–'
  }
  return formatSeconds(Math.round((Date.parse(review.finishedAt) - Date.parse(review.startedAt)) / 1000))
}

function statusText(review: Review, progress?: Progress): string {
  if (review.status === 'running' && progress?.chunks) {
    return `reviewing part ${Math.min(progress.chunksDone! + 1, progress.chunks)} of ${progress.chunks}`
  }
  if (review.status === 'skipped' && review.skipReason) {
    return `skipped: ${skipReasons[review.skipReason] ?? review.skipReason}`
  }
  return review.status
}

export function RepositoryReviews({ repository }: { repository: Repository }) {
  const [reviews, setReviews] = useState<Review[]>([])
  const [progress, setProgress] = useState<Record<string, Progress>>({})
  const [status, setStatus] = useState<Status>('loading')
  const [connection, setConnection] = useState<Connection>('connecting')

  useEffect(() => {
    const path = `/api/repositories/${repository.id}/reviews`
    const load = () =>
      getOrSignedOut<Review[]>(path).then(
        (loaded) => {
          if (!loaded) {
            location.reload()
            return
          }
          setReviews(loaded)
          setStatus('ready')
        },
        (error: unknown) => setStatus(error instanceof HttpError && error.status === 403 ? 'forbidden' : 'failed'),
      )
    const hub: HubConnection = new HubConnectionBuilder()
      .withUrl('/hubs/reviews')
      .withAutomaticReconnect()
      .build()
    const watch = async () => {
      const allowed = await hub.invoke<boolean>('Watch', repository.id)
      setConnection(allowed ? 'live' : 'offline')
      await load()
    }

    hub.on('progress', (event: Progress) => {
      setProgress((current) => ({ ...current, [event.reviewId]: event }))
      if (event.chunks === null) {
        void load()
        return
      }
      setReviews((current) =>
        current.map((review) => (review.id === event.reviewId ? { ...review, status: event.status } : review)),
      )
    })
    hub.onreconnecting(() => setConnection('reconnecting'))
    hub.onreconnected(() => void watch().catch(() => setConnection('offline')))
    hub.onclose(() => setConnection('offline'))

    load()
      .then(() => hub.start())
      .then(watch)
      .catch(() => setConnection('offline'))

    return () => {
      void hub.stop()
    }
  }, [repository.id])

  return (
    <section>
      <p className="links">
        <Link to="/">← Repositories</Link>
        <Link to={`/repositories/${repository.id}/statistics`}>Statistics</Link>
        <Link to={`/repositories/${repository.id}/settings`}>Settings</Link>
      </p>
      <div className="title">
        <h1>{repository.fullName} reviews</h1>
        {status === 'ready' && <span className={`connection ${connection}`}>{connectionLabels[connection]}</span>}
      </div>
      {status === 'loading' && <p>Loading…</p>}
      {status === 'forbidden' && (
        <p role="alert">You need admin rights on this repository to see its reviews.</p>
      )}
      {status === 'failed' && <p role="alert">Something went wrong. Reload to try again.</p>}
      {status === 'ready' && reviews.length === 0 && (
        <p>No reviews yet. Open or update a pull request to start one.</p>
      )}
      {status === 'ready' && reviews.length > 0 && (
        <table className="reviews">
          <thead>
            <tr>
              <th>Pull request</th>
              <th>Commit</th>
              <th>Status</th>
              <th>Findings</th>
              <th>Duration</th>
            </tr>
          </thead>
          <tbody>
            {reviews.map((review) => (
              <tr key={review.id}>
                <td>
                  <a href={`${repository.url}/pull/${review.pullRequestNumber}`}>
                    #{review.pullRequestNumber} {review.pullRequestTitle}
                  </a>
                </td>
                <td>
                  <code>{review.headSha.slice(0, 7)}</code>
                </td>
                <td className={`status ${review.status}`}>{statusText(review, progress[review.id])}</td>
                <td>
                  {review.status === 'completed' ? (
                    <Link to={`/repositories/${repository.id}/reviews/${review.id}`}>{review.findings}</Link>
                  ) : (
                    '–'
                  )}
                </td>
                <td>{duration(review)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
