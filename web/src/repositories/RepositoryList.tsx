export type Repository = {
  id: number
  fullName: string
  isPrivate: boolean
  url: string
}

export function RepositoryList({ repositories }: { repositories: Repository[] }) {
  if (repositories.length === 0) {
    return (
      <p>
        No repositories yet. Install the QuickPR GitHub App on a repository you administer.
      </p>
    )
  }

  return (
    <ul className="repositories">
      {repositories.map((repository) => (
        <li key={repository.id}>
          <a href={repository.url}>{repository.fullName}</a>
          {repository.isPrivate && <span>Private</span>}
        </li>
      ))}
    </ul>
  )
}
