import { FindingFeedback } from './FindingFeedback.tsx'
import type { Finding } from './finding.ts'

const labels = { high: 'High', medium: 'Medium', low: 'Low' }

const levels = { high: 3, medium: 2, low: 1 }

const categories: Record<string, string> = {
  bug: 'Bug',
  security: 'Security',
  performance: 'Performance',
  maintainability: 'Maintainability',
}

export function FindingCard({ finding, commitUrl, api }: { finding: Finding; commitUrl: string; api: string }) {
  const file = finding.path.split('/').map(encodeURIComponent).join('/')

  return (
    <li className="panel finding">
      <header>
        <h2 className={`severity ${finding.severity}`}>
          <span className="meter" aria-hidden="true">
            {[1, 2, 3].map((level) => (
              <i key={level} className={level > levels[finding.severity] ? 'off' : undefined} />
            ))}
          </span>
          {labels[finding.severity]} · {categories[finding.category] ?? finding.category}
        </h2>
        <a href={`${commitUrl}/${file}#L${finding.line}`}>
          {finding.path}:{finding.line}
        </a>
      </header>
      <div className="code-line">
        <span>{finding.line}</span>
        <pre tabIndex={0}>{finding.lineText}</pre>
      </div>
      <p>{finding.message}</p>
      {finding.suggestion && (
        <div>
          <h3>Suggestion</h3>
          <p>{finding.suggestion}</p>
        </div>
      )}
      <FindingFeedback path={`${api}/findings/${finding.id}/feedback`} initial={finding.feedback} />
    </li>
  )
}
