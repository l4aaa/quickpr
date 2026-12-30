import type { ReactNode } from 'react'
import { Link, NavLink } from 'react-router'
import { Icon } from '../Icon.tsx'
import type { Repository } from './RepositoryList.tsx'

export function RepositoryHeader({ repository, children }: { repository: Repository; children?: ReactNode }) {
  const path = `/repositories/${repository.id}`

  return (
    <div className="repository-header">
      <Link className="back" to="/">
        <Icon name="back" />
        Repositories
      </Link>
      <div className="title">
        <h1>{repository.fullName}</h1>
        {children}
      </div>
      <nav className="tabs" aria-label="Repository">
        <NavLink to={path} end>
          Reviews
        </NavLink>
        <NavLink to={`${path}/statistics`}>Statistics</NavLink>
        <NavLink to={`${path}/settings`}>Settings</NavLink>
      </nav>
    </div>
  )
}
