import { type FormEvent, useState } from 'react'
import { putOrSignedOut } from '../api.ts'
import { Icon } from '../Icon.tsx'
import type { Feedback } from './finding.ts'

const maxReason = 500

const messages = {
  saved: 'Feedback saved. Later reviews of similar code can use it as an example.',
  reasonSaved: 'Reason saved. Later reviews of similar code can use it as an example.',
  failed: 'Your feedback was not saved. Try again.',
}

export function FindingFeedback({ path, initial }: { path: string; initial: Feedback | null }) {
  const [feedback, setFeedback] = useState(initial)
  const [reason, setReason] = useState(initial?.reason ?? '')
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState<keyof typeof messages | null>(initial && 'saved')

  async function save(next: Feedback, saved: 'saved' | 'reasonSaved') {
    if (saving) {
      return
    }
    setSaving(true)
    setMessage(null)
    try {
      if (!(await putOrSignedOut(path, next))) {
        location.reload()
        return
      }
      setFeedback(next)
      setReason(next.reason ?? '')
      setMessage(saved)
    } catch {
      setMessage('failed')
    }
    setSaving(false)
  }

  function saveReason(event: FormEvent) {
    event.preventDefault()
    if (feedback) {
      void save({ ...feedback, reason: reason.trim() || null }, 'reasonSaved')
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
            onClick={() => feedback?.helpful !== helpful && save({ helpful, reason: null }, 'saved')}
          >
            <Icon name={helpful ? 'helpful' : 'notHelpful'} />
            {helpful ? 'Helpful' : 'Not helpful'}
          </button>
        ))}
      </div>
      {feedback && (
        <form onSubmit={saveReason}>
          <label>
            Reason (optional)
            <input
              className="input"
              maxLength={maxReason}
              value={reason}
              onChange={(event) => setReason(event.target.value)}
            />
          </label>
          <button className="button" type="submit" aria-disabled={saving}>
            Save reason
          </button>
        </form>
      )}
      <p className={message === 'failed' ? 'failed' : undefined} role="status">
        {message && messages[message]}
      </p>
    </div>
  )
}
