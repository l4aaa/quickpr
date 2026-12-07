import { type ComponentType, useEffect, useState } from 'react'
import { Navigate, Route, Routes, useParams } from 'react-router'
import { getOrSignedOut } from './api.ts'
import { SignIn } from './auth/SignIn.tsx'
import { SignOutButton } from './auth/SignOutButton.tsx'
import { type Repository, RepositoryList } from './repositories/RepositoryList.tsx'
import { RepositoryReviews } from './repositories/RepositoryReviews.tsx'
import { RepositorySettings } from './repositories/RepositorySettings.tsx'

type State =
  | { status: 'loading' }
  | { status: 'signedOut' }
  | { status: 'failed'; login?: string }
  | { status: 'ready'; login: string; repositories: Repository[] }

async function load(): Promise<State> {
  let login: string | undefined
  try {
    const user = await getOrSignedOut<{ login: string }>('/api/auth/me')
    if (!user) {
      return { status: 'signedOut' }
    }
    login = user.login
    const repositories = await getOrSignedOut<Repository[]>('/api/repositories')
    return repositories ? { status: 'ready', login, repositories } : { status: 'signedOut' }
  } catch {
    return { status: 'failed', login }
  }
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
                <h2>Your repositories</h2>
                <RepositoryList repositories={state.repositories} />
              </section>
            }
          />
          <Route
            path="/repositories/:id"
            element={<RepositoryPage repositories={state.repositories} page={RepositoryReviews} />}
          />
          <Route
            path="/repositories/:id/settings"
            element={<RepositoryPage repositories={state.repositories} page={RepositorySettings} />}
          />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      )}
    </main>
  )
}

export default App
