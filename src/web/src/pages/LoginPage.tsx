import { Link } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { Field } from '../components/Field'
import { useSubmit } from '../components/useSubmit'

export function LoginPage() {
  const { signIn } = useAuth()
  const form = useSubmit((value) => signIn(value('email'), value('password')))

  return (
    <form onSubmit={form.onSubmit}>
      <h1>Sign in</h1>
      {form.error && <p role="alert" className="alert">{form.error}</p>}
      <Field label="Email" name="email" type="email" autoComplete="username" />
      <Field label="Password" name="password" type="password" autoComplete="current-password" />
      <button disabled={form.busy}>{form.busy ? 'Signing in...' : 'Sign in'}</button>
      <p>
        <Link to="/forgot-password">Forgot your password?</Link>
      </p>
      <p>
        New here? <Link to="/register">Create an account</Link>
      </p>
    </form>
  )
}