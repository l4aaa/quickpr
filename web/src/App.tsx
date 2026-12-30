import { type ComponentType, useCallback, useEffect, useRef, useState } from 'react'
import { Link, Navigate, Route, Routes, useParams } from 'react-router'
import { toast } from 'sonner'
import { getOrSignedOut } from './api.ts'
import { SignIn } from './auth/SignIn.tsx'
import { SignOutButton } from './auth/SignOutButton.tsx'
import { Mark } from './Mark.tsx'
import { ErrorMessage, Loading } from './Messages.tsx'
import { AddRepositoriesButton } from './repositories/RepositoryAccess.tsx'
import { onAccessUpdated } from './repositories/githubPopup.ts'
import { type Installation, type Repository, RepositoryList } from './repositories/RepositoryList.tsx'
import { RepositoryReviews } from './repositories/RepositoryReviews.tsx'
import { RepositorySettings } from './repositories/RepositorySettings.tsx'
import { RepositoryStatistics } from './repositories/RepositoryStatistics.tsx'
import { ReviewFindings } from './repositories/ReviewFindings.tsx'

type State =
  | { status: 'loading' }
  | { status: 'signedOut' }
  | { status: 'failed'; login?: string }
  | { status: 'ready'; login: string; installations: Installation[]; added: Set<number> }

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
      ? { status: 'ready', login, installations, added: new Set() }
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
  const shown = useRef<Installation[] | null>(null)

  useEffect(() => {
    load().then(setState)
  }, [])

  useEffect(() => {
    shown.current = state.status === 'ready' ? state.installations : null
  }, [state])

  const reload = useCallback(async (announce: boolean) => {
    let installations: Installation[] | null
    try {
      installations = await getOrSignedOut<Installation[]>('/api/repositories')
    } catch {
      return
    }
    if (!shown.current) {
      return
    }
    if (!installations) {
      setState({ status: 'signedOut' })
      return
    }
    const before = new Set(repositoriesOf(shown.current).map((repository) => repository.id))
    const after = repositoriesOf(installations).map((repository) => repository.id)
    const added = new Set(after.filter((id) => !before.has(id)))
    const changed = added.size > 0 || after.length !== before.size
    if (announce || changed) {
      toast.success('Repository access updated')
    }
    setState((current) =>
      current.status === 'ready'
        ? { ...current, installations, added: changed ? added : current.added }
        : current,
    )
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

  if (state.status === 'signedOut') {
    return <SignIn />
  }

  const repositories = state.status === 'ready' ? repositoriesOf(state.installations) : []

  return (
    <>
      <header className="app-bar">
        <div className="app-bar-content">
          <Link className="brand" to="/">
            <Mark />
            QuickPR
          </Link>
          {'login' in state && state.login && (
            <>
              <span>{state.login}</span>
              <SignOutButton />
            </>
          )}
        </div>
      </header>
      <main>
        {state.status === 'loading' && (
          <div className="page-header">
            <Loading what="repositories" />
          </div>
        )}
        {state.status === 'failed' && (
          <div className="page-header">
            <ErrorMessage text="Your repositories could not be loaded." onRetry={() => location.reload()} />
          </div>
        )}
        {state.status === 'ready' && (
          <Routes>
            <Route
              path="/"
              element={
                <section>
                  <div className="page-header">
                    <div className="title">
                      <h1>Your repositories</h1>
                      <AddRepositoriesButton />
                    </div>
                  </div>
                  <RepositoryList installations={state.installations} added={state.added} />
                </section>
              }
            />
            <Route
              path="/repositories/:id"
              element={<RepositoryPage repositories={repositories} page={RepositoryReviews} />}
            />
            <Route
              path="/repositories/:id/reviews/:reviewId"
              element={<RepositoryPage repositories={repositories} page={ReviewFindings} />}
            />
            <Route
              path="/repositories/:id/statistics"
              element={<RepositoryPage repositories={repositories} page={RepositoryStatistics} />}
            />
            <Route
              path="/repositories/:id/settings"
              element={<RepositoryPage repositories={repositories} page={RepositorySettings} />}
            />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        )}
      </main>
    </>
  )
}

export default App
