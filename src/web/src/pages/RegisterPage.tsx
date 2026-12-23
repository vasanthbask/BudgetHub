import { useState } from 'react'
import { Link } from 'react-router'
import { register } from '../api/auth'
import { Field } from '../components/Field'
import { useSubmit } from '../components/useSubmit'

export function RegisterPage() {
  const [sentTo, setSentTo] = useState<string | null>(null)
  const form = useSubmit(async (value) => {
    await register(value('email'), value('password'), value('displayName'))
    setSentTo(value('email'))
  })

  if (sentTo) {
    return (
      <>
        <h1>Check your email</h1>
        <p>We sent a message to {sentTo}. Open its link within 2 hours to finish.</p>
        <p>
          <Link to="/login">Back to sign in</Link>
        </p>
      </>
    )
  }

  return (
    <form onSubmit={form.onSubmit}>
      <h1>Create an account</h1>
      {form.error && <p role="alert" className="alert">{form.error}</p>}
      <Field
        label="Name"
        name="displayName"
        autoComplete="name"
        minLength={2}
        maxLength={100}
        hint="Other users see this next to your budgets."
        error={form.fields.displayName}
      />
      <Field label="Email" name="email" type="email" autoComplete="username" error={form.fields.email} />
      <Field
        label="Password"
        name="password"
        type="password"
        autoComplete="new-password"
        minLength={12}
        maxLength={128}
        hint="At least 12 characters. A short phrase works well."
        error={form.fields.password}
      />
      <button disabled={form.busy}>{form.busy ? 'Creating...' : 'Create account'}</button>
      <p>
        Already registered? <Link to="/login">Sign in</Link>
      </p>
    </form>
  )
}