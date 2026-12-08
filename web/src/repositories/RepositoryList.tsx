import { Link } from 'react-router'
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

export function RepositoryList({ installations, added }: { installations: Installation[]; added: Set<number> }) {
  if (installations.length === 0) {
    return <p>QuickPR reviews pull requests in repositories you administer once its GitHub App can access them.</p>
  }

  return installations.map((installation) => (
    <section key={installation.id} className="installation">
      <div className="heading">
        <h3>{installation.account}</h3>
        <a
          href={installation.manageUrl}
          onClick={(event) => {
            event.preventDefault()
            openOnGitHub(installation.manageUrl)
          }}
        >
          Manage
        </a>
      </div>
      <ul className="repositories">
        {installation.repositories.map((repository) => (
          <li key={repository.id} className={added.has(repository.id) ? 'added' : undefined}>
            <a href={repository.url}>{repository.fullName}</a>
            <div>
              {repository.isPrivate && <span>Private</span>}
              <Link to={`/repositories/${repository.id}`}>Reviews</Link>
              <Link to={`/repositories/${repository.id}/settings`}>Settings</Link>
            </div>
          </li>
        ))}
      </ul>
    </section>
  ))
}
