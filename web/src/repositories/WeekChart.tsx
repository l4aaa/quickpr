import { formatWeek } from './format.ts'

export type Series<T> = { name: string; className: string; value: (week: T) => number }

export function WeekChart<T extends { week: string }>({
  title,
  weeks,
  series,
  max,
  unit = '',
  describe,
}: {
  title: string
  weeks: T[]
  series: Series<T>[]
  max: number
  unit?: string
  describe: (week: T) => string[]
}) {
  return (
    <figure className="panel chart">
      <figcaption>
        {title}
        {series.length > 1 && (
          <ul className="legend">
            {series.map(({ name, className }) => (
              <li key={name}>
                <span className={`swatch ${className}`} />
                {name}
              </li>
            ))}
          </ul>
        )}
      </figcaption>
      <div className="plot">
        {[max, max / 2, 0].map((tick) => (
          <span key={tick} className="tick" style={{ bottom: `${(tick / max) * 100}%` }}>
            {tick}
            {unit}
          </span>
        ))}
        <ol className="weeks">
          {weeks.map((week) => {
            const details = describe(week)
            return (
              <li key={week.week}>
                <div
                  className="column"
                  role="img"
                  tabIndex={0}
                  aria-label={`Week of ${formatWeek(week.week)}: ${details.join(', ')}`}
                >
                  {series
                    .filter(({ value }) => value(week) > 0)
                    .map(({ name, className, value }) => (
                      <span
                        key={name}
                        className={`bar ${className}`}
                        style={{ height: `${(value(week) / max) * 100}%` }}
                      />
                    ))}
                </div>
                <div className="tooltip" aria-hidden="true">
                  <span>Week of {formatWeek(week.week)}</span>
                  {details.map((detail) => (
                    <strong key={detail}>{detail}</strong>
                  ))}
                </div>
                <span className="week" aria-hidden="true">
                  {formatWeek(week.week)}
                </span>
              </li>
            )
          })}
        </ol>
      </div>
    </figure>
  )
}
