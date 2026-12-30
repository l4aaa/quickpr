import { ErrorMessage } from '../Messages.tsx'

export function SignIn() {
  const failed = new URLSearchParams(location.search).get('signIn') === 'failed'

  return (
    <main className="sign-in">
      <svg viewBox="0 0 700 640" preserveAspectRatio="xMaxYMid meet" aria-hidden="true">
        <clipPath id="lens">
          <circle cx="410" cy="262" r="150" />
        </clipPath>
        <circle cx="410" cy="262" r="150" fill="var(--brand-deep)" />
        <g clipPath="url(#lens)" fill="var(--on-brand)">
          <text x="280" y="202" opacity=".5">
            let sum = 0
          </text>
          <rect x="240" y="236" width="340" height="52" opacity=".16" />
          <text x="282" y="270">
            i &lt;= items.length
          </text>
          <text x="300" y="338" opacity=".5">
            sum += items[i]
          </text>
        </g>
        <circle cx="410" cy="262" r="166" fill="none" stroke="var(--on-brand)" strokeWidth="32" />
        <path d="m540 392 92 92" stroke="var(--signal)" strokeWidth="46" strokeLinecap="round" />
      </svg>
      <div>
        <h1>A second look at every pull request</h1>
        <p>QuickPR reads each change with a model on your own machine and comments on the lines that look wrong.</p>
        {failed && <ErrorMessage text="Sign-in did not complete. Try again." />}
        <a className="button on-brand" href="/api/auth/login">
          Sign in with GitHub
        </a>
      </div>
    </main>
  )
}
