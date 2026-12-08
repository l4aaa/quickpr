import { type ComponentType, useCallback, useEffect, useState } from 'react'
import { Navigate, Route, Routes, useParams } from 'react-router'
import { getOrSignedOut } from './api.ts'
import { SignIn } from './auth/SignIn.tsx'
import { SignOutButton } from './auth/SignOutButton.tsx'
import { AddRepositoriesButton } from './repositories/RepositoryAccess.tsx'
import { onAccessUpdated } from './repositories/githubPopup.ts'
import { type Installation, type Repository, RepositoryList } from './repositories/RepositoryList.tsx'
import { RepositoryReviews } from './repositories/RepositoryReviews.tsx'
import { RepositorySettings } from './repositories/RepositorySettings.tsx'

type State =
  | { status: 'loading' }
  | { status: 'signedOut' }
  | { status: 'failed'; login?: string }
  | { status: 'ready'; login: string; installations: Installation[]; added: Set<number>; updated: boolean }

async function load(): Promise<State> {
  let login: string | undefined
  try {
    const user = await getOrSignedOut<{ login: string }>('/api/auth/me')
    if (!user) {
      return { status: 'signedOut' }
    }
    login = user.login
    const installations = await getOrSignedOut<Installation[]>('/api/repositories')
    return installations
      ? { status: 'ready', login, installations, added: new Set(), updated: false }
      : { status: 'signedOut' }
  } catch {
    return { status: 'failed', login }
  }
}

function repositoriesOf(installations: Installation[]): Repository[] {
  return installations.flatMap((installation) => installation.repositories)
}

function RepositoryPage({
  repositories,
  page: Page,
}: {
  repositories: Repository[]
  page: ComponentType<{ repository: Repository }>
}) {
  const { id } = useParams()
  const repository = repositories.find((candidate) => String(candidate.id) === id)

  return repository ? <Page key={repository.id} repository={repository} /> : <Navigate to="/" replace />
}

function App() {
  const [state, setState] = useState<State>({ status: 'loading' })

  useEffect(() => {
    load().then(setState)
  }, [])

  const reload = useCallback(async (announce: boolean) => {
    let installations: Installation[] | null
    try {
      installations = await getOrSignedOut<Installation[]>('/api/repositories')
    } catch {
      return
    }
    setState((current) => {
      if (current.status !== 'ready') {
        return current
      }
      if (!installations) {
        return { status: 'signedOut' }
      }
      const before = new Set(repositoriesOf(current.installations).map((repository) => repository.id))
      const after = repositoriesOf(installations).map((repository) => repository.id)
      const added = new Set(after.filter((id) => !before.has(id)))
      const changed = added.size > 0 || after.length !== before.size
      return {
        ...current,
        installations,
        added: changed ? added : current.added,
        updated: current.updated || announce || changed,
      }
    })
  }, [])

  useEffect(() => {
    const reloadOnFocus = () => reload(false)
    window.addEventListener('focus', reloadOnFocus)
    const stopListening = onAccessUpdated(() => reload(true))
    return () => {
      window.removeEventListener('focus', reloadOnFocus)
      stopListening()
    }
  }, [reload])

  const repositories = state.status === 'ready' ? repositoriesOf(state.installations) : []

  return (
    <main>
      <header>
        <h1>QuickPR</h1>
        {'login' in state && state.login && (
          <div className="account">
            <span>{state.login}</span>
            <SignOutButton />
          </div>
        )}
      </header>
      {state.status === 'loading' && <p>Loading…</p>}
      {state.status === 'signedOut' && <SignIn />}
      {state.status === 'failed' && <p role="alert">Something went wrong. Reload to try again.</p>}
      {state.status === 'ready' && (
        <Routes>
          <Route
            path="/"
            element={
              <section>
                <div className="heading">
                  <h2>Your repositories</h2>
                  <AddRepositoriesButton />
                </div>
                {state.updated && <p role="status">Repository access updated.</p>}
                <RepositoryList installations={state.installations} added={state.added} />
              </section>
            }
          />
          <Route
            path="/repositories/:id"
            element={<RepositoryPage repositories={repositories} page={RepositoryReviews} />}
          />
          <Route
            path="/repositories/:id/settings"
            element={<RepositoryPage repositories={repositories} page={RepositorySettings} />}
          />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      )}
    </main>
  )
}

export default App
