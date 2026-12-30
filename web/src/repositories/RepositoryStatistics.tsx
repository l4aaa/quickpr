import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { getOrSignedOut, HttpError } from '../api.ts'
import { formatSeconds, formatWeek } from './format.ts'
import type { Repository } from './RepositoryList.tsx'
import { type Series, WeekChart } from './WeekChart.tsx'

type Week = {
  week: string
  completed: number
  skipped: number
  failed: number
  averageSeconds: number | null
  helpful: number
  notHelpful: number
}

type FindingCount = { category: string; severity: string; count: number }

type Statistics = { weeks: Week[]; findings: FindingCount[] }

const categories = ['bug', 'security', 'performance', 'maintainability']
const severities = ['high', 'medium', 'low']

const outcomes: Series<Week>[] = [
  { name: 'Completed', className: 'completed', value: (week) => week.completed },
  { name: 'Skipped', className: 'skipped', value: (week) => week.skipped },
  { name: 'Failed', className: 'failed', value: (week) => week.failed },
]

const notHelpful: Series<Week>[] = [{ name: 'Not helpful', className: 'not-helpful', value: notHelpfulPercent }]

function sum<T>(items: T[], value: (item: T) => number): number {
  return items.reduce((total, item) => total + value(item), 0)
}

function finished(week: Week): number {
  return week.completed + week.skipped + week.failed
}

function votes(week: Week): number {
  return week.helpful + week.notHelpful
}

function notHelpfulPercent(week: Week): number {
  return votes(week) === 0 ? 0 : Math.round((week.notHelpful / votes(week)) * 100)
}

function axisMax(value: number): number {
  let max = 2
  while (max < value) {
    max *= String(max).startsWith('4') ? 2.5 : 2
  }
  return max
}

function averageSeconds(weeks: Week[]): number | null {
  const completed = sum(weeks, (week) => week.completed)
  return completed === 0
    ? null
    : Math.round(sum(weeks, (week) => (week.averageSeconds ?? 0) * week.completed) / completed)
}

function Findings({ findings }: { findings: FindingCount[] }) {
  const count = (category: string | null, severity: string | null) =>
    sum(
      findings.filter(
        (finding) =>
          (category === null || finding.category === category) && (severity === null || finding.severity === severity),
      ),
      (finding) => finding.count,
    )

  return (
    <table className="reviews numbers">
      <thead>
        <tr>
          <th>Category</th>
          {severities.map((severity) => (
            <th key={severity}>{severity}</th>
          ))}
          <th>total</th>
        </tr>
      </thead>
      <tbody>
        {[...categories, null].map((category) => (
          <tr key={category}>
            <th>{category ?? 'total'}</th>
            {[...severities, null].map((severity) => (
              <td key={severity}>{count(category, severity)}</td>
            ))}
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function WeeklyNumbers({ weeks }: { weeks: Week[] }) {
  return (
    <details>
      <summary>Weekly numbers</summary>
      <div className="scroll">
        <table className="reviews numbers">
          <thead>
            <tr>
              <th>Week of</th>
              <th>Completed</th>
              <th>Skipped</th>
              <th>Failed</th>
              <th>Average duration</th>
              <th>Helpful</th>
              <th>Not helpful</th>
            </tr>
          </thead>
          <tbody>
            {weeks.map((week) => (
              <tr key={week.week}>
                <th>{formatWeek(week.week)}</th>
                <td>{week.completed}</td>
                <td>{week.skipped}</td>
                <td>{week.failed}</td>
                <td>{week.averageSeconds === null ? '–' : formatSeconds(week.averageSeconds)}</td>
                <td>{week.helpful}</td>
                <td>{week.notHelpful}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </details>
  )
}

function StatisticsView({ statistics: { weeks, findings } }: { statistics: Statistics }) {
  if (sum(weeks, finished) === 0) {
    return <p>No review finished in the last {weeks.length} weeks.</p>
  }

  const average = averageSeconds(weeks)
  const allVotes = sum(weeks, votes)

  return (
    <>
      <p className="muted">The last {weeks.length} weeks, by the week a review finished (UTC).</p>
      <dl className="tiles">
        <div>
          <dt>Completed reviews</dt>
          <dd>{sum(weeks, (week) => week.completed)}</dd>
        </div>
        <div>
          <dt>Average duration</dt>
          <dd>{average === null ? '–' : formatSeconds(average)}</dd>
        </div>
        <div>
          <dt>Votes marked not helpful</dt>
          <dd>{allVotes === 0 ? '–' : `${Math.round((sum(weeks, (week) => week.notHelpful) / allVotes) * 100)}%`}</dd>
        </div>
      </dl>
      <WeekChart
        title="Reviews per week"
        weeks={weeks}
        series={outcomes}
        max={axisMax(Math.max(...weeks.map(finished)))}
        describe={(week) => outcomes.map(({ name, value }) => `${value(week)} ${name.toLowerCase()}`)}
      />
      {allVotes === 0 ? (
        <p>No feedback on these reviews yet. Mark findings as helpful or not helpful to see how that changes.</p>
      ) : (
        <WeekChart
          title="Share of votes marked not helpful"
          weeks={weeks}
          series={notHelpful}
          max={100}
          unit="%"
          describe={(week) =>
            votes(week) === 0
              ? ['No votes']
              : [`${notHelpfulPercent(week)}% not helpful`, `${week.notHelpful} of ${votes(week)} votes`]
          }
        />
      )}
      <WeeklyNumbers weeks={weeks} />
      <h3>Findings by category and severity</h3>
      <Findings findings={findings} />
    </>
  )
}

export function RepositoryStatistics({ repository }: { repository: Repository }) {
  const [statistics, setStatistics] = useState<Statistics | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    getOrSignedOut<Statistics>(`/api/repositories/${repository.id}/statistics`)
      .then((loaded) => (loaded ? setStatistics(loaded) : location.reload()))
      .catch((failure: unknown) =>
        setError(
          failure instanceof HttpError && failure.status === 403
            ? 'You need admin rights on this repository to see its statistics.'
            : 'Something went wrong. Reload to try again.',
        ),
      )
  }, [repository.id])

  return (
    <section>
      <p>
        <Link to={`/repositories/${repository.id}`}>← Reviews</Link>
      </p>
      <h2>{repository.fullName} statistics</h2>
      {error && <p role="alert">{error}</p>}
      {!statistics && !error && <p>Loading…</p>}
      {statistics && <StatisticsView statistics={statistics} />}
    </section>
  )
}
