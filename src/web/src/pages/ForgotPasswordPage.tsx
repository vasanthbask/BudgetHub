import { useState } from 'react'
import { Link } from 'react-router'
import { forgotPassword } from '../api/auth'
import { Field } from '../components/Field'
import { useSubmit } from '../components/useSubmit'

export function ForgotPasswordPage() {
  const [sent, setSent] = useState(false)
  const form = useSubmit(async (value) => {
    await forgotPassword(value('email'))
    setSent(true)
  })

  return (
    <form onSubmit={form.onSubmit}>
      <h1>Reset your password</h1>
      {sent ? (
        <p>If that account exists, a reset link is on its way. It works for 2 hours.</p>
      ) : (
        <>
          {form.error && <p role="alert" className="alert">{form.error}</p>}
          <Field label="Email" name="email" type="email" autoComplete="username" error={form.fields.email} />
          <button disabled={form.busy}>{form.busy ? 'Sending...' : 'Send reset link'}</button>
        </>
      )}
      <p>
        <Link to="/login">Back to sign in</Link>
      </p>
    </form>
  )
}