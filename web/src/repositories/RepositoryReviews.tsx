import { type HubConnection, HubConnectionBuilder } from '@microsoft/signalr'
import { useEffect, useState } from 'react'
import { getOrSignedOut, HttpError } from '../api.ts'
import { ErrorMessage, Loading } from '../Messages.tsx'
import { LiveReview } from './LiveReview.tsx'
import { RepositoryHeader } from './RepositoryHeader.tsx'
import type { Repository } from './RepositoryList.tsx'
import { type Progress, type Review, statusText } from './review.ts'
import { ReviewTable } from './ReviewTable.tsx'

type Status = 'loading' | 'ready' | 'forbidden' | 'failed'

type Connection = 'connecting' | 'live' | 'reconnecting' | 'offline'

const connectionLabels: Record<Connection, string> = {
  connecting: 'Connecting…',
  live: 'Live',
  reconnecting: 'Reconnecting…',
  offline: 'Not live. Reload to try again.',
}

export function RepositoryReviews({ repository }: { repository: Repository }) {
  const [reviews, setReviews] = useState<Review[]>([])
  const [progress, setProgress] = useState<Record<string, Progress>>({})
  const [updatedId, setUpdatedId] = useState<string>()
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
      setUpdatedId(event.reviewId)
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

  const running = reviews.filter((review) => review.status === 'running')
  const others = reviews.filter((review) => review.status !== 'running')
  const updated = reviews.find((review) => review.id === updatedId)

  return (
    <section>
      <RepositoryHeader repository={repository}>
        {status === 'ready' && <span className={`connection ${connection}`}>{connectionLabels[connection]}</span>}
      </RepositoryHeader>
      <p className="visually-hidden" role="status">
        {updated && `#${updated.pullRequestNumber}: ${statusText(updated, progress[updated.id])}`}
      </p>
      {status === 'loading' && <Loading what="reviews" />}
      {status === 'forbidden' && <ErrorMessage text="You need admin rights on this repository to see its reviews." />}
      {status === 'failed' && (
        <ErrorMessage text="Reviews could not be loaded." onRetry={() => location.reload()} />
      )}
      {status === 'ready' && reviews.length === 0 && (
        <div className="panel empty">
          <h2>No reviews yet</h2>
          <p>Open or update a pull request to start one.</p>
        </div>
      )}
      {running.map((review) => (
        <LiveReview key={review.id} review={review} progress={progress[review.id]} />
      ))}
      {others.length > 0 && <ReviewTable repository={repository} reviews={others} />}
    </section>
  )
}
