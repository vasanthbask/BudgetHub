import { useState } from 'react'
import { Link } from 'react-router'
import { resetPassword } from '../api/auth'
import { useAuth } from '../auth/AuthContext'
import { useEmailLink } from '../auth/useEmailLink'
import { Field } from '../components/Field'
import { useSubmit } from '../components/useSubmit'

export function ResetPasswordPage() {
  const link = useEmailLink()
  const { clearSession } = useAuth()
  const [done, setDone] = useState(false)
  const form = useSubmit(async (value) => {
    if (link) {
      await resetPassword(link.userId, link.token, value('newPassword'))
      clearSession()
      setDone(true)
    }
  })

  if (!link) {
    return (
      <>
        <h1>Link not complete</h1>
        <p>
          Open the full link from your email, or <Link to="/forgot-password">ask for a new one</Link>.
        </p>
      </>
    )
  }

  if (done) {
    return (
      <>
        <h1>Password changed</h1>
        <p>
          You were signed out everywhere. <Link to="/login">Sign in</Link> with your new password.
        </p>
      </>
    )
  }

  return (
    <form onSubmit={form.onSubmit}>
      <h1>Choose a new password</h1>
      {form.error && <p role="alert" className="alert">{form.error}</p>}
      <Field
        label="New password"
        name="newPassword"
        type="password"
        autoComplete="new-password"
        minLength={12}
        maxLength={128}
        hint="At least 12 characters."
        error={form.fields.newPassword}
      />
      <button disabled={form.busy}>{form.busy ? 'Saving...' : 'Save password'}</button>
    </form>
  )
}