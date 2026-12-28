import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from './AuthContext'

export function RequireAuth() {
  const { status } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return <p className="page-message">Loading...</p>
  }

  return status === 'signedIn' ? (
    <Outlet />
  ) : (
    <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  )
}

export function GuestOnly() {
  const { status } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return <p className="page-message">Loading...</p>
  }

  const from = (location.state as { from?: string } | null)?.from ?? '/'
  return status === 'signedIn' ? <Navigate to={from} replace /> : <Outlet />
}

/** Hides admin pages. The API enforces the real check. */
export function RequireAdmin() {
  const { user } = useAuth()
  return user?.roles.includes('Admin') ? <Outlet /> : <Navigate to="/" replace />
}