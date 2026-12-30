import { Icon } from './Icon.tsx'

export function Loading({ what }: { what: string }) {
  return (
    <div className="panel loading" role="status">
      <span className="muted">Loading {what}…</span>
      <i />
      <i />
      <i />
    </div>
  )
}

export function ErrorMessage({ text, onRetry }: { text: string; onRetry?: () => void }) {
  return (
    <div className="error" role="alert">
      <Icon name="alert" />
      <span>{text}</span>
      {onRetry && (
        <button className="button" type="button" onClick={onRetry}>
          Try again
        </button>
      )}
    </div>
  )
}
