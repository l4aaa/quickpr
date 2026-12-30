const paths = {
  add: 'M8 3v10M3 8h10',
  alert: 'M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2M8 5v3.5M8 11v.01',
  back: 'M9.5 3.5 5 8l4.5 4.5',
  completed: 'M3 8.5 6.5 12 13 4.5',
  failed: 'm4 4 8 8M12 4l-8 8',
  helpful:
    'M5 7v6H2.5V7zM5 7l2.6-5c1 0 1.7.8 1.5 1.8L8.7 6h3.6c.9 0 1.5.8 1.3 1.6l-1 4.2c-.2.7-.8 1.2-1.5 1.2H5',
  lock:
    'M4.5 7h7A1.5 1.5 0 0 1 13 8.5v4a1.5 1.5 0 0 1-1.5 1.5h-7A1.5 1.5 0 0 1 3 12.5v-4A1.5 1.5 0 0 1 4.5 7M5.5 7V5a2.5 2.5 0 0 1 5 0v2',
  notHelpful:
    'M11 9V3h2.5v6zM11 9l-2.6 5c-1 0-1.7-.8-1.5-1.8L7.3 10H3.7c-.9 0-1.5-.8-1.3-1.6l1-4.2C3.6 3.5 4.2 3 4.9 3H11',
  queued: 'M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2M8 5v3.2L10 10',
  running: 'M8 2a6 6 0 0 1 6 6',
  skipped: 'M3 8h7M7 5l3 3-3 3M13 4v8',
}

export function Icon({ name }: { name: keyof typeof paths }) {
  return (
    <svg className={`icon ${name}`} viewBox="0 0 16 16" aria-hidden="true">
      <path d={paths[name]} />
    </svg>
  )
}
