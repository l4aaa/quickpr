export function SignIn() {
  const failed = new URLSearchParams(location.search).get('signIn') === 'failed'

  return (
    <>
      {failed && <p role="alert">Sign-in did not complete. Try again.</p>}
      <a className="button" href="/api/auth/login">
        Sign in with GitHub
      </a>
    </>
  )
}
