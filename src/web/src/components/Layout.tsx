import { Link, NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/AuthContext'

export function AppLayout() {
  const { user, signOut } = useAuth()

  async function handleSignOut() {
    try {
      await signOut()
    } catch {
      window.alert('Could not sign out. Check your connection and try again.')
    }
  }

  return (
    <>
      <header className="app-header">
        <Link to="/" className="brand">
          BudgetHub
        </Link>
        <nav>
          <NavLink to="/">Budgets</NavLink>
          {user?.roles.includes('Admin') && <NavLink to="/users">Users</NavLink>}
          <NavLink to="/profile">{user?.displayName ?? 'Profile'}</NavLink>
          <button type="button" className="secondary" onClick={() => void handleSignOut()}>
            Sign out
          </button>
        </nav>
      </header>
      <main>
        <Outlet />
      </main>
    </>
  )
}

export function AuthLayout() {
  return (
    <main className="auth-card">
      <Link to="/login" className="brand">
        BudgetHub
      </Link>
      <Outlet />
    </main>
  )
}