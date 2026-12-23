import { useState } from 'react'
import { Link } from 'react-router'
import { confirmEmail } from '../api/auth'
import { useEmailLink } from '../auth/useEmailLink'
import { useSubmit } from '../components/useSubmit'

export function ConfirmEmailPage() {
  const link = useEmailLink()
  const [done, setDone] = useState(false)
  const form = useSubmit(async () => {
    if (link) {
      await confirmEmail(link.userId, link.token)
      setDone(true)
    }
  })

  if (!link) {
    return (
      <>
        <h1>Link not complete</h1>
        <p>
          Open the full link from your email, or <Link to="/register">register again</Link> to get a new one.
        </p>
      </>
    )
  }

  if (done) {
    return (
      <>
        <h1>Email confirmed</h1>
        <p>
          Your account is ready. <Link to="/login">Sign in</Link>
        </p>
      </>
    )
  }

  // A button, because some email scanners open links automatically.
  return (
    <form onSubmit={form.onSubmit}>
      <h1>Confirm your email</h1>
      {form.error && (
        <p role="alert" className="alert">
          {form.error} <Link to="/register">Register again</Link> to get a new link.
        </p>
      )}
      <button disabled={form.busy}>{form.busy ? 'Confirming...' : 'Confirm email'}</button>
    </form>
  )
}