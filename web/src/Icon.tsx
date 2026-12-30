const paths = {
  alert: 'M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2M8 5v3.5M8 11v.01',
  back: 'M9.5 3.5 5 8l4.5 4.5',
  completed: 'M3 8.5 6.5 12 13 4.5',
  failed: 'm4 4 8 8M12 4l-8 8',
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
