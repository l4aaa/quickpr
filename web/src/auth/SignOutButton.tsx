export function SignOutButton() {
  async function signOut() {
    await fetch('/api/auth/logout', { method: 'POST' })
    location.assign('/')
  }

  return (
    <button type="button" onClick={signOut}>
      Sign out
    </button>
  )
}
