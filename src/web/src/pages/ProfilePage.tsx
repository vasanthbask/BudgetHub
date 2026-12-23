import { useEffect, useState } from 'react'
import * as api from '../api/auth'
import { useAuth } from '../auth/AuthContext'
import { Field } from '../components/Field'
import { useSubmit } from '../components/useSubmit'

export function ProfilePage() {
  return (
    <>
      <h1>Your profile</h1>
      <DetailsSection />
      <PasswordSection />
      <SessionsSection />
      <DeleteSection />
    </>
  )
}

function DetailsSection() {
  const { user, reloadUser } = useAuth()
  const [saved, setSaved] = useState(false)
  const form = useSubmit(async (value) => {
    setSaved(false)
    await api.updateProfile(value('displayName'))
    await reloadUser()
    setSaved(true)
  })

  return (
    <section className="panel">
      <h2>Details</h2>
      <p>Email: {user?.email}</p>
      <form onSubmit={form.onSubmit}>
        {form.error && <p role="alert" className="alert">{form.error}</p>}
        <Field
          label="Name"
          name="displayName"
          autoComplete="name"
          defaultValue={user?.displayName}
          minLength={2}
          maxLength={100}
          error={form.fields.displayName}
        />
        <button disabled={form.busy}>Save name</button>
        {saved && <span role="status"> Saved.</span>}
      </form>
    </section>
  )
}

function PasswordSection() {
  const { clearSession } = useAuth()
  const form = useSubmit(async (value) => {
    await api.changePassword(value('currentPassword'), value('newPassword'))
    clearSession()
  })

  return (
    <section className="panel">
      <h2>Change password</h2>
      <p>This signs you out on every device.</p>
      <form onSubmit={form.onSubmit}>
        {form.error && <p role="alert" className="alert">{form.error}</p>}
        <Field
          label="Current password"
          name="currentPassword"
          type="password"
          autoComplete="current-password"
          error={form.fields.currentPassword}
        />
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
        <button disabled={form.busy}>Change password</button>
      </form>
    </section>
  )
}

function SessionsSection() {
  const [sessions, setSessions] = useState<api.UserSession[] | null>(null)
  const [error, setError] = useState(false)

  useEffect(() => {
    api.getSessions().then(setSessions, () => setError(true))
  }, [])

  async function end(id: string) {
    try {
      await api.endSession(id)
      setSessions(await api.getSessions())
      setError(false)
    } catch {
      setError(true)
    }
  }

  return (
    <section className="panel">
      <h2>Active sessions</h2>
      {error && <p role="alert" className="alert">Sessions could not be updated. Reload the page.</p>}
      <ul className="sessions">
        {sessions?.map((session) => (
          <li key={session.id}>
            <span>
              Last used {new Date(session.lastUsedDate).toLocaleString()}
              {session.ipAddress && ` from ${session.ipAddress}`}
            </span>
            {session.isCurrent ? (
              <strong>This device</strong>
            ) : (
              <button type="button" className="secondary" onClick={() => void end(session.id)}>
                Sign out
              </button>
            )}
          </li>
        ))}
      </ul>
    </section>
  )
}

function DeleteSection() {
  const { clearSession } = useAuth()
  const form = useSubmit(async (value) => {
    if (window.confirm('Delete your account? This cannot be undone.')) {
      await api.deleteAccount(value('password'))
      clearSession()
    }
  })

  return (
    <section className="panel danger">
      <h2>Delete account</h2>
      <p>Your name and email are removed. Budgets you created stay, shown as "Deleted user".</p>
      <form onSubmit={form.onSubmit}>
        {form.error && <p role="alert" className="alert">{form.error}</p>}
        <Field
          label="Password"
          name="password"
          type="password"
          autoComplete="current-password"
          error={form.fields.password}
        />
        <button className="danger" disabled={form.busy}>Delete account</button>
      </form>
    </section>
  )
}