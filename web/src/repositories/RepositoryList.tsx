import { Link } from 'react-router'
import { Icon } from '../Icon.tsx'
import { openOnGitHub } from './githubPopup.ts'

export type Repository = {
  id: number
  fullName: string
  isPrivate: boolean
  url: string
}

export type Installation = {
  id: number
  account: string
  manageUrl: string
  repositories: Repository[]
}

function RepositoryRow({ repository, added }: { repository: Repository; added: boolean }) {
  const path = `/repositories/${repository.id}`
  const name = repository.fullName.slice(repository.fullName.indexOf('/') + 1)

  return (
    <li className={added ? 'added' : undefined}>
      <div>
        <Link className="main-link" to={path}>
          {name}
        </Link>
        {repository.isPrivate && (
          <span role="img" aria-label="Private" title="Private">
            <Icon name="lock" />
          </span>
        )}
        {added && <small>Just added</small>}
      </div>
      <nav aria-label={name}>
        <Link to={path}>Reviews</Link>
        <Link to={`${path}/statistics`}>Statistics</Link>
        <Link to={`${path}/settings`}>Settings</Link>
      </nav>
    </li>
  )
}

export function RepositoryList({ installations, added }: { installations: Installation[]; added: Set<number> }) {
  if (installations.length === 0) {
    return (
      <div className="panel empty">
        <h2>No repositories yet</h2>
        <p>
          Choose Add repositories to give the QuickPR GitHub App access to repositories you administer. It then reviews
          their pull requests.
        </p>
      </div>
    )
  }

  return installations.map((installation) => (
    <section key={installation.id}>
      <div className="title">
        <h2>{installation.account}</h2>
        <a
          className="manage"
          href={installation.manageUrl}
          onClick={(event) => {
            event.preventDefault()
            openOnGitHub(installation.manageUrl)
          }}
        >
          Manage on GitHub
        </a>
      </div>
      <ul className="panel repositories">
        {installation.repositories.map((repository) => (
          <RepositoryRow key={repository.id} repository={repository} added={added.has(repository.id)} />
        ))}
      </ul>
    </section>
  ))
}
