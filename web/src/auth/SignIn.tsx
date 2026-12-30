export function SignIn() {
  const failed = new URLSearchParams(location.search).get('signIn') === 'failed'

  return (
    <>
      <h1>A second look at every pull request</h1>
      {failed && <p role="alert">Sign-in did not complete. Try again.</p>}
      <a className="button primary" href="/api/auth/login">
        Sign in with GitHub
      </a>
    </>
  )
}
