import { useEffect, useState } from 'react'
import { getOrSignedOut } from './api.ts'
import { SignIn } from './auth/SignIn.tsx'
import { SignOutButton } from './auth/SignOutButton.tsx'
import { type Repository, RepositoryList } from './repositories/RepositoryList.tsx'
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

function useHash() {
  const [hash, setHash] = useState(location.hash)

  useEffect(() => {
    const update = () => setHash(location.hash)
    addEventListener('hashchange', update)
    return () => removeEventListener('hashchange', update)
  }, [])

  return hash
}

function App() {
  const [state, setState] = useState<State>({ status: 'loading' })
  const settingsId = Number(/^#\/repositories\/(\d+)\/settings$/.exec(useHash())?.[1])

  useEffect(() => {
    load().then(setState)
  }, [])

  const selected =
    state.status === 'ready' ? state.repositories.find((repository) => repository.id === settingsId) : undefined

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
      {selected && <RepositorySettings key={selected.id} repository={selected} />}
      {state.status === 'ready' && !selected && (
        <section>
          <h2>Your repositories</h2>
          <RepositoryList repositories={state.repositories} />
        </section>
      )}
    </main>
  )
}

export default App
