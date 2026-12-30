import { Select } from '@base-ui/react/select'
import { type FormEvent, useEffect, useState } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { getOrSignedOut, HttpError, putOrSignedOut } from '../api.ts'
import type { Repository } from './RepositoryList.tsx'

type Strictness = 'relaxed' | 'normal' | 'strict'

type Settings = {
  strictness: Strictness
  ignoredPaths: string[]
  customInstructions: string | null
}

type Form = { strictness: Strictness; ignoredPaths: string; customInstructions: string }

type Status = 'loading' | 'ready' | 'saving' | 'forbidden' | 'invalid' | 'failed'

const strictnessOptions: { value: Strictness; label: string }[] = [
  { value: 'relaxed', label: 'Relaxed: high severity only' },
  { value: 'normal', label: 'Normal: medium and high severity' },
  { value: 'strict', label: 'Strict: every finding' },
]

const messages: Partial<Record<Status, string>> = {
  forbidden: 'You need admin rights on this repository to change its settings.',
  invalid: 'Check the limits: at most 50 paths of 200 characters, and 2,000 characters of instructions.',
  failed: 'Something went wrong. Try again.',
}

const maxInstructions = 2000

function toForm(settings: Settings): Form {
  return {
    strictness: settings.strictness,
    ignoredPaths: settings.ignoredPaths.join('\n'),
    customInstructions: settings.customInstructions ?? '',
  }
}

function statusOf(error: unknown): Status {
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
  const [status, setStatus] = useState<Status>('loading')

  useEffect(() => {
    getOrSignedOut<Settings>(path)
      .then((settings) => {
        if (!settings) {
          location.reload()
          return
        }
        setForm(toForm(settings))
        setStatus('ready')
      })
      .catch((error: unknown) => setStatus(statusOf(error)))
  }, [path])

  function change(update: Partial<Form>) {
    setForm((current) => current && { ...current, ...update })
  }

  async function save(event: FormEvent) {
    event.preventDefault()
    if (!form) {
      return
    }
    setStatus('saving')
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
      toast.success('Settings saved', { description: 'The next review uses them.' })
    } catch (error) {
      toast.error(messages[statusOf(error)])
    }
    setStatus('ready')
  }

  return (
    <section>
      <p>
        <Link to="/">← Repositories</Link>
      </p>
      <h1>{repository.fullName} settings</h1>
      {status === 'loading' && <p>Loading…</p>}
      {form && (
        <form className="settings" onSubmit={save}>
          <Select.Root
            items={strictnessOptions}
            value={form.strictness}
            onValueChange={(strictness) => strictness && change({ strictness })}
          >
            <div className="field">
              <Select.Label>Strictness</Select.Label>
              <Select.Trigger className="select">
                <Select.Value />
                <Select.Icon aria-hidden>▾</Select.Icon>
              </Select.Trigger>
            </div>
            <Select.Portal>
              <Select.Positioner sideOffset={4} alignItemWithTrigger={false}>
                <Select.Popup className="select-popup">
                  {strictnessOptions.map((option) => (
                    <Select.Item key={option.value} value={option.value} className="select-item">
                      <Select.ItemText>{option.label}</Select.ItemText>
                      <Select.ItemIndicator aria-hidden>✓</Select.ItemIndicator>
                    </Select.Item>
                  ))}
                </Select.Popup>
              </Select.Positioner>
            </Select.Portal>
          </Select.Root>
          <label>
            Ignored paths
            <textarea
              rows={5}
              value={form.ignoredPaths}
              placeholder={'**/*.lock\ndocs/**'}
              onChange={(event) => change({ ignoredPaths: event.target.value })}
            />
            <small>
              One glob per line. <code>*</code> matches within a folder, <code>**</code> across
              folders. Ignored files are not reviewed and do not count toward the size limits.
            </small>
          </label>
          <label>
            Custom instructions
            <textarea
              rows={6}
              maxLength={maxInstructions}
              value={form.customInstructions}
              placeholder="Focus on input validation in the API controllers."
              onChange={(event) => change({ customInstructions: event.target.value })}
            />
            <small>
              Hints for the reviewer about what matters here. They cannot change how it works.{' '}
              {form.customInstructions.length} / {maxInstructions}
            </small>
          </label>
          <button className="button primary" type="submit" disabled={status === 'saving'}>
            {status === 'saving' ? 'Saving…' : 'Save'}
          </button>
        </form>
      )}
      {!form && messages[status] && <p role="alert">{messages[status]}</p>}
    </section>
  )
}
