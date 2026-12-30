import { useEffect, useState } from 'react'
import { getOrSignedOut } from '../api.ts'
import { Icon } from '../Icon.tsx'
import { announceAccessUpdated, openOnGitHub } from './githubPopup.ts'

export function AddRepositoriesButton() {
  const [installUrl, setInstallUrl] = useState<string>()

  useEffect(() => {
    getOrSignedOut<{ url: string }>('/api/app/install-url')
      .then((response) => setInstallUrl(response?.url))
      .catch(() => setInstallUrl(undefined))
  }, [])

  return (
    <button
      type="button"
      className="button primary"
      disabled={!installUrl}
      onClick={() => installUrl && openOnGitHub(installUrl)}
    >
      <Icon name="add" />
      Add repositories
    </button>
  )
}

export function AccessUpdated() {
  useEffect(() => {
    announceAccessUpdated()
    window.close()
  }, [])

  return (
    <main>
      <div className="panel empty">
        <h1>Repository access updated</h1>
        <p>You can close this window.</p>
        <a href="/">Back to QuickPR</a>
      </div>
    </main>
  )
}
