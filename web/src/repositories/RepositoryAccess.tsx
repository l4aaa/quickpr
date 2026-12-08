import { useEffect, useState } from 'react'
import { getOrSignedOut } from '../api.ts'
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
      className="button"
      disabled={!installUrl}
      onClick={() => installUrl && openOnGitHub(installUrl)}
    >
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
      <p>Repository access updated. You can close this window.</p>
      <a href="/">Back to QuickPR</a>
    </main>
  )
}
