import { useEffect, useState } from 'react'
import { getOrSignedOut, HttpError } from '../api.ts'
import { ErrorMessage, Loading } from '../Messages.tsx'
import { formatSeconds, formatWeek } from './format.ts'
import { RepositoryHeader } from './RepositoryHeader.tsx'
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

const categories = [
  { value: 'bug', name: 'Bug' },
  { value: 'security', name: 'Security' },
  { value: 'performance', name: 'Performance' },
  { value: 'maintainability', name: 'Maintainability' },
]

const severities = [
  { value: 'high', name: 'High' },
  { value: 'medium', name: 'Medium' },
  { value: 'low', name: 'Low' },
]

const outcomes: Series<Week>[] = [
  { name: 'Completed', className: 'completed', value: (week) => week.completed },
  { name: 'Skipped', className: 'skipped', value: (week) => week.skipped },
  { name: 'Failed', className: 'failed', value: (week) => week.failed },
]

const notHelpful: Series<Week>[] = [{ name: 'Not helpful', className: 'completed', value: notHelpfulPercent }]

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
  const rows = categories.map(({ value, name }) => {
    const inCategory = findings.filter((finding) => finding.category === value)
    return {
      name,
      counts: severities.map((severity) =>
        sum(
          inCategory.filter((finding) => finding.severity === severity.value),
          (finding) => finding.count,
        ),
      ),
      total: sum(inCategory, (finding) => finding.count),
    }
  })
  const largest = Math.max(1, ...rows.map(({ total }) => total))

  return (
    <div className="panel">
      <h2 className="table-title">Findings by category</h2>
      <table className="table">
        <thead>
          <tr>
            <th>Category</th>
            {severities.map(({ name }) => (
              <th key={name} className="number">
                {name}
              </th>
            ))}
            <th className="number">Total</th>
            <td className="wide-only" />
          </tr>
        </thead>
        <tbody>
          {rows.map(({ name, counts, total }) => (
            <tr key={name}>
              <th>{name}</th>
              {counts.map((count, index) => (
                <td key={severities[index].name} className={count === 0 ? 'number muted' : 'number'}>
                  {count}
                </td>
              ))}
              <td className="number">
                <strong>{total}</strong>
              </td>
              <td className="share wide-only" aria-hidden="true">
                <div style={{ width: `${(total / largest) * 100}%` }} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function WeeklyNumbers({ weeks }: { weeks: Week[] }) {
  return (
    <details className="panel weekly-numbers">
      <summary>Weekly numbers</summary>
      <div className="scroll">
        <table className="table">
          <thead>
            <tr>
              <th>Week of</th>
              {['Completed', 'Skipped', 'Failed', 'Average duration', 'Helpful', 'Not helpful'].map((name) => (
                <th key={name} className="number">
                  {name}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {weeks.map((week) => (
              <tr key={week.week}>
                <th>{formatWeek(week.week)}</th>
                <td className="number">{week.completed}</td>
                <td className="number">{week.skipped}</td>
                <td className="number">{week.failed}</td>
                <td className="number">{week.averageSeconds === null ? '–' : formatSeconds(week.averageSeconds)}</td>
                <td className="number">{week.helpful}</td>
                <td className="number">{week.notHelpful}</td>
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
    return (
      <div className="panel empty">
        <h2>No statistics yet</h2>
        <p>No review finished in the last {weeks.length} weeks.</p>
      </div>
    )
  }

  const average = averageSeconds(weeks)
  const allVotes = sum(weeks, votes)

  return (
    <>
      <p className="muted">The last {weeks.length} weeks, by the week a review finished (UTC).</p>
      <dl className="figures">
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
        <div className="panel empty">
          <h2>No feedback yet</h2>
          <p>Mark findings as helpful or not helpful to see how the share changes.</p>
        </div>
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
      <Findings findings={findings} />
    </>
  )
}

export function RepositoryStatistics({ repository }: { repository: Repository }) {
  const [statistics, setStatistics] = useState<Statistics | null>(null)
  const [failure, setFailure] = useState<'forbidden' | 'failed' | null>(null)

  useEffect(() => {
    getOrSignedOut<Statistics>(`/api/repositories/${repository.id}/statistics`)
      .then((loaded) => (loaded ? setStatistics(loaded) : location.reload()))
      .catch((error: unknown) =>
        setFailure(error instanceof HttpError && error.status === 403 ? 'forbidden' : 'failed'),
      )
  }, [repository.id])

  return (
    <section>
      <RepositoryHeader repository={repository} />
      {!statistics && !failure && <Loading what="statistics" />}
      {failure === 'forbidden' && (
        <ErrorMessage text="You need admin rights on this repository to see its statistics." />
      )}
      {failure === 'failed' && (
        <ErrorMessage text="Statistics could not be loaded." onRetry={() => location.reload()} />
      )}
      {statistics && <StatisticsView statistics={statistics} />}
    </section>
  )
}
