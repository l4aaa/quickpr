export function formatSeconds(seconds: number): string {
  return seconds < 60 ? `${seconds} s` : `${Math.floor(seconds / 60)} min ${seconds % 60} s`
}

export function formatWeek(week: string): string {
  return new Date(week).toLocaleDateString('en', { month: 'short', day: 'numeric', timeZone: 'UTC' })
}
