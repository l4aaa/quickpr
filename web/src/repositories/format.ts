export function formatSeconds(seconds: number): string {
  return seconds < 60 ? `${seconds} s` : `${Math.floor(seconds / 60)} min ${seconds % 60} s`
}

export function formatWeek(week: string): string {
  return new Date(week).toLocaleDateString('en', { month: 'short', day: 'numeric', timeZone: 'UTC' })
}

const relative = new Intl.RelativeTimeFormat('en')

export function formatAgo(date: string, now: number): string {
  const seconds = Math.max(0, Math.floor((now - Date.parse(date)) / 1000))
  if (seconds < 60) {
    return relative.format(-seconds, 'second')
  }
  if (seconds < 3600) {
    return relative.format(-Math.floor(seconds / 60), 'minute')
  }
  if (seconds < 86_400) {
    return relative.format(-Math.floor(seconds / 3600), 'hour')
  }
  return new Date(date).toLocaleDateString('en', { month: 'short', day: 'numeric' })
}
