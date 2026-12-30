import { type FormEvent, useEffect, useState } from 'react'
import { getOrSignedOut, HttpError, putOrSignedOut } from '../api.ts'
import { ErrorMessage, Loading } from '../Messages.tsx'
import { RepositoryHeader } from './RepositoryHeader.tsx'
import type { Repository } from './RepositoryList.tsx'

type Strictness = 'relaxed' | 'normal' | 'strict'

type Settings = {
  strictness: Strictness
  ignoredPaths: string[]
  customInstructions: string | null
}

type Form = { strictness: Strictness; ignoredPaths: string; customInstructions: string }

type Failure = 'forbidden' | 'invalid' | 'failed'

const strictnessOptions: { value: Strictness; name: string; meaning: string }[] = [
  { value: 'relaxed', name: 'Relaxed', meaning: 'High severity only' },
  { value: 'normal', name: 'Normal', meaning: 'Medium and high severity' },
  { value: 'strict', name: 'Strict', meaning: 'Every finding' },
]

const messages = {
  saved: 'Settings saved. The next review uses them.',
  forbidden: 'You need admin rights on this repository to change its settings.',
  invalid: 'Check the limits: at most 50 paths of 200 characters, and 2,000 characters of instructions.',
  failed: 'Your settings were not saved. Try again.',
}

const maxInstructions = 2000

function toForm(settings: Settings): Form {
  return {
    strictness: settings.strictness,
    ignoredPaths: settings.ignoredPaths.join('\n'),
    customInstructions: settings.customInstructions ?? '',
  }
}

function failureOf(error: unknown): Failure {
  if (error instanceof HttpError && error.status === 403) {
    return 'forbidden'
  }
  if (error instanceof HttpError && error.status === 400) {
    return 'invalid'
  }
  return 'failed'
}

export function RepositorySettings({ repository }: { repository: Repository }) {
  const path = `/api/repositories/${repository.id}/settings`
  const [form, setForm] = useState<Form | null>(null)
  const [loadFailure, setLoadFailure] = useState<Failure | null>(null)
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState<keyof typeof messages | null>(null)

  useEffect(() => {
    getOrSignedOut<Settings>(path)
      .then((settings) => {
        if (!settings) {
          location.reload()
          return
        }
        setForm(toForm(settings))
      })
      .catch((error: unknown) => setLoadFailure(failureOf(error)))
  }, [path])

  function change(update: Partial<Form>) {
    setForm((current) => current && { ...current, ...update })
  }

  async function save(event: FormEvent) {
    event.preventDefault()
    if (!form || saving) {
      return
    }
    setSaving(true)
    setMessage(null)
    try {
      const signedIn = await putOrSignedOut(path, {
        strictness: form.strictness,
        ignoredPaths: form.ignoredPaths.split('\n'),
        customInstructions: form.customInstructions,
      })
      if (!signedIn) {
        location.reload()
        return
      }
      setMessage('saved')
    } catch (error) {
      setMessage(failureOf(error))
    }
    setSaving(false)
  }

  return (
    <section>
      <RepositoryHeader repository={repository} />
      {!form && !loadFailure && <Loading what="settings" />}
      {loadFailure === 'forbidden' && <ErrorMessage text={messages.forbidden} />}
      {loadFailure && loadFailure !== 'forbidden' && (
        <ErrorMessage text="Settings could not be loaded." onRetry={() => location.reload()} />
      )}
      {form && (
        <form className="panel settings" onSubmit={save}>
          <fieldset>
            <legend>Strictness</legend>
            <div className="options">
              {strictnessOptions.map(({ value, name, meaning }) => (
                <label key={value}>
                  <input
                    type="radio"
                    name="strictness"
                    checked={form.strictness === value}
                    onChange={() => change({ strictness: value })}
                  />
                  {name}
                  <small>{meaning}</small>
                </label>
              ))}
            </div>
          </fieldset>
          <div className="field">
            <label htmlFor="ignored-paths">Ignored paths</label>
            <textarea
              id="ignored-paths"
              className="input globs"
              aria-describedby="ignored-paths-help"
              rows={5}
              value={form.ignoredPaths}
              onChange={(event) => change({ ignoredPaths: event.target.value })}
            />
            <small id="ignored-paths-help">
              One glob per line, such as <code>docs/**</code>. <code>*</code> matches within a folder, <code>**</code>{' '}
              across folders. Ignored files are not reviewed and do not count toward the size limits.
            </small>
          </div>
          <div className="field">
            <label htmlFor="instructions">Custom instructions</label>
            <textarea
              id="instructions"
              className="input"
              aria-describedby="instructions-help"
              rows={6}
              maxLength={maxInstructions}
              value={form.customInstructions}
              onChange={(event) => change({ customInstructions: event.target.value })}
            />
            <small id="instructions-help">
              Hints for the reviewer about what matters here. They cannot change how it works.{' '}
              {form.customInstructions.length.toLocaleString('en')} / {maxInstructions.toLocaleString('en')}
            </small>
          </div>
          <div className="save">
            <button className="button primary" type="submit" aria-disabled={saving}>
              {saving ? 'Saving…' : 'Save'}
            </button>
            <p className={message && message !== 'saved' ? 'failed' : undefined} role="status">
              {message && messages[message]}
            </p>
          </div>
        </form>
      )}
    </section>
  )
}
